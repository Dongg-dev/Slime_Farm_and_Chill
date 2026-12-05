using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PickupNotificationUI : MonoBehaviour
{
    private class ActiveToast
    {
        public GameObject root;
        public CanvasGroup canvasGroup;
        public Image iconImage;
        public Image backgroundImage;
        public TMP_Text labelText;
        public ItemData item;
        public MutationInstance mutation;
        public int totalAmount;
        public float elapsedTime;

        public bool IsMutated => mutation != null && mutation.IsValid;
    }

    [Header("Tham chiếu UI & Hệ thống")]
    public HotbarManager hotbarManager;
    public Transform notificationContainer;
    public GameObject toastPrefab;

    [Header("Cài đặt hiển thị & gộp dòng")]
    [Min(0.1f)]
    public float stackWindowSeconds = 1.5f;
    [Min(0.2f)]
    public float toastDuration = 2.5f;
    [Min(0.1f)]
    public float fadeOutDuration = 0.6f;
    [Min(1)]
    public int maxVisibleToasts = 8;

    private readonly List<ActiveToast> activeToasts = new List<ActiveToast>();
    private HotbarManager subscribedManager;

    public int ActiveToastCount => activeToasts.Count;

    void Awake()
    {
        ResolveReferences();
    }

    void OnEnable()
    {
        ResolveReferences();
        SubscribeHotbar();
    }

    void OnDisable()
    {
        UnsubscribeHotbar();
    }

    void Update()
    {
        if (subscribedManager == null)
            SubscribeHotbar();

        AdvanceTimers(Time.deltaTime);
    }

    public void ResolveReferences()
    {
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (notificationContainer == null)
            notificationContainer = transform;
    }

    public void SubscribeHotbar()
    {
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();

        if (hotbarManager == subscribedManager) return;

        UnsubscribeHotbar();
        subscribedManager = hotbarManager;
        if (subscribedManager != null)
            subscribedManager.OnItemAdded += HandleItemAdded;
    }

    public void UnsubscribeHotbar()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnItemAdded -= HandleItemAdded;
            subscribedManager = null;
        }
    }

    public void HandleItemAdded(ItemData item, int amount, MutationInstance mutation)
    {
        if (item == null || amount <= 0 || notificationContainer == null)
            return;

        bool isMutated = mutation != null && mutation.IsValid;

        // 1. Nếu là vật phẩm thường giống dòng đang hiện (< 1.5s), cộng dồn số lượng và reset timer
        if (!isMutated)
        {
            for (int i = activeToasts.Count - 1; i >= 0; i--)
            {
                ActiveToast existing = activeToasts[i];
                if (existing == null || existing.root == null) continue;
                if (!existing.IsMutated && existing.item == item && existing.elapsedTime <= stackWindowSeconds)
                {
                    existing.totalAmount += amount;
                    existing.elapsedTime = 0f;
                    if (existing.canvasGroup != null)
                        existing.canvasGroup.alpha = 1f;
                    UpdateToastText(existing);
                    return;
                }
            }
        }

        // 2. Giới hạn số lượng dòng hiển thị tối đa để tránh tràn màn hình
        while (activeToasts.Count >= Mathf.Max(1, maxVisibleToasts))
        {
            RemoveToastAt(0);
        }

        // 3. Tạo dòng thông báo mới
        GameObject toastObj = CreateToastInstance();
        if (toastObj == null) return;

        toastObj.transform.SetAsLastSibling();

        CanvasGroup cg = toastObj.GetComponent<CanvasGroup>() ?? toastObj.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        Image iconImg = FindToastIconImage(toastObj);
        if (iconImg != null)
        {
            iconImg.sprite = item.icon;
            iconImg.enabled = (item.icon != null);
        }

        Image bgImg = toastObj.GetComponent<Image>();
        TMP_Text label = toastObj.GetComponentInChildren<TMP_Text>(true);

        MutationInstance storedMut = null;
        if (isMutated)
        {
            storedMut = mutation.Clone();
            storedMut.EnsureQualityEvaluated();

            if (bgImg != null)
            {
                Outline outline = bgImg.GetComponent<Outline>() ?? bgImg.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(2f, -2f);
                outline.useGraphicAlpha = false;
                outline.effectColor = storedMut.GetRarityColor();
                outline.enabled = true;
            }
        }
        else if (bgImg != null)
        {
            Outline outline = bgImg.GetComponent<Outline>();
            if (outline != null)
                outline.enabled = false;
        }

        ActiveToast toast = new ActiveToast
        {
            root = toastObj,
            canvasGroup = cg,
            iconImage = iconImg,
            backgroundImage = bgImg,
            labelText = label,
            item = item,
            mutation = storedMut,
            totalAmount = amount,
            elapsedTime = 0f
        };

        UpdateToastText(toast);
        activeToasts.Add(toast);
    }

    public void AdvanceTimers(float deltaTime)
    {
        if (deltaTime <= 0f || activeToasts.Count == 0) return;

        float life = Mathf.Max(0.2f, toastDuration);
        float fadeDur = Mathf.Clamp(fadeOutDuration, 0.05f, life);
        float fadeStart = life - fadeDur;

        for (int i = activeToasts.Count - 1; i >= 0; i--)
        {
            ActiveToast toast = activeToasts[i];
            if (toast == null || toast.root == null)
            {
                activeToasts.RemoveAt(i);
                continue;
            }

            toast.elapsedTime += deltaTime;
            if (toast.elapsedTime >= life)
            {
                RemoveToastAt(i);
            }
            else if (toast.canvasGroup != null)
            {
                if (toast.elapsedTime > fadeStart)
                {
                    float t = (toast.elapsedTime - fadeStart) / Mathf.Max(0.01f, fadeDur);
                    toast.canvasGroup.alpha = Mathf.Clamp01(1f - t);
                }
                else
                {
                    toast.canvasGroup.alpha = 1f;
                }
            }
        }
    }

    public void ClearAllToasts()
    {
        for (int i = activeToasts.Count - 1; i >= 0; i--)
            RemoveToastAt(i);
    }

    private void RemoveToastAt(int index)
    {
        if (index < 0 || index >= activeToasts.Count) return;
        ActiveToast toast = activeToasts[index];
        activeToasts.RemoveAt(index);
        if (toast != null && toast.root != null)
        {
            toast.root.SetActive(false);
            toast.root.transform.SetParent(null, false);
            CropMutationVisualUtility.SafeDestroy(toast.root);
        }
    }

    private static void UpdateToastText(ActiveToast toast)
    {
        if (toast == null || toast.labelText == null || toast.item == null) return;

        if (toast.IsMutated)
        {
            toast.mutation.EnsureQualityEvaluated();
            string rarityHex = ColorUtility.ToHtmlStringRGB(toast.mutation.GetRarityColor());
            toast.labelText.text = $"+{toast.totalAmount} <color=#{rarityHex}>{toast.item.itemName} [{toast.mutation.mutationName}]</color>";
        }
        else
        {
            toast.labelText.text = $"+{toast.totalAmount} {toast.item.itemName}";
        }
    }

    private GameObject CreateToastInstance()
    {
        if (toastPrefab != null)
            return Instantiate(toastPrefab, notificationContainer, false);

        GameObject obj = new GameObject("PickupToastItem", typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(notificationContainer, false);

        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.minHeight = 46f;
        le.preferredHeight = 46f;

        Image bg = obj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.10f, 0.14f, 0.82f);
        bg.raycastTarget = false;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.layer = LayerMask.NameToLayer("UI");
        iconObj.transform.SetParent(obj.transform, false);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(26f, 0f);
        iconRt.sizeDelta = new Vector2(34f, 34f);
        Image icon = iconObj.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        GameObject lblObj = new GameObject("Label", typeof(RectTransform));
        lblObj.layer = LayerMask.NameToLayer("UI");
        lblObj.transform.SetParent(obj.transform, false);
        RectTransform lblRt = lblObj.GetComponent<RectTransform>();
        lblRt.anchorMin = Vector2.zero;
        lblRt.anchorMax = Vector2.one;
        lblRt.offsetMin = new Vector2(52f, 4f);
        lblRt.offsetMax = new Vector2(-12f, -4f);
        TextMeshProUGUI tmp = lblObj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 17f;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return obj;
    }

    private static Image FindToastIconImage(GameObject toastObj)
    {
        Transform iconTr = toastObj.transform.Find("Icon");
        if (iconTr != null && iconTr.TryGetComponent<Image>(out Image found))
            return found;

        Image[] imgs = toastObj.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < imgs.Length; i++)
        {
            if (imgs[i].gameObject != toastObj)
                return imgs[i];
        }
        return null;
    }
}
