using System;
using System.Collections.Generic;
using UnityEngine;

public readonly record struct StagePosition(int World, int Stage)
{
  public string Label => $"{World + 1} - {Stage + 1}";
}

[CreateAssetMenu(menuName = "Game/StageCatalog")]
public sealed class StageCatalog : ScriptableObject
{
  [Serializable]
  private struct World
  {
    [SerializeField]
    private List<GameStagePreset> stages;

    public readonly IReadOnlyList<GameStagePreset> Stages => stages;
  }

  [SerializeField]
  private List<World> worlds;

  public int WorldCount => worlds.Count;

  public int StageCount(int world) => worlds[world].Stages.Count;

  public GameStagePreset GetStage(StagePosition position) =>
    worlds[position.World].Stages[position.Stage];

  public StagePosition? GetNext(StagePosition position)
  {
    if (position.Stage + 1 < StageCount(position.World))
    {
      return new StagePosition(position.World, position.Stage + 1);
    }
    for (var world = position.World + 1; world < WorldCount; world++)
    {
      if (StageCount(world) > 0)
      {
        return new StagePosition(world, 0);
      }
    }
    return null;
  }
}
