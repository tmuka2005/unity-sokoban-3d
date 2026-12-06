using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

public class PlayerStageObject : StageObject
{
  [SerializeField]
  private float rotateAnimationSeconds = 0.1f;

  [SerializeField]
  private AudioSource bumpSound;

  [SerializeField]
  private float bumpSeconds = 0.1f;

  [SerializeField]
  private float bumpDistance = 0.2f;

  [SerializeField] private float bumpHeight = 0.4f;

  private MotionHandle _rotateMotion;

  public async UniTask TurnAsync(
    GameStage.Direction direction,
    CancellationToken ct
  )
  {
    var lookRotation = Quaternion.LookRotation(VectorOf(direction));
    _rotateMotion.TryCancel();
    try
    {
      _rotateMotion =
        LMotion.Create(transform.localRotation, lookRotation, rotateAnimationSeconds)
          .WithEase(Ease.OutQuad)
          .BindToLocalRotation(transform);
      await _rotateMotion.ToUniTask(
        CancelBehavior.Cancel,
        cancelAwaitOnMotionCanceled: false,
        ct
      );
    }
    finally
    {
      transform.localRotation = lookRotation;
    }
  }

  public async UniTask BumpAsync(
    GameStage.Direction direction,
    CancellationToken ct
  )
  {
    var origin = transform.localPosition;
    var bumpAt = origin + VectorOf(direction) * bumpDistance;
    var walk = LinearMoveXZ((origin.x, origin.z), (bumpAt.x, bumpAt.z), bumpSeconds);
    var arc = MoveArc(bumpAt.y + bumpHeight, origin.y, 1f);
    var drawBack = LinearMoveXZ((bumpAt.x, bumpAt.z), (origin.x, origin.z), arc.Duration);
    var animation =
      LSequence.Create()
        .Append(walk)
        .Join(Callback(() =>
        {
          if (walkSound)
          {
            walkSound.Play();
          }
        })).Append(arc)
        .Join(drawBack)
        .Join(Callback(() =>
        {
          if (bumpSound)
          {
            bumpSound.Play();
          }
        }))
        .Run();
    await AnimateAsync(
      () => (animation, origin),
      ct
    );
  }

  private static Vector3 VectorOf(GameStage.Direction direction) =>
    direction switch
    {
      GameStage.Direction.PlusZ => Vector3.forward,
      GameStage.Direction.PlusX => Vector3.right,
      GameStage.Direction.MinusZ => Vector3.back,
      GameStage.Direction.MinusX => Vector3.left,
    };
}
