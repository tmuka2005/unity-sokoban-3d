using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

public class StageObject : MonoBehaviour
{
  [SerializeField]
  private List<GameStage.Rule> rules = new();

  [SerializeField]
  private float rewindDurationMultiplier = 0.5f;

  [SerializeField]
  private float walkSeconds = 0.2f;

  [SerializeField]
  protected AudioSource walkSound;

  [SerializeField]
  private Ease walkEase = Ease.OutQuad;

  [SerializeField]
  private Ease walkEaseRewind = Ease.InQuad;

  [SerializeField]
  private float gravityAcceleration = 9.8f;

  [SerializeField]
  private float climbApexOffset = 0.15f;

  [SerializeField]
  private float climbDurationMultiplier = 0.6f;

  private MotionHandle _motion;

  public IReadOnlyCollection<GameStage.Rule> Rules => rules.Distinct().ToImmutableList();

  public async UniTask WalkAsync(
    ((float x, float z) past, (float x, float z) current) movement,
    bool rewind,
    CancellationToken ct
  )
  {
    if (walkSound)
    {
      walkSound.Play();
    }
    await AnimateAsync(
      () => Walk(movement, rewind),
      ct
    );
  }

  public async UniTask FallAsync(
    (float pastY, float currentY) movement,
    bool rewind,
    CancellationToken ct
  )
  {
    var (pastY, currentY) = (movement.pastY, movement.currentY);
    var target =
      new Vector3(
        transform.localPosition.x,
        rewind ? pastY : currentY,
        transform.localPosition.z
      );
    await AnimateAsync(
      () => (
        FreeFall(
          transform.localPosition.y,
          target.y,
          DurationMultiplierOf(rewind)
        ),
        target
      ),
      ct
    );
  }

  public async UniTask ClimbAsync(
    (Vector3 past, Vector3 current) movement,
    bool rewind,
    CancellationToken ct
  )
  {
    if (walkSound)
    {
      walkSound.Play();
    }
    var start = transform.localPosition;
    var target = rewind ? movement.past : movement.current;
    var apexY = Mathf.Max(start.y, target.y) + climbApexOffset;
    var multiplier = DurationMultiplierOf(rewind) * climbDurationMultiplier;
    var arc = MoveArc(apexY, target.y, multiplier);
    await AnimateAsync(
      () => (
        LSequence.Create()
          .Join(arc)
          .Join(LinearMoveXZ((start.x, start.z), (target.x, target.z), arc.Duration))
          .Run(),
        target
      ),
      ct
    );
  }

  protected async UniTask AnimateAsync(
    Func<(MotionHandle, Vector3 target)> animation,
    CancellationToken ct)
  {
    _motion.TryCancel();
    var (motion, target) = animation();
    try
    {
      _motion = motion;
      await _motion.ToUniTask(
        CancelBehavior.Cancel,
        cancelAwaitOnMotionCanceled: false,
        ct
      );
    }
    finally
    {
      transform.localPosition = target;
    }
  }

  protected MotionHandle LinearMoveXZ(
    (float x, float z) from,
    (float x, float z) to,
    float duration
  ) =>
    LMotion.Create(new Vector2(from.x, from.z), new Vector2(to.x, to.z), duration)
      .BindToLocalPositionXZ(transform);

  protected static MotionHandle Callback(Action action) =>
    LMotion.Create(0f, 0f, 0f).WithOnComplete(action).RunWithoutBinding();

  protected (MotionHandle, Vector3) Walk(
    ((float x, float z) past, (float x, float z) current) movement,
    bool rewind
  )
  {
    var targetX = rewind ? movement.past.x : movement.current.x;
    var targetZ = rewind ? movement.past.z : movement.current.z;
    var from = transform.localPosition;
    var motion =
      LMotion.Create(
          new Vector2(from.x, from.z),
          new Vector2(targetX, targetZ),
          walkSeconds * DurationMultiplierOf(rewind)
        ).WithEase(rewind ? walkEaseRewind : walkEase)
        .BindToLocalPositionXZ(transform);
    return (motion, new Vector3(targetX, from.y, targetZ));
  }

  private MotionHandle FreeFall(
    float fromY,
    float toY,
    float durationMultiplier
  )
  {
    return
      LMotion.Create(fromY, toY, FreeFallSeconds(fromY, toY) * durationMultiplier)
        .WithEase(fromY < toY ? Ease.OutQuad : Ease.InQuad)
        .BindToLocalPositionY(transform);
  }

  protected MotionHandle MoveArc(
    float apex,
    float target,
    float durationMultiplier
  ) => LSequence.Create()
    .Append(FreeFall(transform.localPosition.y, apex, durationMultiplier))
    .Append(FreeFall(apex, target, durationMultiplier))
    .Run();

  private float FreeFallSeconds(float y0, float y1) =>
    Mathf.Sqrt(2 * Mathf.Abs(y1 - y0) / gravityAcceleration);

  private float DurationMultiplierOf(bool rewind) =>
    rewind ? rewindDurationMultiplier : 1f;

}
