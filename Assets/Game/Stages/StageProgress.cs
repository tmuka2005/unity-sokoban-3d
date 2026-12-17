using UnityEngine;

public sealed class StageProgress
{
  private static string Key(GameStagePreset stage) => $"cleared.{stage.Id}";

  public bool IsCleared(GameStagePreset stage) => PlayerPrefs.HasKey(Key(stage));

  public void MarkCleared(GameStagePreset stage)
  {
    if (IsCleared(stage))
    {
      return;
    }
    PlayerPrefs.SetInt(Key(stage), 1);
    PlayerPrefs.Save();
  }
}
