using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class PauseViewButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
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

  private MotionHandle scaleMotion;

  private MotionHandle colorMotion;

  private Vector3? originalScale = null;

  private Color? originalColor = null;

  public void OnPointerEnter(PointerEventData eventData)
  {
    if (parent?.interactable != true)
    {
      return;
    }

    originalScale ??= text.transform.localScale;
    originalColor ??= text.color;
    Animate((Vector3)originalScale * scaleMultiplier, hoverColor);
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    originalScale ??= text.transform.localScale;
    originalColor ??= text.color;
    Animate((Vector3)originalScale, (Color)originalColor);
  }

  private void Animate(Vector3 scale, Color color)
  {
    scaleMotion.TryCancel();
    colorMotion.TryCancel();

    scaleMotion =
      LMotion.Create(text.transform.localScale, scale, animationSeconds)
        .WithEase(Ease.OutQuad)
        .BindToLocalScale(text.transform)
        .AddTo(this);

    colorMotion =
      LMotion.Create(text.color, color, animationSeconds)
        .WithEase(Ease.OutQuad)
        .Bind(x => text.color = x)
        .AddTo(this);
  }
}
