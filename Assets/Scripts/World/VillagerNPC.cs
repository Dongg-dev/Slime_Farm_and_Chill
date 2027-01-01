using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SavedVillagerState
{
    public string villagerId;
    public int friendshipPoints;
    public int lastTalkedDay;
    public int lastGiftedDay;
}

/// <summary>
/// Gắn lên các cư dân / thương nhân trong làng (phím T để trò chuyện & tặng quà — không xung đột phím F của ShopNPC).
/// Có chỉ số Thân thiết (0–10 Tim), hội thoại thay đổi theo 4 Mùa / Thời tiết / Lễ hội và sở thích quà tặng riêng.
/// </summary>
public class VillagerNPC : MonoBehaviour
{
    public static readonly List<VillagerNPC> AllVillagers = new List<VillagerNPC>();
    public static event Action<VillagerNPC> OnAnyDialogueRequested;

    [Header("Hồ sơ Cư dân")]
    public string villagerId = "villager_default";
    public string villagerName = "Bác Nông Dân";
    public string roleTitle = "Thương nhân Chợ Nông Sản";
    public string[] lovedItemIds = new[] { "Item_Apple", "Item_Carrot", "Item_GoldenPeach" };

    [Header("Tương tác (Phím T)")]
    [Min(1f)] public float interactRadius = 3.4f;
    public KeyCode talkKey = KeyCode.T;

    [Header("Tình cảm & Quà tặng (100 điểm = 1 Tim, tối đa 10 Tim)")]
    [Range(0, 1000)] public int friendshipPoints = 0;
    public int lastTalkedDay = 0;
    public int lastGiftedDay = 0;

    public int HeartLevel => Mathf.Clamp(friendshipPoints / 100, 0, 10);
    public bool TalkedToday => lastTalkedDay >= GetCurrentDay();
    public bool GiftedToday => lastGiftedDay >= GetCurrentDay();

    private Transform player;

    void OnEnable()
    {
        if (!AllVillagers.Contains(this))
            AllVillagers.Add(this);
    }

    void OnDisable()
    {
        AllVillagers.Remove(this);
    }

    void Start()
    {
        FindPlayer();
    }

