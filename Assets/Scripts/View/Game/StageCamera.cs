using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

public sealed class StageCamera : MonoBehaviour
{
  [SerializeField]
  private Transform pivot;

  [SerializeField]
  private Camera camera;

  [SerializeField]
  private Transform compassNeedle;

  [SerializeField]
  private Transform compassNeedlePivot;

  [SerializeField]
  private float compassPitch = -20f;

  [SerializeField]
  private Ease compassEase = Ease.OutBounce;

  private MotionHandle _compassMotion;

  [SerializeField]
  private float animationSeconds = 1.5f;

  [SerializeField]
  private float distanceMultiplier = 1f;

  [SerializeField]
  private FloatRange pitchLimitDegrees = new(15f, 70f);

  public void Init(Bounds stage)
  {
    camera.transform.localPosition =
      new Vector3(
        0,
        0,
        -FitDistance(stage.extents.magnitude) * distanceMultiplier
      );
    pivot.transform.localPosition = stage.center;
    var angles = pivot.transform.localEulerAngles;
    angles.x = pitchLimitDegrees.Clamp(angles.x);
    pivot.transform.localEulerAngles = angles;
    compassNeedlePivot.transform.localEulerAngles =
      new Vector3(compassPitch, 0f, 0f);
    RotateCompassNeedle().Complete();
  }

  public async UniTask OrbitAsync(
    CancellationToken ct,
    float deltaYaw = 0f,
    float deltaPitch = 0f
  )
  {
    var yaw = pivot.transform.localEulerAngles.y;
    var pitch = pivot.transform.localEulerAngles.x;
    if (180f < pitch)
    {
      pitch -= 360f;
    }
    var roll = pivot.transform.localEulerAngles.z;
    var newYaw = yaw + deltaYaw;
    var newPitch = pitchLimitDegrees.Clamp(pitch + deltaPitch);
    pivot.transform.localEulerAngles = new Vector3(newPitch, newYaw, roll);
    await RotateCompassNeedle().ToUniTask(
      CancelBehavior.Cancel,
      cancelAwaitOnMotionCanceled: false,
      ct
    );
  }

  public GameStage.Direction CameraLocalInput(GameStage.Direction world)
  {
    var ret = world;
    var rot = RotationOf(pivot.transform.localEulerAngles.y);
    for (var i = 0; i < rot; i++)
    {
      ret = Increment(ret);
    }
    return ret;

    static GameStage.Direction Increment(GameStage.Direction d) => d switch
    {
      GameStage.Direction.PlusZ => GameStage.Direction.PlusX,
      GameStage.Direction.PlusX => GameStage.Direction.MinusZ,
      GameStage.Direction.MinusZ => GameStage.Direction.MinusX,
      GameStage.Direction.MinusX => GameStage.Direction.PlusZ,
    };
  }

  private float FitDistance(float radius)
  {
    var verticalFov = camera.fieldOfView * Mathf.Deg2Rad;
    var horizontalFov = 2f * Mathf.Atan(Mathf.Tan(verticalFov / 2f) * camera.aspect);
    var minFov = Mathf.Min(verticalFov, horizontalFov);
    return radius / Mathf.Sin(minFov / 2f);
  }

  private MotionHandle RotateCompassNeedle()
  {
    _compassMotion.TryCancel();
    var angles = pivot.localEulerAngles;
    var needleYaw = -angles.y - compassNeedle.localEulerAngles.y;
    while (needleYaw < -180f)
    {
      needleYaw += 360f;
    }
    while (180f < needleYaw)
    {
      needleYaw -= 360f;
    }
    var needlePivotYaw =
      90f * RotationOf(angles.y) - compassNeedlePivot.localEulerAngles.y;
    while (needlePivotYaw < -180f)
    {
      needlePivotYaw += 360f;
    }
    while (180f < needlePivotYaw)
    {
      needlePivotYaw -= 360f;
    }
    return _compassMotion = LSequence.Create()
      .Join(RotateLocalY(compassNeedle, needleYaw))
      .Join(RotateLocalY(compassNeedlePivot, needlePivotYaw))
      .Run()
      .AddTo(this);
  }

  private MotionHandle RotateLocalY(Transform target, float deltaYaw)
  {
    var start = target.localRotation;
    return LMotion.Create(0f, deltaYaw, animationSeconds)
      .WithEase(compassEase)
      .Bind(yaw => target.localRotation = start * Quaternion.Euler(0f, yaw, 0f));
  }

  private static int RotationOf(float yaw) => (int)((yaw + 45f) / 90);
}
