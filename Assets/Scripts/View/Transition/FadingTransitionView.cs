using LitMotion;
using UnityEngine;

public sealed class FadingTransitionView : TransitionView
{
  [SerializeField]
  private CanvasGroup overlay;

  [SerializeField]
  private float fadeInSeconds = 2f;

  [SerializeField]
  private float fadeOutSeconds = 2f;

  [SerializeField]
  private Ease fadeInEase = Ease.InOutSine;

  [SerializeField]
  private Ease fadeOutEase = Ease.InOutSine;

  public override AsyncAction CoverInstant()
  {
    overlay.gameObject.SetActive(true);
    overlay.blocksRaycasts = true;
    overlay.alpha = 1f;

    return RevealAsync();
  }

  public override AsyncFunc<AsyncAction> CoverAsync() => async ct =>
  {
    try
    {
      overlay.alpha = 0f;
      overlay.gameObject.SetActive(true);
      overlay.blocksRaycasts = true;

      await LMotion.Create(0f, 1f, fadeOutSeconds)
        .WithEase(fadeOutEase)
        .Bind(x => overlay.alpha = x)
        .ToValueTask(ct);

      return RevealAsync();
    }
    finally
    {
      overlay.alpha = 1f;
    }
  };

  private AsyncAction RevealAsync() => async ct =>
  {
    if (gameObject == null)
    {
      return;
    }
    overlay.alpha = 1f;
    overlay.blocksRaycasts = true;
    overlay.gameObject.SetActive(true);
    await LMotion.Create(1f, 0f, fadeInSeconds)
      .WithEase(fadeInEase)
      .Bind(x => overlay.alpha = x)
      .ToValueTask(ct);
    Destroy(gameObject);
  };
}