    void Update()
    {
        if (player == null) FindPlayer();
        if (player == null || GameStateManager.GameplayBlocked) return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= interactRadius && Input.GetKeyDown(talkKey))
            OnAnyDialogueRequested?.Invoke(this);
    }

    public string GetContextualGreeting()
    {
        Season season = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.currentSeason : Season.Spring;
        WeatherType weather = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.currentWeather : WeatherType.Sunny;

        if (FestivalManager.Instance != null && FestivalManager.Instance.IsFestivalActiveToday)
            return $"Chúc mừng {FestivalManager.Instance.ActiveFestivalName}! Cả thung lũng hôm nay rộn ràng quá, chúc nông trại của bạn bội thu nhé!";

        if (HeartLevel >= 5)
            return $"Bạn thân mến! Thấy bạn ghé thăm là ngày hôm nay tươi sáng hẳn lên. Nông trại dạo này có giống cây đột biến nào mới chưa?";

        if (weather == WeatherType.Storm)
            return "Ngoài trời đang bão to quá! Nghe nói cây trồng gặp mưa bão dễ sinh ra biến thể đột biến hiếm lắm đấy, nhưng nhớ giữ sức khỏe nhé.";
        if (weather == WeatherType.Rain)
            return "Trời mưa thế này đỡ hẳn công tưới ruộng, lại là thời điểm cá hiếm dễ cắn câu nhất!";
        if (weather == WeatherType.Snow)
            return "Tuyết rơi phủ trắng cả khu chợ rồi. Mùa đông cây thường lớn chậm, nhưng đừng quên nấu món ăn nóng ở Bếp Lửa nhé!";

        return season switch
        {
            Season.Spring => "Chào buổi sáng! Mùa Xuân là thời điểm tuyệt vời để gieo hạt và thử bón phân kích đột biến đấy.",
            Season.Summer => "Nắng Mùa Hè rực rỡ quá! Nếu mệt quá thì ra bãi biển hóng gió, câu cá biển hoặc nhặt dừa mát lạnh nhé.",
            Season.Autumn => "Mùa Thu lá vàng rơi đẹp thật. Đây là mùa thu hoạch lớn nhất năm, cố gắng tích lũy thêm vàng nhé!",
            Season.Winter => "Gió Mùa Đông se lạnh rồi. Bạn có thể xuống hang đào quặng và rèn vũ khí xịn trên Đe Rèn trong lúc chờ xuân sang!",
            _ => "Chào bạn! Chúc một ngày làm việc vui vẻ!"
        };
    }

    public string PerformDailyChat()
    {
        int today = GetCurrentDay();
        if (lastTalkedDay < today)
        {
            lastTalkedDay = today;
            friendshipPoints = Mathf.Clamp(friendshipPoints + 15, 0, 1000);
            AudioManager.Play(SoundId.ItemPickup, 0.7f, 0.04f);

            if (HeartLevel >= 3 && EconomyManager.Instance != null && UnityEngine.Random.value < 0.25f)
            {
                EconomyManager.Instance.AddGold(50);
                return $"Cảm ơn bạn đã trò chuyện cùng mình! Tặng bạn chút quà nhỏ (+50 G, +15 Thân thiết | {HeartLevel}/10 ♥).";
            }

            return $"Rất vui được nói chuyện với bạn hôm nay! (+15 Thân thiết | Hiện tại: {HeartLevel}/10 ♥)";
        }

        return "Hôm nay chúng ta đã trò chuyện rồi, nhưng lúc nào rảnh cứ ghé chơi nhé!";
    }

    public string ReceiveGift(ItemData item, out bool accepted)
    {
        accepted = false;
        if (item == null)
            return "Hãy cầm một vật phẩm trên Hotbar trước khi tặng quà nhé!";

        int today = GetCurrentDay();
        if (lastGiftedDay >= today)
            return "Hôm nay bạn đã tặng quà cho mình rồi! Ngày mai quay lại nhé.";

        lastGiftedDay = today;
        accepted = true;

        string id = GameAssetRegistry.GetAssetId(item);
        bool isLoved = false;
        if (lovedItemIds != null)
        {
            for (int i = 0; i < lovedItemIds.Length; i++)
            {
                if (string.Equals(lovedItemIds[i], id, StringComparison.OrdinalIgnoreCase))
                {
                    isLoved = true;
                    break;
                }
            }
        }

        int gain = isLoved ? 45 : 20;
        friendshipPoints = Mathf.Clamp(friendshipPoints + gain, 0, 1000);
        AudioManager.Play(isLoved ? SoundId.MutationSparkle : SoundId.ItemPickup, 0.8f, 0.03f);

        return isLoved
            ? $"Ôi trời ơi, {item.itemName} là món mình thích nhất luôn!! Cảm ơn bạn nhiều lắm! (+{gain} Thân thiết | {HeartLevel}/10 ♥)"
            : $"Cảm ơn món quà {item.itemName} của bạn nhé, chu đáo quá! (+{gain} Thân thiết | {HeartLevel}/10 ♥)";
    }

    public static List<SavedVillagerState> ExportAllStates()
    {
        List<SavedVillagerState> list = new List<SavedVillagerState>();
        for (int i = 0; i < AllVillagers.Count; i++)
        {
            VillagerNPC v = AllVillagers[i];
            if (v == null) continue;
            list.Add(new SavedVillagerState
            {
                villagerId = v.villagerId,
                friendshipPoints = v.friendshipPoints,
                lastTalkedDay = v.lastTalkedDay,
                lastGiftedDay = v.lastGiftedDay
            });
        }
        return list;
    }

    public static void RestoreAllStates(List<SavedVillagerState> saved)
    {
        if (saved == null) return;
        for (int i = 0; i < AllVillagers.Count; i++)
        {
            VillagerNPC v = AllVillagers[i];
            if (v == null) continue;
            for (int j = 0; j < saved.Count; j++)
            {
                if (saved[j] != null && string.Equals(saved[j].villagerId, v.villagerId, StringComparison.OrdinalIgnoreCase))
                {
                    v.friendshipPoints = Mathf.Clamp(saved[j].friendshipPoints, 0, 1000);
                    v.lastTalkedDay = saved[j].lastTalkedDay;
                    v.lastGiftedDay = saved[j].lastGiftedDay;
                    break;
                }
            }
        }
    }

    private static int GetCurrentDay()
    {
        if (SeasonWeatherManager.Instance != null) return SeasonWeatherManager.Instance.currentDay;
        if (TimeManager.Instance != null) return TimeManager.Instance.currentDay;
        return 1;
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else
        {
            ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
            if (mv != null) player = mv.transform;
        }
    }
}
