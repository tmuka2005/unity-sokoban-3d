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
  private OptionsView options;

  [SerializeField]
  private Prefab<TransitionView> startTransition;

  public AsyncFunc<(StagePosition result, AsyncAction fadeIn, Preferences pref)> PlayAsync(
    StageCatalog catalog,
    StageProgress progress,
    Transform transitionParent,
    AsyncAction fadeIn,
    Preferences pref
  ) => async ct =>
  {
    await fadeIn.Dispatch(ct);
    options.ApplyVolumes(pref);
    music.Play();
    await LMotion.Create(overlay.alpha, 1f, overlayShowSeconds)
      .WithEase(overlayEase)
      .Bind(x => overlay.alpha = x)
      .ToValueTask(ct);
    overlay.blocksRaycasts = true;
    overlay.interactable = true;
    return await WaitForActionAsync(catalog, progress, transitionParent, pref).Dispatch(ct);
  };

  private AsyncFunc<(StagePosition, AsyncAction, Preferences)> WaitForActionAsync(
    StageCatalog catalog,
    StageProgress progress,
    Transform transitionParent,
    Preferences pref
  ) => async ct =>
  {
    using var inputActions = new PlayerInputActions();
    var uiInput = inputActions.UI;
    uiInput.Enable();
    using var disableInput = new Disposable(uiInput.Disable);
    var cancel = Performed(uiInput.Cancel);

    while (true)
    {
      var result =
        await Race(
          Clicked(startButton).OnWin<MenuResult>(async ct1 =>
          {
            submitSound.Play();
            menuGroup.SetVisible(false);
            return await stageSelection.ShowAsync(catalog, progress, cancel).Dispatch(ct1) switch
            {
              StageSelectionView.Result.Selected(var stage) => new MenuResult.StartGame(stage),
              StageSelectionView.Result.Back => new MenuResult.ReturnToMenu(),
            };
          }),
          Clicked(settingsButton).OnWin<MenuResult>(async ct1 =>
          {
            submitSound.Play();
            menuGroup.SetVisible(false);
            pref = await options.ShowAsync(pref, cancel).Dispatch(ct1);
            return new MenuResult.ReturnToMenu();
          }),
          Clicked(creditsButton).OnWin<MenuResult>(async ct1 =>
          {
            submitSound.Play();
            menuGroup.SetVisible(false);
            await credits.ShowAsync(cancel).Dispatch(ct1);
            return new MenuResult.ReturnToMenu();
          })
        ).Dispatch(ct);
      switch (result)
      {
        case MenuResult.StartGame(var stage):
          submitSound.Play();
          transitionParent.CreateChild(startTransition, out var transition);
          return (stage, await transition.CoverAsync().Dispatch(ct), pref);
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

    public sealed record StartGame(StagePosition Stage) : MenuResult;

    public sealed record ReturnToMenu : MenuResult;
  }
}
