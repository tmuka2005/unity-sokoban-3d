using System;
using System.Collections.Generic;
using System.Linq;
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
  private CanvasGroup initialButtonGroup;

  [SerializeField]
  private Button startButton;

  [SerializeField]
  private Button settingsButton;

  [SerializeField]
  private Button creditsButton;

  [SerializeField]
  private CanvasGroup stageSelectionGroup;

  [SerializeField]
  private List<StageEntry> stages;

  [SerializeField]
  private Button cancelStartButton;

  [SerializeField]
  private CanvasGroup creditsGroup;

  [SerializeField]
  private Button creditsBackButton;

  [SerializeField]
  private TransitionView startTransitionPrefab;

  public AsyncFunc<(GameStagePreset result, AsyncAction fadeIn)> PlayAsync(
    Transform parent,
    Preferences pref,
    AsyncAction fadeIn
  ) => async ct =>
  {
    using (parent.CreateChild(this, out var instantiated, copyIfExisting: false))
    {
      await fadeIn.Dispatch(ct);
      instantiated.music.Play();
      await LMotion.Create(instantiated.overlay.alpha, 1f, overlayShowSeconds)
        .WithEase(overlayEase)
        .Bind(x => instantiated.overlay.alpha = x)
        .ToValueTask(ct);
      instantiated.overlay.blocksRaycasts = true;
      instantiated.overlay.interactable = true;
      return await instantiated.WaitForActionAsync(parent).Dispatch(ct);
    }
  };

  private AsyncFunc<(GameStagePreset, AsyncAction)> WaitForActionAsync(
    Transform transitionParent
  ) => async ct =>
  {
    while (true)
    {
      var menu = await Race(WaitForStart(), WaitForShowCreditsAsync()).Dispatch(ct);
      switch (await menu.Dispatch(ct))
      {
        case Selection.Selected(var stage):
          transitionParent.CreateChild(startTransitionPrefab, out var transition);
          return (stage, await transition.CoverAsync().Dispatch(ct));
        case Selection.Back:
          continue;
      }
    }
  };

  private AsyncFunc<AsyncFunc<Selection>> WaitForStart() => async ct =>
  {
    await Clicked(startButton).Dispatch(ct);
    submitSound.Play();
    return async ct1 =>
    {
      initialButtonGroup.blocksRaycasts = false;
      initialButtonGroup.interactable = false;
      initialButtonGroup.alpha = 0f;

      stageSelectionGroup.blocksRaycasts = true;
      stageSelectionGroup.interactable = true;
      stageSelectionGroup.alpha = 1f;

      var selection =
        await Race(stages.Select(WaitForStageSelection).Append(WaitForCancelStart()))
          .Dispatch(ct1);
      if (selection is Selection.Back)
      {
        initialButtonGroup.blocksRaycasts = true;
        initialButtonGroup.interactable = true;
        initialButtonGroup.alpha = 1f;
      }
      stageSelectionGroup.blocksRaycasts = false;
      stageSelectionGroup.interactable = false;
      stageSelectionGroup.alpha = 0f;
      return selection;
    };
  };

  private AsyncFunc<Selection> WaitForStageSelection(StageEntry entry) => async ct =>
  {
    await Clicked(entry.Button).Dispatch(ct);
    submitSound.Play();
    return new Selection.Selected(entry.Stage);
  };

  private AsyncFunc<Selection> WaitForCancelStart() => async ct =>
  {
    await Clicked(cancelStartButton).Dispatch(ct);
    cancelSound.Play();
    return new Selection.Back();
  };

  private AsyncFunc<AsyncFunc<Selection>> WaitForShowCreditsAsync() => async ct =>
  {
    await Clicked(creditsButton).Dispatch(ct);
    submitSound.Play();
    return async ct1 =>
    {
      initialButtonGroup.blocksRaycasts = false;
      initialButtonGroup.interactable = false;
      initialButtonGroup.alpha = 0f;
      creditsGroup.blocksRaycasts = true;
      creditsGroup.interactable = true;
      creditsGroup.alpha = 1f;
      await Clicked(creditsBackButton).Dispatch(ct1);
      cancelSound.Play();
      creditsGroup.blocksRaycasts = false;
      creditsGroup.interactable = false;
      creditsGroup.alpha = 0f;
      initialButtonGroup.blocksRaycasts = true;
      initialButtonGroup.interactable = true;
      initialButtonGroup.alpha = 1f;
      return new Selection.Back();
    };
  };

  [Closed]
  private abstract record Selection
  {
    private Selection() { }

    public sealed record Selected(GameStagePreset Stage) : Selection;

    public sealed record Back : Selection;
  }

  [Serializable]
  public struct StageEntry
  {
    [SerializeField]
    private Button button;

    [SerializeField]
    private GameStagePreset stage;

    public readonly Button Button => button;

    public readonly GameStagePreset Stage => stage;
  }
}
