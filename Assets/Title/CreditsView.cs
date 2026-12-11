using UnityEngine;
using UnityEngine.UI;

public sealed class CreditsView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private Button backButton;

  public AsyncAction ShowAsync() => async ct =>
  {
    group.SetVisible(true);
    await Clicked(backButton).Dispatch(ct);
    group.SetVisible(false);
  };
}
