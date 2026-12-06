using System;
using System.Threading;
using Cysharp.Threading.Tasks;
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

  public override Func<CancellationToken, UniTask> CoverInstant()
  {
    overlay.gameObject.SetActive(true);
    overlay.blocksRaycasts = true;
    overlay.alpha = 1f;

    return RevealAsync;
  }

  public override async UniTask<Func<CancellationToken, UniTask>> CoverAsync(CancellationToken ct)
  {
    try
    {
      overlay.alpha = 0f;
      overlay.gameObject.SetActive(true);
      overlay.blocksRaycasts = true;

      await LMotion.Create(0f, 1f, fadeOutSeconds)
        .WithEase(fadeOutEase)
        .Bind(x => overlay.alpha = x)
        .ToUniTask(ct);

      return RevealAsync;
    }
    finally
    {
      overlay.alpha = 1f;
    }
  }

  private async UniTask RevealAsync(CancellationToken ct)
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
      .ToUniTask(ct);
    Destroy(gameObject);
  }
}
