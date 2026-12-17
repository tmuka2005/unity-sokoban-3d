using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageButton : MonoBehaviour
{
  [SerializeField]
  private Button button;

  [SerializeField]
  private TMP_Text label;

  [SerializeField]
  private GameObject clearedMarker;

  public Button Button => button;

  public void Show(StagePosition position, bool cleared)
  {
    label.text = position.Label;
    clearedMarker.SetActive(cleared);
  }
}
