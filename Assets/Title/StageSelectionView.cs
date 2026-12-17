using System;
using System.Collections.Generic;
using System.Linq;
using TatsuyaMukai.ClosedSwitch;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageSelectionView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private List<StageButton> stageButtons;

  [SerializeField]
  private List<World> worlds;

  [SerializeField]
  private Button previousButton;

  [SerializeField]
  private CanvasGroup previousGroup;

  [SerializeField]
  private Button nextButton;

  [SerializeField]
  private CanvasGroup nextGroup;

  [SerializeField]
  private Button backButton;

  public AsyncFunc<Result> ShowAsync(AsyncAction cancel) => async ct =>
  {
    var world = 0;
    ShowWorld(world);
    group.SetVisible(true);
    while (true)
    {
      var choice =
        await Race(
          stageButtons
            .Zip(
              worlds[world].Stages,
              (it, stage) => Clicked<Choice>(it.Button, new Choice.Finish(new Result.Selected(stage)))
            )
            .Append(Clicked<Choice>(previousButton, new Choice.Turn(-1)))
            .Append(Clicked<Choice>(nextButton, new Choice.Turn(1)))
            .Append(async token =>
            {
              await Race(Clicked(backButton), cancel).Dispatch(token);
              return new Choice.Finish(new Result.Back());
            })
        ).Dispatch(ct);
      switch (choice)
      {
        case Choice.Turn(var offset):
          world += offset;
          ShowWorld(world);
          continue;
        case Choice.Finish(var result):
          group.SetVisible(false);
          return result;
      }
    }
  };

  private void ShowWorld(int world)
  {
    var stageCount = worlds[world].Stages.Count;
    foreach (var (it, i) in stageButtons.Select((it, i) => (it, i)))
    {
      it.Button.gameObject.SetActive(i < stageCount);
      it.Label.text = $"{world + 1} - {i + 1}";
    }
    previousGroup.SetVisible(0 < world);
    nextGroup.SetVisible(world < worlds.Count - 1);
  }

  [Closed]
  public abstract record Result
  {
    private Result() { }

    public sealed record Selected(GameStagePreset Stage) : Result;

    public sealed record Back : Result;
  }

  [Closed]
  private abstract record Choice
  {
    private Choice() { }

    public sealed record Turn(int Offset) : Choice;

    public sealed record Finish(Result Result) : Choice;
  }

  [Serializable]
  public struct StageButton
  {
    [SerializeField]
    private Button button;

    [SerializeField]
    private TMP_Text label;

    public readonly Button Button => button;

    public readonly TMP_Text Label => label;
  }

  [Serializable]
  public struct World
  {
    [SerializeField]
    private List<GameStagePreset> stages;

    public readonly IReadOnlyList<GameStagePreset> Stages => stages;
  }
}
