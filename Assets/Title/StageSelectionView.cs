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
  private Transform entries;

  [SerializeField]
  private Prefab<StageButton> stageButton;

  private readonly List<StageButton> _buttons = new();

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

  public AsyncFunc<Result> ShowAsync(
    StageCatalog catalog,
    StageProgress progress,
    AsyncAction cancel
  ) => async ct =>
  {
    var world = 0;
    group.SetVisible(true);
    while (true)
    {
      var choices = ShowWorld(world, catalog, progress);
      var choice =
        await Race(
          choices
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
          continue;
        case Choice.Finish(var result):
          group.SetVisible(false);
          return result;
      }
    }
  };

  private List<AsyncFunc<Choice>> ShowWorld(int world, StageCatalog catalog, StageProgress progress)
  {
    var choices = new List<AsyncFunc<Choice>>();
    var count = catalog.StageCount(world);
    while (_buttons.Count < count)
    {
      entries.CreateChild(stageButton, out var view);
      view.transform.SetSiblingIndex(_buttons.Count);
      _buttons.Add(view);
    }
    for (var i = 0; i < _buttons.Count; i++)
    {
      var view = _buttons[i];
      view.gameObject.SetActive(i < count);
      if (i >= count)
      {
        continue;
      }
      var position = new StagePosition(world, i);
      view.Show(position, progress.IsCleared(catalog.GetStage(position)));
      choices.Add(Clicked<Choice>(view.Button, new Choice.Finish(new Result.Selected(position))));
    }
    previousGroup.SetVisible(world > 0);
    nextGroup.SetVisible(world + 1 < catalog.WorldCount);
    return choices;
  }

  [Closed]
  public abstract record Result
  {
    private Result() { }

    public sealed record Selected(StagePosition Position) : Result;

    public sealed record Back : Result;
  }

  [Closed]
  private abstract record Choice
  {
    private Choice() { }

    public sealed record Turn(int Offset) : Choice;

    public sealed record Finish(Result Result) : Choice;
  }
}
