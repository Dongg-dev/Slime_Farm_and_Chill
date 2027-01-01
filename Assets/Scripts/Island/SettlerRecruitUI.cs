using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ trò chuyện & chiêu mộ Cư dân khi gặp họ cắm trại trên Tiểu Đảo Hoang.
/// </summary>
public class SettlerRecruitUI : MonoBehaviour
{
    public static SettlerRecruitUI Instance { get; private set; }

    [Header("UI Refs (tự gán bởi ProceduralIslandSetupTool)")]
    public GameObject recruitPanel;
    public TMP_Text nameText;
    public TMP_Text roleText;
    public TMP_Text dialogueText;
    public TMP_Text benefitText;
    public Button inviteButton;
    public TMP_Text inviteButtonText;
    public Button closeButton;

    public bool IsOpen => recruitPanel != null && recruitPanel.activeSelf;

    private RecruitableSettlerNPC activeNpc;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (inviteButton != null) inviteButton.onClick.AddListener(OnClickInvite);
        if (closeButton != null) closeButton.onClick.AddListener(CloseRecruitUI);
        if (recruitPanel != null) recruitPanel.SetActive(false);
    }

    void OnEnable()
    {
        RecruitableSettlerNPC.OnAnyRecruitDialogueRequested += OpenForNpc;
    }

    void OnDisable()
    {
        RecruitableSettlerNPC.OnAnyRecruitDialogueRequested -= OpenForNpc;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            CloseRecruitUI();
    }

    public void OpenForNpc(RecruitableSettlerNPC npc)
    {
        if (npc == null || npc.definition == null || recruitPanel == null) return;

        activeNpc = npc;
        SettlerDefinition def = npc.definition;
        bool alreadyRecruited = npc.HasBeenInvited ||
            (IslandSettlerManager.Instance != null && IslandSettlerManager.Instance.IsRecruited(def.settlerId));

        if (nameText != null) nameText.text = def.displayName;
        if (roleText != null) roleText.text = $"Nghề nghiệp: {def.roleTitle}";
        if (dialogueText != null)
        {
            dialogueText.text = alreadyRecruited
                ? "\"Mình đã thu dọn hành lý xong xuôi rồi! Bạn cứ quay về Đảo Nhà trước nhé, mình sẽ mở quầy ở Quảng Trường chờ bạn!\""
                : $"\"{def.introDialogue}\"";
        }
        if (benefitText != null)
            benefitText.text = $"★ Lợi ích khi về đảo sống & làm việc:\n{def.workBenefitSummary}";

        RefreshInviteButton(alreadyRecruited);

        recruitPanel.SetActive(true);
        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.03f);
        SetModalCursor(true);
    }

    public void CloseRecruitUI()
    {
        if (recruitPanel != null) recruitPanel.SetActive(false);
        activeNpc = null;

        bool otherOpen = GameStateManager.Instance != null &&
            (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsAnyGameplayWindowOpen());
        if (!otherOpen)
            SetModalCursor(false);
    }

    private void OnClickInvite()
    {
        if (activeNpc == null || activeNpc.definition == null) return;

        if (IslandSettlerManager.Instance != null &&
            IslandSettlerManager.Instance.RecruitSettler(activeNpc.definition.settlerId))
        {
            activeNpc.MarkInvited();
            if (dialogueText != null)
                dialogueText.text = "\"Tuyệt vời quá!! Mình sẽ thu dọn lều trại ngay và dựng sạp ở Quảng Trường Đảo Nhà chờ bạn về nhé!\"";
            RefreshInviteButton(true);
        }
    }

    private void RefreshInviteButton(bool alreadyRecruited)
    {
        if (inviteButton != null)
            inviteButton.interactable = !alreadyRecruited;

        if (inviteButtonText != null)
            inviteButtonText.text = alreadyRecruited
                ? "✓ Đã mời về Đảo Nhà!"
                : "★ Mời về sống & làm việc tại Đảo Nhà";
    }

    private static void SetModalCursor(bool open)
    {
        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null) cam.IsCameraPaused = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }
}
