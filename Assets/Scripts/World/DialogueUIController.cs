using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hộp thoại Cư dân (mở bằng phím T gần NPC): hiển thị tên, chức danh, thanh Tim,
/// hội thoại theo mùa/thời tiết/lễ hội, nút Trò chuyện (+Tim) và nút Tặng quà từ Hotbar.
/// </summary>
public class DialogueUIController : MonoBehaviour
{
    public static DialogueUIController Instance { get; private set; }

    [Header("Thành phần UI Hội thoại")]
    public GameObject dialoguePanel;
    public TMP_Text speakerNameText;
    public TMP_Text heartsText;
    public TMP_Text dialogueBodyText;
    public Button chatButton;
    public Button giftButton;
    public TMP_Text giftButtonText;
    public Button closeButton;

    public bool IsOpen { get; private set; }
    public VillagerNPC CurrentVillager { get; private set; }

    private CameraFollow cachedCamera;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (chatButton != null)
        {
            chatButton.onClick.RemoveAllListeners();
            chatButton.onClick.AddListener(HandleChatClicked);
        }
        if (giftButton != null)
        {
            giftButton.onClick.RemoveAllListeners();
            giftButton.onClick.AddListener(HandleGiftClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseDialogue);
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    void OnEnable()
    {
        VillagerNPC.OnAnyDialogueRequested += OpenDialogue;
    }

    void OnDisable()
    {
        VillagerNPC.OnAnyDialogueRequested -= OpenDialogue;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseDialogue();
    }

    public void OpenDialogue(VillagerNPC npc)
    {
        if (npc == null) return;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        CurrentVillager = npc;
        IsOpen = true;
        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        AudioManager.Play(SoundId.UIOpen, 0.65f, 0.02f);
        RefreshUI(npc.GetContextualGreeting());
    }

    public void CloseDialogue()
    {
        if (!IsOpen) return;
        IsOpen = false;
        CurrentVillager = null;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    private void HandleChatClicked()
    {
        if (CurrentVillager == null) return;
        string response = CurrentVillager.PerformDailyChat();
        RefreshUI(response);
    }

    private void HandleGiftClicked()
    {
        if (CurrentVillager == null) return;
        HotbarManager hb = FindAnyObjectByType<HotbarManager>();
        ItemData held = hb != null ? hb.CurrentItem : null;

        string response = CurrentVillager.ReceiveGift(held, out bool accepted);
        if (accepted && hb != null && held != null)
            hb.ConsumeItemByData(held, 1);

        RefreshUI(response);
    }

    private void RefreshUI(string message)
    {
        if (CurrentVillager == null) return;

        if (speakerNameText != null)
            speakerNameText.text = $"<b>{CurrentVillager.villagerName}</b>  <size=78%><color=#B2BEC3>({CurrentVillager.roleTitle})</color></size>";

        if (heartsText != null)
        {
            int filled = CurrentVillager.HeartLevel;
            string hearts = new string('♥', filled) + new string('♡', 10 - filled);
            heartsText.text = $"<color=#FF7675>{hearts}</color>  <size=82%>({CurrentVillager.friendshipPoints}/1000)</size>";
        }

        if (dialogueBodyText != null)
            dialogueBodyText.text = message;

        HotbarManager hb = FindAnyObjectByType<HotbarManager>();
        ItemData held = hb != null ? hb.CurrentItem : null;
        if (giftButtonText != null)
        {
            giftButtonText.text = held != null
                ? $"Tặng: {held.itemName}"
                : "Tặng Quà (Cầm trên tay)";
        }
        if (giftButton != null)
            giftButton.interactable = !CurrentVillager.GiftedToday && held != null;
    }
}
