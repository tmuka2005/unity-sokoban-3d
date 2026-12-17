using UnityEngine;
using UnityEngine.UI;

public sealed class CreditsView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private Button backButton;

  public AsyncAction ShowAsync(AsyncAction cancel) => async ct =>
  {
    group.SetVisible(true);
    await Race(Clicked(backButton), cancel).Dispatch(ct);
    group.SetVisible(false);
  };
}
