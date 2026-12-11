using LitMotion;
using TatsuyaMukai.ClosedSwitch;
using UnityEngine;
using UnityEngine.UI;

public sealed class TitleView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup overlay;

  [SerializeField]
  private Ease overlayEase = Ease.InQuad;

  [SerializeField]
  private float overlayShowSeconds = 1.5f;

  [SerializeField]
  private AudioSource music;

  [SerializeField]
  private AudioSource submitSound;

  [SerializeField]
  private AudioSource cancelSound;

  [SerializeField]
  private CanvasGroup menuGroup;

  [SerializeField]
  private Button startButton;

  [SerializeField]
  private Button settingsButton;

  [SerializeField]
  private Button creditsButton;

  [SerializeField]
  private StageSelectionView stageSelection;

  [SerializeField]
  private CreditsView credits;

  [SerializeField]
  private Prefab<TransitionView> startTransition;

  public AsyncFunc<(GameStagePreset result, AsyncAction fadeIn)> PlayAsync(
    Transform transitionParent,
    AsyncAction fadeIn
  ) => async ct =>
  {
    await fadeIn.Dispatch(ct);
    music.Play();
    await LMotion.Create(overlay.alpha, 1f, overlayShowSeconds)
      .WithEase(overlayEase)
      .Bind(x => overlay.alpha = x)
      .ToValueTask(ct);
    overlay.blocksRaycasts = true;
    overlay.interactable = true;
    return await WaitForActionAsync(transitionParent).Dispatch(ct);
  };

  private AsyncFunc<(GameStagePreset, AsyncAction)> WaitForActionAsync(
    Transform transitionParent
  ) => async ct =>
  {
    while (true)
    {
      var result =
        await Race(
          Clicked(startButton).OnWin<MenuResult>(async ct1 =>
          {
            submitSound.Play();
            menuGroup.SetVisible(false);
            return await stageSelection.ShowAsync().Dispatch(ct1) switch
            {
              StageSelectionView.Result.Selected(var stage) => new MenuResult.StartGame(stage),
              StageSelectionView.Result.Back => new MenuResult.ReturnToMenu(),
            };
          }),
          Clicked(creditsButton).OnWin<MenuResult>(async ct1 =>
          {
            submitSound.Play();
            menuGroup.SetVisible(false);
            await credits.ShowAsync().Dispatch(ct1);
            return new MenuResult.ReturnToMenu();
          })
        ).Dispatch(ct);
      switch (result)
      {
        case MenuResult.StartGame(var stage):
          submitSound.Play();
          transitionParent.CreateChild(startTransition, out var transition);
          return (stage, await transition.CoverAsync().Dispatch(ct));
        case MenuResult.ReturnToMenu:
          cancelSound.Play();
          menuGroup.SetVisible(true);
          continue;
      }
    }
  };

  [Closed]
  private abstract record MenuResult
  {
    private MenuResult() { }

    public sealed record StartGame(GameStagePreset Stage) : MenuResult;

    public sealed record ReturnToMenu : MenuResult;
  }
}
