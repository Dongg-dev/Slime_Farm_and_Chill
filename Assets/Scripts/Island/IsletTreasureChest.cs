using TMPro;
using UnityEngine;

/// <summary>
/// Rương Kho Báu Biển Sao sinh ngẫu nhiên trên mỗi Tiểu Đảo Hoang (nhấn F để mở nhận vàng + vật phẩm hiếm).
/// </summary>
public class IsletTreasureChest : MonoBehaviour
{
    public IslandBiome isletBiome = IslandBiome.Meadow;
    public float interactRadius = 2.8f;
    public KeyCode interactKey = KeyCode.F;

    private bool isOpened;
    private Transform player;
    private GameObject promptGo;
    private Transform lidTransform;

    void Start()
    {
        BuildVisual();
        FindPlayer();
    }

    void Update()
    {
        if (isOpened) return;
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
            OpenTreasure();
    }

    private void OpenTreasure()
    {
        if (isOpened) return;
        isOpened = true;
        if (promptGo != null) promptGo.SetActive(false);

        if (lidTransform != null)
            lidTransform.localRotation = Quaternion.Euler(-68f, 0f, 0f);

        int goldReward = Random.Range(150, 320);
        if (EconomyManager.Instance != null)
            EconomyManager.Instance.AddGold(goldReward);

        HotbarManager hb = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        string bonusItemName = string.Empty;

        if (hb != null && reg != null)
        {
            string rewardId = isletBiome switch
            {
                IslandBiome.Tropical => "Pearl",
                IslandBiome.Crystal => "Item_MythrilOre",
                IslandBiome.Frost => "Item_StarBerry",
                _ => "Item_MutationFertilizer"
            };
            ItemData item = reg.FindItem(rewardId) ?? reg.FindItem("Item_MutationFertilizer");
            if (item != null)
            {
                hb.AddItem(item, 2);
                bonusItemName = $" + 2x {item.itemName}";
            }
        }

        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(SkillType.Foraging, 55f);

        AudioManager.Play(SoundId.MutationSparkle, 0.9f, 0.02f);
        string msg = $"Mở Rương Kho Báu Biển Sao: +{goldReward:N0} G{bonusItemName}!";
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }

    private void BuildVisual()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = new Material(s);
        Color wood = new Color(0.54f, 0.31f, 0.14f);
        if (woodMat.HasProperty("_BaseColor")) woodMat.SetColor("_BaseColor", wood);

        Material goldMat = new Material(s);
        Color gold = new Color(1f, 0.82f, 0.22f);
        if (goldMat.HasProperty("_BaseColor")) goldMat.SetColor("_BaseColor", gold);
        goldMat.EnableKeyword("_EMISSION");
        if (goldMat.HasProperty("_EmissionColor")) goldMat.SetColor("_EmissionColor", gold * 1.4f);

        GameObject baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseBox.name = "ChestBase";
        baseBox.transform.SetParent(transform, false);
        baseBox.transform.localPosition = new Vector3(0f, 0.32f, 0f);
        baseBox.transform.localScale = new Vector3(1.1f, 0.64f, 0.72f);
        baseBox.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject lidPivot = new GameObject("LidPivot");
        lidPivot.transform.SetParent(transform, false);
        lidPivot.transform.localPosition = new Vector3(0f, 0.64f, -0.34f);
        lidTransform = lidPivot.transform;

        GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "ChestLid";
        lid.transform.SetParent(lidPivot.transform, false);
        lid.transform.localPosition = new Vector3(0f, 0.12f, 0.34f);
        lid.transform.localScale = new Vector3(1.14f, 0.24f, 0.74f);
        lid.GetComponent<Renderer>().sharedMaterial = goldMat;
        Destroy(lid.GetComponent<Collider>());

        GameObject lightGo = new GameObject("TreasureGlow");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        Light pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = gold;
        pt.intensity = 2.2f;
        pt.range = 6f;

        promptGo = new GameObject("TreasurePrompt", typeof(Canvas));
        promptGo.transform.SetParent(transform, false);
        promptGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        promptGo.transform.localScale = Vector3.one * 0.01f;
        promptGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(promptGo.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "★ Nhấn [F] Mở Kho Báu";
        tmp.fontSize = 36f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.90f, 0.35f);
        tmp.rectTransform.sizeDelta = new Vector2(460f, 65f);
        promptGo.SetActive(false);
    }

    private void FindPlayer()
    {
        ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
        if (mv != null) player = mv.transform;
    }
}
