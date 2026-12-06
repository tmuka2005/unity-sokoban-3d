using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class TitleViewButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
  [SerializeField]
  private CanvasGroup parent;

  [SerializeField]
  private TMP_Text text;

  [SerializeField]
  private float scaleMultiplier = 1.1f;

  [SerializeField]
  private Color hoverColor = Color.yellow;

  [SerializeField]
  private float animationSeconds = 0.1f;

  private MotionHandle _scaleMotion;

  private MotionHandle _colorMotion;

  private Vector3? _originalScale;

  private Color? _originalColor;

  public void OnPointerEnter(PointerEventData eventData)
  {
    if (parent?.interactable != true)
    {
      return;
    }

    _originalScale ??= text.transform.localScale;
    _originalColor ??= text.color;
    Animate((Vector3)_originalScale * scaleMultiplier, hoverColor);
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    _originalScale ??= text.transform.localScale;
    _originalColor ??= text.color;
    Animate((Vector3)_originalScale, (Color)_originalColor);
  }

  private void Animate(Vector3 scale, Color color)
  {
    _scaleMotion.TryCancel();
    _colorMotion.TryCancel();

    _scaleMotion =
      LMotion.Create(text.transform.localScale, scale, animationSeconds)
        .WithEase(Ease.OutQuad)
        .BindToLocalScale(text.transform)
        .AddTo(this);

    _colorMotion =
      LMotion.Create(text.color, color, animationSeconds)
        .WithEase(Ease.OutQuad)
        .Bind(x => text.color = x)
        .AddTo(this);
  }
}
