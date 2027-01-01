using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum FarmSlimeRole
{
    Waterer,    // Slime Nước: tự tưới ô đất khô
    Fertilizer, // Slime Tinh Thể: tự truyền năng lượng tăng đột biến & EXP
    Harvester   // Slime Mật Ong: tự thu hoạch cây chín cất vào Rương / Balo
}

[Serializable]
public class SavedFarmSlime
{
    public string slimeName;
    public FarmSlimeRole role;
    public Vector3 position;
    public int friendship;
    public float energy = 100f;
}

/// <summary>
/// Slime thuần hóa làm trợ thủ tự động hóa nông trại:
/// - Waterer (Xanh biển): tự nhảy đến các ô đất khô đang trồng cây để tưới nước.
/// - Fertilizer (Tím ngọc): tự truyền năng lượng đột biến cho cây đang lớn.
/// - Harvester (Vàng mật): tự thu hoạch cây chín và cất vào Rương Chứa Đồ gần nhất (hoặc túi đồ).
/// Người chơi có thể nhấn F gần Slime để vuốt ve/cho ăn hồi năng lượng & tăng độ thân thiết.
/// </summary>
public class FarmSlimeCompanion : MonoBehaviour
{
    public static readonly List<FarmSlimeCompanion> ActiveCompanions = new List<FarmSlimeCompanion>();

    [Header("Thông tin Slime Nuôi")]
    public string slimeName = "Slime Nước";
    public FarmSlimeRole role = FarmSlimeRole.Waterer;
    [Range(0, 100)] public int friendship = 10;
    [Range(0f, 100f)] public float energy = 100f;

    [Header("Thông số Di chuyển & Làm việc")]
    public Vector3 homePosition;
    [Min(3f)] public float workRadius = 26f;
    [Min(1f)] public float moveSpeed = 3.4f;
    [Min(1f)] public float workCooldown = 5.5f;
    [Min(1f)] public float interactRadius = 2.4f;

    private SoilPlot currentTargetPlot;
    private Vector3 wanderPoint;
    private float nextActionTimer = 1.5f;
    private float wanderTimer = 2f;
    private float hopPhase = 0f;
    private float baseY = 0f;
    private float lastPetTime = -60f;
    private Transform player;
    private TMP_Text floatingLabel;
    private GameObject labelRoot;

    void OnEnable()
    {
        if (!ActiveCompanions.Contains(this))
            ActiveCompanions.Add(this);
    }

    void OnDisable()
    {
        ActiveCompanions.Remove(this);
    }

    void Start()
    {
        if (homePosition == Vector3.zero)
            homePosition = transform.position;
        baseY = SampleGroundY(transform.position);
        wanderPoint = homePosition;
        FindPlayer();
        EnsureFloatingLabel();
        UpdateLabelText();
    }

