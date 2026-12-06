using UnityEngine;

public abstract class TransitionView : MonoBehaviour
{
  public abstract AsyncAction CoverInstant();

  public abstract AsyncFunc<AsyncAction> CoverAsync();
}
