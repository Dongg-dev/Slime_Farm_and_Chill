using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Micro-interaction nảy bouncy mềm mại khi di chuột & nhấn nút (chạy mượt cả khi game Pause).
/// </summary>
public class PastelBouncyButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.045f;
    public float pressScale = 0.95f;
    public float speed = 16f;

    private Vector3 baseScale = Vector3.one;
    private bool baseCaptured;
    private bool hovered;
    private bool pressed;

    void Awake() => CaptureBase();

    void OnEnable()
    {
        CaptureBase();
        hovered = false;
        pressed = false;
        transform.localScale = baseScale;
    }

    void Update()
    {
        float mult = pressed ? pressScale : (hovered ? hoverScale : 1f);
        Vector3 target = baseScale * mult;
        if ((transform.localScale - target).sqrMagnitude > 0.00001f)
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * speed));
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData eventData) => pressed = true;
    public void OnPointerUp(PointerEventData eventData) => pressed = false;

    private void CaptureBase()
    {
        if (baseCaptured) return;
        baseScale = transform.localScale.sqrMagnitude > 0.01f ? transform.localScale : Vector3.one;
        baseCaptured = true;
    }
}
