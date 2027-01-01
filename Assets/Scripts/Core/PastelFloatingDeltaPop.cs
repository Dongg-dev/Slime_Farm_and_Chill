using TMPro;
using UnityEngine;

/// <summary>
/// Chữ số nổi (-10 HP / -3 ⚡ / +20 HP) bật nảy rồi bay lên mờ dần trong 0.85 giây.
/// </summary>
public class PastelFloatingDeltaPop : MonoBehaviour
{
    public float duration = 0.85f;
    public float risePixels = 34f;

    private RectTransform rt;
    private TMP_Text txt;
    private Vector2 startPos;
    private float elapsed;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        txt = GetComponent<TMP_Text>();
    }

    void Start()
    {
        if (rt != null) startPos = rt.anchoredPosition;
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));

        if (rt != null)
        {
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            rt.anchoredPosition = startPos + new Vector2(0f, risePixels * easeOut);
            float pop = t < 0.2f ? Mathf.Lerp(0.75f, 1.16f, t / 0.2f) : Mathf.Lerp(1.16f, 0.96f, (t - 0.2f) / 0.8f);
            rt.localScale = Vector3.one * pop;
        }

        if (txt != null)
        {
            Color c = txt.color;
            c.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
            txt.color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}
