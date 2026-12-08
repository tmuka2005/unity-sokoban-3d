using System.Threading.Tasks;
using LitMotion;
using TatsuyaMukai.ClosedSwitch;
using UnityEngine;

public sealed class PauseView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup overlay;

  [SerializeField]
  private float fadeInSeconds = 0.1f;

  [SerializeField]
  private float fadeOutSeconds = 0.2f;

  [SerializeField]
  private PauseViewButtonGroup buttonGroup;

  [SerializeField]
  private AudioClip showSound;

  [SerializeField]
  private float showSoundPitch = 1f;

  public AsyncFunc<Result> ShowAndWaitForAction(
    AudioSource audio,
    PlayerInputActions.GameActions gameInput
  ) => async ct =>
  {
    using var inputActions = new PlayerInputActions();
    var uiInput = inputActions.UI;
    bool resume = true;
    try
    {
      gameInput.Disable();
      uiInput.Enable();
      gameObject.SetActive(true);

      audio.pitch = showSoundPitch;
      audio.PlayOneShot(showSound);

      await LMotion.Create(overlay.alpha, 1f, fadeInSeconds)
        .WithEase(Ease.OutQuad)
        .Bind(x => overlay.alpha = x)
        .ToValueTask(ct);
      overlay.interactable = true;
      overlay.blocksRaycasts = true;
      await buttonGroup.FadeInAsync().Dispatch(ct);

      var anim =
        await Race(
          WaitForResumeAction(uiInput),
          WaitForReturnToTitleAction()
        ).Dispatch(ct);
      overlay.interactable = false;
      var ret = await anim.Dispatch(ct);
      resume = ret switch
      {
        Result.Resume => true,
        Result.ReturnToTitle => false,
      };

      return ret;
    }
    finally
    {
      overlay.interactable = false;
      overlay.blocksRaycasts = false;
      uiInput.Disable();
      if (resume)
      {
        gameObject.SetActive(false);
        gameInput.Enable();
      }
    }
  };

  private AsyncFunc<AsyncFunc<Result>> WaitForResumeAction(
    PlayerInputActions.UIActions inputAction
  ) => async ct =>
  {
    await Race(
      buttonGroup.WaitForResumeButtonClickAsync(),
      Performed(inputAction.Cancel)
    ).Dispatch(ct);

    return async innerCt =>
    {
      await buttonGroup.FadeOutAsync().Dispatch(innerCt);

      await LMotion.Create(overlay.alpha, 0f, fadeOutSeconds)
        .WithEase(Ease.OutQuad)
        .Bind(x => overlay.alpha = x)
        .ToValueTask(innerCt);

      return new Result.Resume();
    };
  };

  private AsyncFunc<AsyncFunc<Result>> WaitForReturnToTitleAction() => async ct =>
  {
    await buttonGroup.WaitForReturnButtonClickAsync().Dispatch(ct);
    return _ => Task.FromResult<Result>(new Result.ReturnToTitle());
  };

  [Closed]
  public abstract record Result
  {
    private Result() { }

    public sealed record Resume : Result;

    public sealed record ReturnToTitle : Result;
  }
}
