using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

public sealed class PauseViewButtonGroup : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private Button resumeButton;

  [SerializeField]
  private Button returnToTitleButton;

  [SerializeField]
  private Vector3 positionOffset = new(-100f, 0f, 0f);

  [SerializeField]
  private float fadeInSeconds = 0.7f;

  [SerializeField]
  private float fadeOutSeconds = 0.4f;

  private Vector3? _originalPosition;

  public async UniTask FadeInAsync(CancellationToken ct)
  {
    try
    {
      group.interactable = false;
      group.blocksRaycasts = false;

      _originalPosition ??= transform.localPosition;
      transform.localPosition -= positionOffset;
      var moveTask =
        LMotion.Create(
          transform.localPosition,
          (Vector3)_originalPosition,
          fadeInSeconds
        ).WithEase(Ease.OutQuad)
        .BindToLocalPosition(transform)
        .ToUniTask(ct);
      var fadeInTask =
        LMotion.Create(group.alpha, 1f, fadeInSeconds)
          .WithEase(Ease.InOutQuad)
          .Bind(x => group.alpha = x)
          .ToUniTask(ct);
      await UniTask.WhenAll(moveTask, fadeInTask);
    }
    finally
    {
      group.interactable = true;
      group.blocksRaycasts = true;
    }
  }

  public async UniTask FadeOutAsync(CancellationToken ct)
  {
    group.interactable = false;
    group.blocksRaycasts = false;
    _originalPosition ??= transform.localPosition;
    var moveTask =
      LMotion.Create(
        transform.localPosition,
        (Vector3)_originalPosition - positionOffset,
        fadeOutSeconds
      ).WithEase(Ease.OutQuad)
      .BindToLocalPosition(transform)
      .ToUniTask(ct);
    var fadeOutTask =
      LMotion.Create(group.alpha, 0f, fadeOutSeconds)
        .WithEase(Ease.InOutQuad)
        .Bind(x => group.alpha = x)
        .ToUniTask(ct);
    await UniTask.WhenAll(moveTask, fadeOutTask);
  }

  public async UniTask WaitForResumeButtonClickAsync(
    CancellationToken ct
  )
  {
    await resumeButton.OnClickAsync(ct);
  }

  public async UniTask WaitForReturnButtonClickAsync(
    CancellationToken ct
  ) => await returnToTitleButton.OnClickAsync(ct);
}
