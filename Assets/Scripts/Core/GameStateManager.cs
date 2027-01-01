using System;
using UnityEngine;

public enum GameState
{
    Gameplay,
    UIOpen,
    Minigame,
    Paused,
    Sleeping,
    DaySummary,
    Fainted
}

/// <summary>
/// Trung tâm quản lý trạng thái game (Gameplay / UIOpen / Minigame / Paused / Sleeping / DaySummary / Fainted),
/// đồng bộ Time.timeScale, con trỏ chuột và đóng các cửa sổ UI đang mở.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Gameplay;

    public bool IsPaused { get; private set; }
    public bool IsDaySummaryOpen { get; private set; }
    public bool IsFainted { get; private set; }

    public event Action<GameState, GameState> OnStateChanged;

    private InventoryUIController cachedInventoryUI;
    private HotbarManager cachedHotbar;
    private CameraFollow cachedCamera;

    public static bool GameplayBlocked =>
        Instance != null && Instance.CurrentState != GameState.Gameplay;

    public static bool MovementBlocked =>
        Instance != null && Instance.ShouldBlockMovement();

    public static bool CameraPaused =>
        Instance != null && Instance.ShouldPauseCamera();

    public static bool HasPauseController =>
        PauseSettingsUI.Instance != null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveReferences();
    }

    void Start()
    {
        ResolveReferences();
        RefreshState(forceNotify: true);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    void Update()
    {
        RefreshState(forceNotify: false);
    }

    public void ResolveReferences()
    {
        if (cachedInventoryUI == null)
            cachedInventoryUI = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        if (cachedHotbar == null)
            cachedHotbar = FindAnyObjectByType<HotbarManager>(FindObjectsInactive.Include);
        if (cachedCamera == null)
            cachedCamera = FindAnyObjectByType<CameraFollow>(FindObjectsInactive.Include);
    }

    public bool IsAnyGameplayWindowOpen()
    {
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        if (JournalUIController.Instance != null && JournalUIController.Instance.IsOpen) return true;
        if (CookingUIController.Instance != null && CookingUIController.Instance.IsOpen) return true;
        if (SlimeRanchUIController.Instance != null && SlimeRanchUIController.Instance.IsOpen) return true;
        if (DialogueUIController.Instance != null && DialogueUIController.Instance.IsOpen) return true;
        if (WorldMapUIController.Instance != null && WorldMapUIController.Instance.IsFullMapOpen) return true;
        if (StarseaVoyageUI.Instance != null && StarseaVoyageUI.Instance.IsOpen) return true;
        if (SettlerRecruitUI.Instance != null && SettlerRecruitUI.Instance.IsOpen) return true;
        if (cachedInventoryUI != null && cachedInventoryUI.IsOpen) return true;
        if (cachedHotbar != null && cachedHotbar.IsInventoryOpen) return true;
        return false;
    }

    public bool IsAnyMinigameActive()
    {
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        if (PlayerFishing.IsAnyFishingActive) return true;
        return false;
    }

    public bool CloseAllGameplayWindows()
    {
        ResolveReferences();
        bool closedAny = false;

        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
        {
            ShopUIController.Instance.CloseShop();
            closedAny = true;
        }
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
        {
            ForgeUIController.Instance.CloseForge();
            closedAny = true;
        }
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)
        {
            BlacksmithUIController.Instance.CloseWorkshop();
            closedAny = true;
        }
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
        {
            CraftingUIController.Instance.CloseCrafting();
            closedAny = true;
        }
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen)
        {
            ChestUIController.Instance.CloseChest();
            closedAny = true;
        }
        if (JournalUIController.Instance != null && JournalUIController.Instance.IsOpen)
        {
            JournalUIController.Instance.CloseJournal();
            closedAny = true;
        }
        if (CookingUIController.Instance != null && CookingUIController.Instance.IsOpen)
        {
            CookingUIController.Instance.CloseCooking();
            closedAny = true;
        }
        if (SlimeRanchUIController.Instance != null && SlimeRanchUIController.Instance.IsOpen)
        {
            SlimeRanchUIController.Instance.CloseRanch();
            closedAny = true;
        }
        if (DialogueUIController.Instance != null && DialogueUIController.Instance.IsOpen)
        {
            DialogueUIController.Instance.CloseDialogue();
            closedAny = true;
        }
        if (WorldMapUIController.Instance != null && WorldMapUIController.Instance.IsFullMapOpen)
        {
            WorldMapUIController.Instance.CloseFullMap();
            closedAny = true;
        }
        if (StarseaVoyageUI.Instance != null && StarseaVoyageUI.Instance.IsOpen)
        {
            StarseaVoyageUI.Instance.CloseVoyage();
            closedAny = true;
        }
        if (SettlerRecruitUI.Instance != null && SettlerRecruitUI.Instance.IsOpen)
        {
            SettlerRecruitUI.Instance.CloseRecruitUI();
            closedAny = true;
        }
        if (cachedInventoryUI != null && cachedInventoryUI.IsOpen)
        {
            cachedInventoryUI.CloseInventory();
            closedAny = true;
        }
        else if (cachedHotbar != null && cachedHotbar.IsInventoryOpen)
        {
            cachedHotbar.ToggleInventory();
            closedAny = true;
        }

        if (closedAny)
            RefreshState(forceNotify: false);

        return closedAny;
    }

    public void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        IsPaused = paused;
        Time.timeScale = IsPaused ? 0f : 1f;
        ApplyOverlayCursorAndCamera(IsPaused || IsDaySummaryOpen || IsFainted);
        RefreshState(forceNotify: true);
    }

    public void SetDaySummaryOpen(bool open)
    {
        if (IsDaySummaryOpen == open) return;
        IsDaySummaryOpen = open;
        if (open)
            CloseAllGameplayWindows();
        ApplyOverlayCursorAndCamera(IsPaused || IsDaySummaryOpen || IsFainted);
        RefreshState(forceNotify: true);
    }

    public void SetFainted(bool fainted)
    {
        if (IsFainted == fainted) return;
        IsFainted = fainted;
        if (fainted)
            CloseAllGameplayWindows();
        ApplyOverlayCursorAndCamera(IsPaused || IsDaySummaryOpen || IsFainted);
        RefreshState(forceNotify: true);
    }

    public bool ShouldBlockMovement()
    {
        if (IsPaused || IsDaySummaryOpen || IsFainted) return true;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (IsAnyGameplayWindowOpen()) return true;
        return false;
    }

    public bool ShouldPauseCamera()
    {
        if (IsPaused || IsDaySummaryOpen || IsFainted) return true;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (IsAnyGameplayWindowOpen()) return true;
        return false;
    }

    private void ApplyOverlayCursorAndCamera(bool modalOpen)
    {
        ResolveReferences();

        if (modalOpen)
        {
            if (cachedCamera != null)
                cachedCamera.IsCameraPaused = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!IsAnyGameplayWindowOpen() && !IsAnyMinigameActive())
        {
            if (cachedCamera != null)
                cachedCamera.IsCameraPaused = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void RefreshState(bool forceNotify)
    {
        GameState resolved = ResolveCurrentState();
        if (resolved == CurrentState && !forceNotify)
            return;

        GameState prev = CurrentState;
        CurrentState = resolved;
        OnStateChanged?.Invoke(prev, CurrentState);
    }

    private GameState ResolveCurrentState()
    {
        if (IsPaused) return GameState.Paused;
        if (IsFainted) return GameState.Fainted;
        if (IsDaySummaryOpen) return GameState.DaySummary;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return GameState.Sleeping;
        if (IsAnyMinigameActive()) return GameState.Minigame;
        if (IsAnyGameplayWindowOpen()) return GameState.UIOpen;
        return GameState.Gameplay;
    }
}
