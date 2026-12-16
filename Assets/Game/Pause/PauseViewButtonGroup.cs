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
  private Button retryButton;

  [SerializeField]
  private Button returnToTitleButton;

  [SerializeField]
  private Vector3 positionOffset = new(-100f, 0f, 0f);

  [SerializeField]
  private float fadeInSeconds = 0.7f;

  [SerializeField]
  private float fadeOutSeconds = 0.4f;

  private Vector3? _originalPosition;

  public AsyncAction FadeInAsync() => async ct =>
  {
    try
    {
      group.interactable = false;
      group.blocksRaycasts = false;

      _originalPosition ??= transform.localPosition;
      transform.localPosition -= positionOffset;
      await LSequence.Create()
        .Join(
          LMotion.Create(
            transform.localPosition,
            (Vector3)_originalPosition,
            fadeInSeconds
          ).WithEase(Ease.OutQuad)
          .BindToLocalPosition(transform)
        )
        .Join(
          LMotion.Create(group.alpha, 1f, fadeInSeconds)
            .WithEase(Ease.InOutQuad)
            .Bind(x => group.alpha = x)
        )
        .Run()
        .ToValueTask(ct);
    }
    finally
    {
      group.interactable = true;
      group.blocksRaycasts = true;
    }
  };

  public AsyncAction FadeOutAsync() => async ct =>
  {
    group.interactable = false;
    group.blocksRaycasts = false;
    _originalPosition ??= transform.localPosition;
    await LSequence.Create()
      .Join(
        LMotion.Create(
          transform.localPosition,
          (Vector3)_originalPosition - positionOffset,
          fadeOutSeconds
        ).WithEase(Ease.OutQuad)
        .BindToLocalPosition(transform)
      )
      .Join(
        LMotion.Create(group.alpha, 0f, fadeOutSeconds)
          .WithEase(Ease.InOutQuad)
          .Bind(x => group.alpha = x)
      )
      .Run()
      .ToValueTask(ct);
  };

  public AsyncAction WaitForResumeButtonClickAsync() => Clicked(resumeButton);

  public AsyncAction WaitForRetryButtonClickAsync() => Clicked(retryButton);

  public AsyncAction WaitForReturnButtonClickAsync() => Clicked(returnToTitleButton);
}
