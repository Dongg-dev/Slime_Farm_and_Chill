using UnityEngine;

/// <summary>
/// Hiệu ứng mở cửa sổ Modal mượt mà (Scale 0.93 -> 1.0 + Fade Alpha 0 -> 1 giống modalIn CSS).
/// </summary>
public class PastelModalAnimator : MonoBehaviour
{
    public float duration = 0.22f;
    private CanvasGroup cg;
    private float elapsed;
    private bool playing;

    void Awake() => EnsureCanvasGroup();

    void OnEnable()
    {
        EnsureCanvasGroup();
        elapsed = 0f;
        playing = true;
        cg.alpha = 0f;
        transform.localScale = Vector3.one * 0.93f;
    }

    private void EnsureCanvasGroup()
    {
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        if (!playing) return;
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        float c1 = 1.4f;
        float c3 = c1 + 1f;
        float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

        cg.alpha = Mathf.SmoothStep(0f, 1f, t);
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.93f, 1f, eased);

        if (t >= 1f)
        {
            cg.alpha = 1f;
            transform.localScale = Vector3.one;
            playing = false;
        }
    }
}
