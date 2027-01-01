using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Cư dân cắm trại gặp ngẫu nhiên trên Tiểu Đảo Hoang:
/// Đứng gần nhấn [F] để trò chuyện và mời về sinh sống & làm việc tại Đảo Nhà!
/// </summary>
public class RecruitableSettlerNPC : MonoBehaviour
{
    public static event Action<RecruitableSettlerNPC> OnAnyRecruitDialogueRequested;

    public SettlerDefinition definition;
    public float interactRadius = 3.5f;
    public KeyCode interactKey = KeyCode.F;
    public bool HasBeenInvited { get; private set; }

    private Transform player;
    private GameObject promptGo;
    private TMP_Text promptText;

    void Start()
    {
        FindPlayer();
        BuildPrompt();
    }

    void Update()
    {
        if (player == null) FindPlayer();
        if (player == null) return;

        bool blocked = GameStateManager.GameplayBlocked;
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;

        if (promptGo != null)
        {
            bool show = inRange && !blocked;
            if (promptGo.activeSelf != show) promptGo.SetActive(show);
            if (show && Camera.main != null)
                promptGo.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !blocked && Input.GetKeyDown(interactKey))
            OnAnyRecruitDialogueRequested?.Invoke(this);
    }

    public void MarkInvited()
    {
        HasBeenInvited = true;
        if (promptText != null && definition != null)
            promptText.text = $"✓ {definition.displayName} sẽ về Đảo Nhà cùng bạn!";
    }

    private void BuildPrompt()
    {
        promptGo = new GameObject("SettlerPrompt", typeof(Canvas));
        promptGo.transform.SetParent(transform, false);
        promptGo.transform.localPosition = new Vector3(0f, 2.55f, 0f);
        promptGo.transform.localScale = Vector3.one * 0.01f;
        promptGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(promptGo.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        string nameStr = definition != null ? definition.displayName : "Người Lữ Hành";
        tmp.text = $"★ Nhấn [{interactKey}] Gặp gỡ {nameStr}";
        tmp.fontSize = 36f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.50f);
        tmp.rectTransform.sizeDelta = new Vector2(560f, 68f);
        promptText = tmp;
        promptGo.SetActive(false);
    }

    private void FindPlayer()
    {
        ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
        if (mv != null) player = mv.transform;
    }
}
