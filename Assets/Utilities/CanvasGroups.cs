using UnityEngine;

public static class CanvasGroups
{
  public static void SetVisible(this CanvasGroup self, bool visible)
  {
    self.blocksRaycasts = visible;
    self.interactable = visible;
    self.alpha = visible ? 1f : 0f;
  }
}