    void Update()
    {
        if (GameStateManager.Instance != null && GameStateManager.Instance.IsPaused) return;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return;

        // Năng lượng tự hồi nhẹ theo thời gian
        if (energy < 100f)
            energy = Mathf.Min(100f, energy + Time.deltaTime * 1.2f);

        HandlePlayerInteraction();

        if (nextActionTimer > 0f)
            nextActionTimer -= Time.deltaTime;

        // 1. Nếu chưa có mục tiêu việc và đủ năng lượng -> tìm ô đất cần hỗ trợ
        if (currentTargetPlot == null && nextActionTimer <= 0f && energy >= 10f)
        {
            currentTargetPlot = FindBestTargetPlot();
            if (currentTargetPlot == null)
                nextActionTimer = 2.2f;
        }

        // 2. Di chuyển tới mục tiêu hoặc nhảy chơi quanh trạm
        Vector3 moveTarget = currentTargetPlot != null ? currentTargetPlot.transform.position : wanderPoint;
        Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatTarget = new Vector3(moveTarget.x, 0f, moveTarget.z);
        float dist = Vector3.Distance(flatPos, flatTarget);

        if (dist > 0.75f)
        {
            Vector3 dir = (flatTarget - flatPos).normalized;
            float speedBoost = 1f + (friendship / 100f) * 0.35f;
            Vector3 nextFlat = flatPos + dir * (moveSpeed * speedBoost * Time.deltaTime);

            baseY = SampleGroundY(new Vector3(nextFlat.x, transform.position.y, nextFlat.z));
            hopPhase += Time.deltaTime * 8.5f;
            float hopOffset = Mathf.Abs(Mathf.Sin(hopPhase)) * 0.32f;

            transform.position = new Vector3(nextFlat.x, baseY + 0.35f + hopOffset, nextFlat.z);
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 8f);
            }
        }
        else if (currentTargetPlot != null)
        {
            PerformRoleWork(currentTargetPlot);
            currentTargetPlot = null;
            float cooldownFactor = Mathf.Lerp(1f, 0.55f, friendship / 100f);
            nextActionTimer = Mathf.Max(1.8f, workCooldown * cooldownFactor);
            PickNewWanderPoint();
        }
        else
        {
            // Nhảy nhún nhẹ tại chỗ khi rảnh
            hopPhase += Time.deltaTime * 3.2f;
            float idleBob = Mathf.Abs(Mathf.Sin(hopPhase)) * 0.08f;
            transform.position = new Vector3(transform.position.x, baseY + 0.35f + idleBob, transform.position.z);

            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                PickNewWanderPoint();
                wanderTimer = UnityEngine.Random.Range(3.5f, 7.0f);
            }
        }

        if (labelRoot != null && Camera.main != null)
            labelRoot.transform.forward = Camera.main.transform.forward;
    }

    public void FeedAndPet(int bonusFriendship = 8)
    {
        energy = 100f;
        friendship = Mathf.Clamp(friendship + bonusFriendship, 0, 100);
        UpdateLabelText();
        SlimeJellyAnimator jelly = GetComponentInChildren<SlimeJellyAnimator>();
        if (jelly != null) jelly.TriggerImpact(0.9f);
        AudioManager.Play(SoundId.HarvestPop, 0.7f, 0.08f);
    }

    public void RecallToHome(Vector3 newHome)
    {
        homePosition = newHome;
        currentTargetPlot = null;
        Vector2 r = UnityEngine.Random.insideUnitCircle * 2.4f;
        Vector3 pos = homePosition + new Vector3(r.x, 0f, r.y);
        pos.y = SampleGroundY(pos) + 0.4f;
        transform.position = pos;
        PickNewWanderPoint();
    }

    private void HandlePlayerInteraction()
    {
        if (player == null) FindPlayer();
        if (player == null || GameStateManager.GameplayBlocked) return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= interactRadius && Input.GetKeyDown(KeyCode.F))
        {
            // Chỉ nhận phím F nếu không đứng sát trạm tương tác chính
            if (SlimeSanctuaryStation.ActiveStation != null && SlimeSanctuaryStation.ActiveStation.IsOpen)
                return;

            if (Time.time - lastPetTime >= 5f)
            {
                lastPetTime = Time.time;
                FeedAndPet(6);
                ShowToast($"{slimeName} vui vẻ nhảy cẫng! (Thân thiết: {friendship}/100 | Năng lượng: 100%)");
            }
        }
    }

    private SoilPlot FindBestTargetPlot()
    {
        SoilPlot best = null;
        float bestDistSq = workRadius * workRadius;

        for (int i = 0; i < SoilPlot.ActivePlots.Count; i++)
        {
            SoilPlot plot = SoilPlot.ActivePlots[i];
            if (plot == null || !plot.isPlanted || plot.currentCropData == null) continue;

            float dSq = (plot.transform.position - homePosition).sqrMagnitude;
            if (dSq > bestDistSq) continue;

            bool needsWork = role switch
            {
                FarmSlimeRole.Waterer => !plot.isWatered && !plot.isFlooded,
                FarmSlimeRole.Fertilizer => !plot.CanHarvest() && !PlotHasSlimeMutationBuff(plot),
                FarmSlimeRole.Harvester => plot.CanHarvest(),
                _ => false
            };

            if (needsWork)
            {
                best = plot;
                bestDistSq = dSq;
            }
        }

        return best;
    }

    private void PerformRoleWork(SoilPlot plot)
    {
        if (plot == null) return;

        SlimeJellyAnimator jelly = GetComponentInChildren<SlimeJellyAnimator>();
        if (jelly != null) jelly.TriggerImpact(0.75f);

        switch (role)
        {
            case FarmSlimeRole.Waterer:
                if (!plot.isWatered)
                {
                    plot.Water();
                    energy = Mathf.Max(0f, energy - 6f);
                    SpawnWorkBurst(plot.transform.position + Vector3.up * 0.35f, new Color(0.28f, 0.72f, 1f));
                    AudioManager.Play(SoundId.WaterSplash, 0.45f, 0.08f);
                }
                break;

            case FarmSlimeRole.Fertilizer:
                if (!PlotHasSlimeMutationBuff(plot))
                {
                    plot.activeFertilizers.Add(new ActiveFertilizer
                    {
                        type = FertilizerType.Mutation,
                        expMultiplier = 1.25f,
                        mutationChanceBonus = 0.14f + (friendship / 100f) * 0.10f,
                        hasDuration = true,
                        remainingHours = 24f
                    });
                    plot.AddGrowthTime(1.5f);
                    energy = Mathf.Max(0f, energy - 10f);
                    SpawnWorkBurst(plot.transform.position + Vector3.up * 0.35f, new Color(0.76f, 0.38f, 1f));
                    AudioManager.Play(SoundId.MutationSparkle, 0.40f, 0.08f);
                }
                break;

            case FarmSlimeRole.Harvester:
                if (plot.CanHarvest())
                {
                    bool harvested = HarvestIntoChestOrHotbar(plot);
                    if (harvested)
                    {
                        energy = Mathf.Max(0f, energy - 8f);
                        SpawnWorkBurst(plot.transform.position + Vector3.up * 0.35f, new Color(1f, 0.85f, 0.25f));
                        AudioManager.Play(SoundId.HarvestPop, 0.50f, 0.08f);
                    }
                }
                break;
        }
    }

    private bool HarvestIntoChestOrHotbar(SoilPlot plot)
    {
        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar == null) return false;

        // Thu hoạch qua API chuẩn của SoilPlot trực tiếp vào túi đồ người chơi
        return plot.Harvest(hotbar);
    }

    private static bool PlotHasSlimeMutationBuff(SoilPlot plot)
    {
        if (plot.activeFertilizers == null) return false;
        for (int i = 0; i < plot.activeFertilizers.Count; i++)
        {
            if (plot.activeFertilizers[i] != null && plot.activeFertilizers[i].type == FertilizerType.Mutation)
                return true;
        }
        return false;
    }

    private void PickNewWanderPoint()
    {
        Vector2 rnd = UnityEngine.Random.insideUnitCircle * 5.5f;
        wanderPoint = homePosition + new Vector3(rnd.x, 0f, rnd.y);
    }

    private static float SampleGroundY(Vector3 pos)
    {
        if (Terrain.activeTerrain != null)
            return Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
        if (Physics.Raycast(pos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 30f, ~LayerMask.GetMask("Ignore Raycast")))
            return hit.point.y;
        return pos.y;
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

    private void EnsureFloatingLabel()
    {
        if (labelRoot != null) return;
        labelRoot = new GameObject("SlimeNameCanvas", typeof(Canvas));
        labelRoot.transform.SetParent(transform, false);
        labelRoot.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        labelRoot.transform.localScale = Vector3.one * 0.008f;
        labelRoot.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(labelRoot.transform, false);
        floatingLabel = txtGo.GetComponent<TextMeshProUGUI>();
        floatingLabel.fontSize = 30f;
        floatingLabel.fontStyle = FontStyles.Bold;
        floatingLabel.alignment = TextAlignmentOptions.Center;
        floatingLabel.rectTransform.sizeDelta = new Vector2(360f, 55f);
    }

    private void UpdateLabelText()
    {
        if (floatingLabel == null) return;
        Color c = GetRoleColor(role);
        floatingLabel.color = c;
        floatingLabel.text = $"{slimeName} ♥{friendship}";
    }

    public static Color GetRoleColor(FarmSlimeRole role)
    {
        return role switch
        {
            FarmSlimeRole.Waterer => new Color(0.28f, 0.78f, 1.00f, 1f),
            FarmSlimeRole.Fertilizer => new Color(0.76f, 0.44f, 1.00f, 1f),
            FarmSlimeRole.Harvester => new Color(1.00f, 0.84f, 0.25f, 1f),
            _ => Color.white
        };
    }

    public static string GetRoleDisplayName(FarmSlimeRole role)
    {
        return role switch
        {
            FarmSlimeRole.Waterer => "Slime Nước (Tự tưới cây)",
            FarmSlimeRole.Fertilizer => "Slime Tinh Thể (Tăng đột biến)",
            FarmSlimeRole.Harvester => "Slime Mật Ong (Tự thu hoạch)",
            _ => role.ToString()
        };
    }

    private static void SpawnWorkBurst(Vector3 pos, Color color)
    {
        GameObject fx = new GameObject("SlimeWorkBurst");
        fx.transform.position = pos;
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = 0.45f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
        main.startColor = color;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;

        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (r != null && s != null)
        {
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            r.sharedMaterial = m;
            Destroy(m, 1.2f);
        }

        ps.Play();
        Destroy(fx, 1.5f);
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(msg);
    }
}
