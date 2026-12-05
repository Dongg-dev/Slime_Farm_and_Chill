using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffHUDUI : MonoBehaviour
{
    private class BuffSlotView
    {
        public GameObject root;
        public ActiveBuff buff;
        public TMP_Text timerText;
    }

    [Header("Tham chiếu UI & Hệ thống")]
    public PlayerBuffManager buffManager;
    public Transform buffContainer;
    public GameObject buffSlotPrefab;

    private readonly List<BuffSlotView> spawnedViews = new List<BuffSlotView>();
    private PlayerBuffManager subscribedManager;

    public int ActiveSlotCount => spawnedViews.Count;

    void Awake()
    {
        ResolveReferences();
    }

    void OnEnable()
    {
        ResolveReferences();
        SubscribeBuffManager();
        RebuildBuffUI();
    }

    void OnDisable()
    {
        UnsubscribeBuffManager();
    }

    void Update()
    {
        if (subscribedManager == null)
            SubscribeBuffManager();

        UpdateCountdowns();
    }

    public void ResolveReferences()
    {
        if (buffManager == null)
            buffManager = PlayerBuffManager.Instance != null ? PlayerBuffManager.Instance : FindAnyObjectByType<PlayerBuffManager>();
        if (buffContainer == null)
            buffContainer = transform;
    }

    public void SubscribeBuffManager()
    {
        if (buffManager == null)
            buffManager = PlayerBuffManager.Instance != null ? PlayerBuffManager.Instance : FindAnyObjectByType<PlayerBuffManager>();

        if (buffManager == subscribedManager) return;

        UnsubscribeBuffManager();
        subscribedManager = buffManager;
        if (subscribedManager != null)
            subscribedManager.OnBuffsChanged += RebuildBuffUI;
    }

    public void UnsubscribeBuffManager()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnBuffsChanged -= RebuildBuffUI;
            subscribedManager = null;
        }
    }

    public void RebuildBuffUI()
    {
        ClearViews();

        if (buffContainer == null || buffManager == null || buffManager.activeBuffs == null)
            return;

        for (int i = 0; i < buffManager.activeBuffs.Count; i++)
        {
            ActiveBuff buff = buffManager.activeBuffs[i];
            if (buff == null || buff.remainingDuration <= 0f) continue;

            GameObject slotObj = CreateBuffSlotObject();
            if (slotObj == null) continue;

            Color effectColor = PlayerBuffManager.GetEffectColor(buff.effectType);

            Outline outline = slotObj.GetComponent<Outline>() ?? slotObj.AddComponent<Outline>();
            outline.effectColor = effectColor;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;

            Transform iconTr = slotObj.transform.Find("Icon");
            Image iconImg = iconTr != null ? iconTr.GetComponent<Image>() : null;

            Transform badgeTr = slotObj.transform.Find("BadgeText");
            TMP_Text badgeTmp = badgeTr != null ? badgeTr.GetComponent<TMP_Text>() : null;

            if (iconImg != null)
            {
                if (buff.icon != null)
                {
                    iconImg.sprite = buff.icon;
                    iconImg.color = Color.white;
                    iconImg.enabled = true;
                    if (badgeTmp != null) badgeTmp.gameObject.SetActive(false);
                }
                else
                {
                    iconImg.enabled = false;
                    if (badgeTmp != null)
                    {
                        badgeTmp.gameObject.SetActive(true);
                        badgeTmp.text = PlayerBuffManager.GetShortEffectLabel(buff.effectType);
                        badgeTmp.color = effectColor;
                    }
                }
            }

            Transform timerTr = slotObj.transform.Find("TimerText");
            TMP_Text timerTmp = timerTr != null ? timerTr.GetComponent<TMP_Text>() : slotObj.GetComponentInChildren<TMP_Text>(true);
            if (timerTmp != null)
                timerTmp.text = $"{Mathf.CeilToInt(buff.remainingDuration)}s";

            spawnedViews.Add(new BuffSlotView
            {
                root = slotObj,
                buff = buff,
                timerText = timerTmp
            });
        }
    }

    public void UpdateCountdowns()
    {
        for (int i = spawnedViews.Count - 1; i >= 0; i--)
        {
            BuffSlotView view = spawnedViews[i];
            if (view == null || view.root == null || view.buff == null || view.buff.remainingDuration <= 0f)
            {
                if (view != null && view.root != null)
                {
                    view.root.SetActive(false);
                    view.root.transform.SetParent(null, false);
                    CropMutationVisualUtility.SafeDestroy(view.root);
                }
                spawnedViews.RemoveAt(i);
                continue;
            }

            if (view.timerText != null)
                view.timerText.text = $"{Mathf.CeilToInt(view.buff.remainingDuration)}s";
        }
    }

    public void ClearViews()
    {
        for (int i = 0; i < spawnedViews.Count; i++)
        {
            if (spawnedViews[i] != null && spawnedViews[i].root != null)
            {
                GameObject go = spawnedViews[i].root;
                go.SetActive(false);
                go.transform.SetParent(null, false);
                CropMutationVisualUtility.SafeDestroy(go);
            }
        }
        spawnedViews.Clear();
    }

    private GameObject CreateBuffSlotObject()
    {
        if (buffSlotPrefab != null)
            return Instantiate(buffSlotPrefab, buffContainer, false);

        GameObject obj = new GameObject("BuffSlotItem", typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(buffContainer, false);
        obj.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 54f);

        Image bg = obj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.10f, 0.14f, 0.86f);
        bg.raycastTarget = false;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.layer = LayerMask.NameToLayer("UI");
        iconObj.transform.SetParent(obj.transform, false);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 1f);
        iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.anchoredPosition = new Vector2(0f, -4f);
        iconRt.sizeDelta = new Vector2(28f, 28f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject badgeObj = new GameObject("BadgeText", typeof(RectTransform));
        badgeObj.layer = LayerMask.NameToLayer("UI");
        badgeObj.transform.SetParent(obj.transform, false);
        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 0.36f);
        badgeRt.anchorMax = new Vector2(1f, 1f);
        badgeRt.offsetMin = Vector2.zero;
        badgeRt.offsetMax = Vector2.zero;
        TextMeshProUGUI badgeTmp = badgeObj.AddComponent<TextMeshProUGUI>();
        badgeTmp.fontSize = 13f;
        badgeTmp.fontStyle = FontStyles.Bold;
        badgeTmp.alignment = TextAlignmentOptions.Center;
        badgeTmp.raycastTarget = false;

        GameObject timerObj = new GameObject("TimerText", typeof(RectTransform));
        timerObj.layer = LayerMask.NameToLayer("UI");
        timerObj.transform.SetParent(obj.transform, false);
        RectTransform timerRt = timerObj.GetComponent<RectTransform>();
        timerRt.anchorMin = new Vector2(0f, 0f);
        timerRt.anchorMax = new Vector2(1f, 0.42f);
        timerRt.offsetMin = Vector2.zero;
        timerRt.offsetMax = Vector2.zero;
        TextMeshProUGUI timerTmp = timerObj.AddComponent<TextMeshProUGUI>();
        timerTmp.fontSize = 13f;
        timerTmp.fontStyle = FontStyles.Bold;
        timerTmp.alignment = TextAlignmentOptions.Center;
        timerTmp.color = Color.white;
        timerTmp.raycastTarget = false;

        return obj;
    }
}
