/// <summary>
/// Biến tĩnh truyền thông điệp nhẹ giữa MainMenu Scene và Game Scene:
/// - New Island (Tên đảo + Seed + Quần xã -> ProceduralIsland.unity)
/// - Continue / Load Slot (tự đọc sceneName + IslandProfile từ file JSON)
/// </summary>
public static class SceneBootContext
{
    public const string MainMenuSceneName = "MainMenu";
    public const string ProceduralIslandSceneName = "ProceduralIsland";
    public const string MainGameSceneName = "CropMutationTestMap";

    private static bool hasPendingLoadSlot = false;
    private static int pendingLoadSlot = -1;

    private static bool hasIslandProfile = false;
    private static IslandProfile pendingIslandProfile;

    public static void RequestNewGame()
    {
        hasPendingLoadSlot = false;
        pendingLoadSlot = -1;
        hasIslandProfile = false;
        pendingIslandProfile = null;
    }

    public static void RequestNewIsland(IslandProfile profile)
    {
        hasPendingLoadSlot = false;
        pendingLoadSlot = -1;
        hasIslandProfile = profile != null;
        pendingIslandProfile = profile != null ? profile.Clone() : null;
    }

    public static void RequestLoadSlot(int slotIndex, IslandProfile savedIslandProfile = null)
    {
        hasPendingLoadSlot = true;
        pendingLoadSlot = slotIndex;
        hasIslandProfile = savedIslandProfile != null && savedIslandProfile.islandSeed != 0;
        pendingIslandProfile = hasIslandProfile ? savedIslandProfile.Clone() : null;
    }

    public static bool TryGetIslandProfile(out IslandProfile profile)
    {
        if (hasIslandProfile && pendingIslandProfile != null)
        {
            profile = pendingIslandProfile.Clone();
            return true;
        }
        profile = null;
        return false;
    }

    public static bool ConsumePendingLoadSlot(out int slotIndex)
    {
        if (hasPendingLoadSlot)
        {
            slotIndex = pendingLoadSlot;
            hasPendingLoadSlot = false;
            pendingLoadSlot = -1;
            return true;
        }

        slotIndex = -1;
        return false;
    }
}
