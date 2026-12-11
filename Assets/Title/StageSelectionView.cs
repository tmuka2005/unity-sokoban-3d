using System;
using System.Collections.Generic;
using System.Linq;
using TatsuyaMukai.ClosedSwitch;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageSelectionView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private List<StageEntry> stages;

  [SerializeField]
  private Button backButton;

  public AsyncFunc<Result> ShowAsync() => async ct =>
  {
    group.SetVisible(true);
    var result =
      await Race(
        stages
          .Select(it => Clicked<Result>(it.Button, new Result.Selected(it.Stage)))
          .Append(Clicked<Result>(backButton, new Result.Back()))
      ).Dispatch(ct);
    group.SetVisible(false);
    return result;
  };

  [Closed]
  public abstract record Result
  {
    private Result() { }

    public sealed record Selected(GameStagePreset Stage) : Result;

    public sealed record Back : Result;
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
