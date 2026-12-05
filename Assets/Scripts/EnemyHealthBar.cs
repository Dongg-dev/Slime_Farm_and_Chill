using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class EnemyHealthBar : MonoBehaviour
{
    [Header("Tham chiếu")]
    public EnemyHealth enemyHealth;
    public Transform followTarget;
    public GameObject barRoot;
    public Image fillImage;

    [Header("Hiển thị")]
    public float heightAboveTarget = 1.85f;
    public float smoothSpeed = 12f;
    public bool hideWhenFull = true;

    private float targetFill = 1f;
    private static Sprite cachedWhiteSprite;

    void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        ResolveFollowTarget();
        EnsureUI();

        if (enemyHealth != null)
            SyncFromHealth(enemyHealth.currentHP, enemyHealth.maxHP, true);
        else
            SetVisible(false);
    }

    void OnEnable()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (enemyHealth != null)
        {
            enemyHealth.OnHealthChanged += HandleHealthChanged;
            enemyHealth.OnDied += HandleDied;
            SyncFromHealth(enemyHealth.currentHP, enemyHealth.maxHP, true);
        }
    }

    void OnDisable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.OnHealthChanged -= HandleHealthChanged;
            enemyHealth.OnDied -= HandleDied;
        }
    }

    void LateUpdate()
    {
        UpdatePositionAndBillboard();

        if (barRoot != null && barRoot.activeSelf)
        {
            if (fillImage != null && !Mathf.Approximately(fillImage.fillAmount, targetFill))
                fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, targetFill, Time.deltaTime * smoothSpeed);
        }
    }

    private void ResolveFollowTarget()
    {
        if (followTarget != null) return;

        Transform root = enemyHealth != null ? enemyHealth.transform : transform.parent;
        if (root == null) return;

        SkinnedMeshRenderer smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (smr != null && smr.rootBone != null)
            followTarget = smr.rootBone;
        else
            followTarget = root;
    }

    private void UpdatePositionAndBillboard()
    {
        ResolveFollowTarget();
        if (followTarget != null)
            transform.position = followTarget.position + Vector3.up * heightAboveTarget;

        if (barRoot != null && barRoot.activeSelf)
        {
            Camera cam = Camera.main;
            if (cam != null)
                transform.forward = cam.transform.forward;
        }
    }

    public void EnsureUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            if (canvas.worldCamera == null && Camera.main != null)
                canvas.worldCamera = Camera.main;
        }

        RectTransform rootRect = GetComponent<RectTransform>();
        if (rootRect != null && rootRect.sizeDelta == Vector2.zero)
            rootRect.sizeDelta = new Vector2(140f, 18f);

        if (barRoot == null)
        {
            Transform existingRoot = transform.Find("BarRoot");
            if (existingRoot != null)
                barRoot = existingRoot.gameObject;
        }

        if (barRoot == null)
        {
            barRoot = new GameObject("BarRoot", typeof(RectTransform), typeof(Image));
            barRoot.transform.SetParent(transform, false);
            RectTransform br = barRoot.GetComponent<RectTransform>();
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;

            Image bg = barRoot.GetComponent<Image>();
            bg.sprite = GetFallbackWhiteSprite();
            bg.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
            bg.raycastTarget = false;
        }

        if (fillImage == null)
        {
            Transform existingFill = barRoot.transform.Find("Fill");
            if (existingFill != null)
                fillImage = existingFill.GetComponent<Image>();
        }

        if (fillImage == null)
        {
            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(barRoot.transform, false);
            RectTransform fr = fillObj.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = new Vector2(2f, 2f);
            fr.offsetMax = new Vector2(-2f, -2f);

            fillImage = fillObj.GetComponent<Image>();
            fillImage.sprite = GetFallbackWhiteSprite();
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
            fillImage.color = new Color(0.92f, 0.22f, 0.22f, 1f);
            fillImage.raycastTarget = false;
        }
        else if (fillImage.sprite == null)
        {
            fillImage.sprite = GetFallbackWhiteSprite();
        }
    }

    private void HandleHealthChanged(float currentHP, float maxHP)
    {
        SyncFromHealth(currentHP, maxHP, false);
    }

    private void HandleDied()
    {
        SetVisible(false);
    }

    private void SyncFromHealth(float currentHP, float maxHP, bool instant)
    {
        float safeMax = Mathf.Max(1f, maxHP);
        targetFill = Mathf.Clamp01(currentHP / safeMax);

        if (instant && fillImage != null)
            fillImage.fillAmount = targetFill;

        bool isDamaged = currentHP < safeMax - 0.001f;
        bool isAlive = currentHP > 0f && (enemyHealth == null || !enemyHealth.IsDead);
        bool shouldShow = isAlive && (!hideWhenFull || isDamaged);
        SetVisible(shouldShow);
    }

    private void SetVisible(bool visible)
    {
        if (barRoot != null && barRoot.activeSelf != visible)
            barRoot.SetActive(visible);

        if (visible)
            UpdatePositionAndBillboard();
    }

    private static Sprite GetFallbackWhiteSprite()
    {
        if (cachedWhiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        return cachedWhiteSprite;
    }
}
