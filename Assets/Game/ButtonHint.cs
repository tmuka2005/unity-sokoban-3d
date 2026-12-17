using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ButtonHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
  [SerializeField]
  private GameObject label;

  private TMP_Text _text;
  private MotionHandle _fade;

  private void Awake()
  {
    _text = label.GetComponent<TMP_Text>();
    _text.alpha = 0f;
  }

  public void OnPointerEnter(PointerEventData eventData)
  {
    label.SetActive(true);
    FadeTo(1f, 0.2f);
  }

  public void OnPointerExit(PointerEventData eventData) => FadeTo(0f, 0.1f);

  private void FadeTo(float alpha, float seconds)
  {
    _fade.TryCancel();
    _fade = LMotion.Create(_text.alpha, alpha, seconds)
      .WithEase(Ease.OutQuad)
      .WithOnComplete(() => label.SetActive(alpha > 0f))
      .Bind(value => _text.alpha = value);
  }

  private void OnDisable()
  {
    _fade.TryCancel();
    _text.alpha = 0f;
    label.SetActive(false);
  }
}
