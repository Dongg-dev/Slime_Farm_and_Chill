using UnityEngine;

public class HeldEquipmentVisual : MonoBehaviour
{
    [Header("Tham chiếu")]
    public HotbarManager hotbar;
    public Transform handAnchor;

    [Header("Vị trí cầm trên tay")]
    public Vector3 anchorLocalPosition = new Vector3(0.55f, 0.12f, 0.52f);
    public Vector3 anchorLocalEuler = new Vector3(12f, -15f, -18f);

    private GameObject currentModelRoot;
    private ParticleSystem auraParticles;
    private Light auraLight;
    private ItemData lastItem;
    private ForgedEquipmentInstance lastForged;
    private int lastSelectedIndex = -999;
    private Material runtimeHandleMat;
    private Material runtimeHeadMat;
    private Material runtimeStringMat;
    private float swingTimer = 0f;
    private Transform rodBendSegment;
    private Vector3 rodBendBaseEuler;
    private Quaternion rodBaseLocalRot;
    private float rodShakeClock = 0f;

    // Bow pose, dynamic string & nocked arrow references
    private LineRenderer bowStringLine;
    private Transform bowTopTip;
    private Transform bowBottomTip;
    private Transform bowUpperLimb;
    private Transform bowLowerLimb;
    private Transform bowNockedArrow;

    public Transform RodTipTransform { get; private set; }
    public Transform BowArrowSpawnPoint { get; private set; }

    void Awake()
    {
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
        rodBaseLocalRot = Quaternion.Euler(anchorLocalEuler);
        EnsureHandAnchor();
    }

    void OnEnable()
    {
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar != null)
            hotbar.OnInventoryChanged += RefreshHeldVisual;
        RefreshHeldVisual();
    }

    void OnDisable()
    {
        if (hotbar != null)
            hotbar.OnInventoryChanged -= RefreshHeldVisual;
    }

    void OnDestroy()
    {
        CleanupRuntimeMaterials();
    }

    void Update()
    {
        if (hotbar != null && (hotbar.selectedIndex != lastSelectedIndex || hotbar.CurrentItem != lastItem || hotbar.CurrentForgedData != lastForged))
            RefreshHeldVisual();

        if (handAnchor != null)
        {
            if (lastItem != null && lastItem.IsFishingRod)
            {
                UpdateFishingRodPoseAndBend();
            }
            else if (lastItem != null && lastItem.IsBow)
            {
                UpdateBowPoseAndString();
            }
            else
            {
                handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, anchorLocalPosition, Time.deltaTime * 14f);
                if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked && currentModelRoot != null && currentModelRoot.activeSelf && !BlacksmithAnvil.AnyMinigameActive)
                    swingTimer = 0.24f;

                if (swingTimer > 0f)
                {
                    swingTimer -= Time.deltaTime;
                    float t = Mathf.Clamp01(swingTimer / 0.24f);
                    float angle = Mathf.Sin(t * Mathf.PI) * 58f;
                    handAnchor.localEulerAngles = anchorLocalEuler + new Vector3(angle, 0f, -angle * 0.35f);
                }
                else
                {
                    handAnchor.localEulerAngles = anchorLocalEuler;
                }
            }
        }
    }

    private void UpdateFishingRodPoseAndBend()
    {
        float dt = Time.deltaTime;
        Vector3 targetAnchorEuler = anchorLocalEuler;
        float tipFlexPitch = 0f;
        float nibbleDipX = 0f;
        float shakeAmpDeg = 0f;
        float shakeFreq = 26f;

        PlayerFishing pf = PlayerFishing.Instance;
        if (pf != null && pf.CurrentState != FishingState.Idle)
        {
            switch (pf.CurrentState)
            {
                case FishingState.ChargingCast:
                    float ch = Mathf.Clamp01(pf.CastPowerNormalized);
                    targetAnchorEuler += new Vector3(-35f * ch, 0f, 0f);
                    tipFlexPitch = -6f * ch;
                    break;

                case FishingState.WaitingForBite:
                    float nibbleAge = Time.time - pf.LastNibbleTime;
                    if (nibbleAge >= 0f && nibbleAge < 0.12f)
                    {
                        float env = Mathf.Sin((nibbleAge / 0.12f) * Mathf.PI);
                        nibbleDipX = 9.5f * env;
                        shakeAmpDeg = 1.6f * env;
                        shakeFreq = 26f;
                    }
                    targetAnchorEuler += new Vector3(15f, 0f, 0f);
                    tipFlexPitch = nibbleDipX * 0.8f;
                    break;

                case FishingState.BiteWindow:
                    targetAnchorEuler += new Vector3(15f, 0f, 0f);
                    nibbleDipX = 16f;
                    shakeAmpDeg = 3.8f;
                    shakeFreq = 34f;
                    tipFlexPitch = 15f;
                    break;

                case FishingState.FightingFish:
                    float tNorm = Mathf.Clamp01(pf.LineTension);

                    // Gục đầu theo lineTension (tối đa 25°) & nghiêng trái/phải tối đa ±25° theo A/D
                    float tensionPitch = Mathf.Clamp(tNorm * 25f, 0f, 25f);
                    float pullYaw = Mathf.Clamp(pf.SteerInput * 14f, -25f, 25f);
                    float pullRoll = Mathf.Clamp(-pf.SteerInput * 25f, -25f, 25f);
                    targetAnchorEuler += new Vector3(tensionPitch, pullYaw, pullRoll);

                    // Lớp rung tần số cao 22–35Hz theo lineTension (0.8° -> 4.5°), gấp đôi khi Thrashing hoặc đang kéo/giằng dây
                    shakeFreq = Mathf.Lerp(22f, 35f, tNorm);
                    shakeAmpDeg = Mathf.Lerp(0.8f, 4.5f, tNorm);
                    if (pf.IsFishThrashing || pf.IsReeling || pf.IsPullingSide)
                        shakeAmpDeg *= 2f;

                    tipFlexPitch = Mathf.Clamp(tensionPitch, 0f, 25f);
                    break;
            }
        }

        rodBaseLocalRot = Quaternion.Slerp(rodBaseLocalRot, Quaternion.Euler(targetAnchorEuler), dt * 12f);

        float shakeX = 0f;
        float shakeZ = 0f;
        if (shakeAmpDeg > 0.001f || Mathf.Abs(nibbleDipX) > 0.001f)
        {
            rodShakeClock += dt * shakeFreq;
            shakeX = nibbleDipX + (Mathf.PerlinNoise(rodShakeClock, 11.3f) - 0.5f) * 2f * shakeAmpDeg;
            shakeZ = (Mathf.PerlinNoise(71.9f, rodShakeClock) - 0.5f) * 2f * shakeAmpDeg;
        }

        Quaternion rodShakeOffset = Quaternion.Euler(shakeX, 0f, shakeZ);
        handAnchor.localRotation = rodBaseLocalRot * rodShakeOffset;

        if (rodBendSegment != null)
        {
            float tipTotalPitch = tipFlexPitch + shakeX * 0.55f;
            Vector3 desired = rodBendBaseEuler + new Vector3(tipTotalPitch, 0f, shakeZ * 0.35f);
            rodBendSegment.localRotation = Quaternion.Slerp(rodBendSegment.localRotation, Quaternion.Euler(desired), dt * 18f);
        }
    }

    public void RefreshHeldVisual()
    {
        EnsureHandAnchor();
        if (hotbar == null) return;

        lastSelectedIndex = hotbar.selectedIndex;
        InventorySlot slot = hotbar.CurrentSlot;
        ItemData item = slot != null ? slot.item : null;
        ForgedEquipmentInstance forged = slot != null && slot.HasForgedData ? slot.forgedData : null;

        lastItem = item;
        lastForged = forged;

        ClearCurrentModel();

        if (item == null || !ShouldShowModelForTool(item.toolType))
            return;

        currentModelRoot = BuildProceduralToolModel(item, forged);
        currentModelRoot.transform.SetParent(handAnchor, false);
        currentModelRoot.transform.localPosition = Vector3.zero;
        currentModelRoot.transform.localRotation = Quaternion.identity;

        // Hiệu ứng phát sáng nhẹ (Emission + Particle) nếu trang bị đạt phẩm chất Epic hoặc Legendary
        if (forged != null && forged.IsValid && (forged.rarity == MutationRarity.Epic || forged.rarity == MutationRarity.Legendary))
            AttachRarityGlow(currentModelRoot, forged.rarity);
    }

    private void UpdateBowPoseAndString()
    {
        float dt = Time.deltaTime;
        PlayerBowCombat bow = PlayerBowCombat.Instance;
        bool aiming = bow != null && bow.IsAiming;
        bool drawing = bow != null && bow.IsDrawing;
        float charge = bow != null ? bow.DrawCharge : 0f;
        float recoil = bow != null ? bow.RecoilKick : 0f;
        float sinceShot = bow != null ? (Time.time - bow.LastShotTime) : 10f;
        float lastCharge = bow != null ? bow.LastShotCharge : 0f;

        // Subtle muscular hand-strain tremble past 75% draw
        float strain = drawing ? Mathf.Clamp01((charge - 0.72f) / 0.28f) : 0f;
        Vector3 strainJitter = strain > 0.001f
            ? new Vector3(
                (Mathf.PerlinNoise(Time.time * 24f, 1.3f) - 0.5f) * 0.022f * strain,
                (Mathf.PerlinNoise(4.9f, Time.time * 24f) - 0.5f) * 0.022f * strain,
                0f)
            : Vector3.zero;

        // Raise bow smoothly forward & slightly outward beside right shoulder so curved bow & pulling string are clearly visible!
        Vector3 desiredPos = aiming
            ? new Vector3(0.66f, 0.40f, 0.66f - charge * 0.11f - recoil * 0.14f) + strainJitter
            : anchorLocalPosition;
        handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, desiredPos, dt * 13f);

        float aimPitch = 0f;
        if (aiming && Camera.main != null)
        {
            float rawPitch = Camera.main.transform.eulerAngles.x;
            if (rawPitch > 180f) rawPitch -= 360f;
            aimPitch = Mathf.Clamp(rawPitch, -40f, 50f);
        }

        // Slight inward cant & heavy upward recoil kick on shot release
        Quaternion targetRot = aiming
            ? Quaternion.Euler(aimPitch - recoil * 19f, 0f, -11f - charge * 5f)
            : Quaternion.Euler(anchorLocalEuler.x, anchorLocalEuler.y, -22f);
        handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, targetRot, dt * 16f);

        // Deep flexing upper & lower limbs as draw weight builds + forward snap-back twang on release!
        float limbTwang = (sinceShot >= 0f && sinceShot < 0.35f)
            ? Mathf.Sin(sinceShot * 46f) * Mathf.Exp(-sinceShot * 11f) * 14f * Mathf.Lerp(0.4f, 1f, lastCharge)
            : 0f;
        if (bowUpperLimb != null)
            bowUpperLimb.localRotation = Quaternion.Euler(-22f - charge * 26f + limbTwang, 0f, 0f);
        if (bowLowerLimb != null)
            bowLowerLimb.localRotation = Quaternion.Euler(22f + charge * 26f - limbTwang, 0f, 0f);

        // Pull bowstring & nocked arrow deeply back along -Z + visible string twang oscillation right after release!
        float stringTwang = (sinceShot >= 0f && sinceShot < 0.40f)
            ? Mathf.Sin(sinceShot * 58f) * Mathf.Exp(-sinceShot * 10f) * 0.18f * Mathf.Lerp(0.4f, 1f, lastCharge)
            : 0f;
        float pullBackZ = -0.14f - charge * 0.54f + stringTwang;
        if (bowStringLine != null && bowTopTip != null && bowBottomTip != null)
        {
            Vector3 topLocal = currentModelRoot.transform.InverseTransformPoint(bowTopTip.position);
            Vector3 botLocal = currentModelRoot.transform.InverseTransformPoint(bowBottomTip.position);
            Vector3 nockLocal = new Vector3(0f, 0f, pullBackZ);
            bowStringLine.SetPosition(0, topLocal);
            bowStringLine.SetPosition(1, nockLocal);
            bowStringLine.SetPosition(2, botLocal);
        }

        if (bowNockedArrow != null)
        {
            bool showArrow = drawing || (aiming && sinceShot > 0.22f);
            if (bowNockedArrow.gameObject.activeSelf != showArrow)
                bowNockedArrow.gameObject.SetActive(showArrow);
            if (showArrow)
                bowNockedArrow.localPosition = new Vector3(0f, 0f, pullBackZ + 0.36f);
        }
    }

    private static bool ShouldShowModelForTool(ToolType toolType)
    {
        return toolType == ToolType.Weapon
            || toolType == ToolType.Bow
            || toolType == ToolType.Axe
            || toolType == ToolType.Pickaxe
            || toolType == ToolType.Hoe
            || toolType == ToolType.Scythe
            || toolType == ToolType.Shovel
            || toolType == ToolType.WateringCan
            || toolType == ToolType.BlacksmithHammer
            || toolType == ToolType.FishingRod;
    }

    private GameObject BuildProceduralToolModel(ItemData item, ForgedEquipmentInstance forged)
    {
        GameObject root = new GameObject($"Held_{item.toolType}");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        CleanupRuntimeMaterials();
        runtimeHandleMat = new Material(shader);
        runtimeHeadMat = new Material(shader);

        Color woodCol = new Color(0.45f, 0.27f, 0.13f, 1f);
        Color headCol = ResolveHeadColor(item, forged);

        SetMatColor(runtimeHandleMat, woodCol, 0.05f, 0.2f);
        SetMatColor(runtimeHeadMat, headCol, 0.72f, 0.7f);

        switch (item.toolType)
        {
            case ToolType.Weapon:
                CreatePart(PrimitiveType.Cylinder, "Grip", root.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0.055f, 0.14f, 0.055f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "Crossguard", root.transform, new Vector3(0f, 0.10f, 0f), new Vector3(0.24f, 0.05f, 0.08f), Vector3.zero, runtimeHeadMat);
                CreatePart(PrimitiveType.Cube, "Blade", root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.08f, 0.80f, 0.025f), Vector3.zero, runtimeHeadMat);
                break;

            case ToolType.Bow:
                BuildBowVisual(root.transform, shader);
                break;

            case ToolType.Axe:
                CreatePart(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.05f, 0.38f, 0.05f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "AxeHead", root.transform, new Vector3(0f, 0.54f, 0.12f), new Vector3(0.05f, 0.26f, 0.26f), Vector3.zero, runtimeHeadMat);
                break;

            case ToolType.Pickaxe:
                CreatePart(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.05f, 0.38f, 0.05f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "PickHead", root.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.07f, 0.08f, 0.52f), new Vector3(8f, 0f, 0f), runtimeHeadMat);
                break;

            case ToolType.Hoe:
                CreatePart(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.045f, 0.38f, 0.045f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "HoeBlade", root.transform, new Vector3(0f, 0.56f, 0.13f), new Vector3(0.10f, 0.05f, 0.28f), new Vector3(-20f, 0f, 0f), runtimeHeadMat);
                break;

            case ToolType.BlacksmithHammer:
                CreatePart(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.06f, 0.30f, 0.06f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "HammerHead", root.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.18f, 0.16f, 0.32f), Vector3.zero, runtimeHeadMat);
                break;

            case ToolType.FishingRod:
                SetMatColor(runtimeHandleMat, new Color(0.58f, 0.50f, 0.20f, 1f), 0.08f, 0.28f);
                CreatePart(PrimitiveType.Cylinder, "RodGrip", root.transform, new Vector3(0f, 0.06f, 0.08f), new Vector3(0.055f, 0.20f, 0.055f), new Vector3(62f, 0f, 0f), runtimeHandleMat);
                CreatePart(PrimitiveType.Cylinder, "RodShaftMid", root.transform, new Vector3(0f, 0.36f, 0.62f), new Vector3(0.036f, 0.44f, 0.036f), new Vector3(60f, 0f, 0f), runtimeHandleMat);
                CreatePart(PrimitiveType.Cylinder, "ReelBody", root.transform, new Vector3(0.045f, 0.16f, 0.22f), new Vector3(0.06f, 0.04f, 0.06f), new Vector3(0f, 0f, 90f), runtimeHeadMat);

                GameObject tipPivot = new GameObject("RodTipBendPivot");
                tipPivot.transform.SetParent(root.transform, false);
                tipPivot.transform.localPosition = new Vector3(0f, 0.54f, 0.96f);
                tipPivot.transform.localEulerAngles = Vector3.zero;
                rodBendSegment = tipPivot.transform;
                rodBendBaseEuler = Vector3.zero;

                CreatePart(PrimitiveType.Cylinder, "RodShaftTip", tipPivot.transform, new Vector3(0f, 0.18f, 0.36f), new Vector3(0.020f, 0.42f, 0.020f), new Vector3(68f, 0f, 0f), runtimeHandleMat);
                GameObject tipObj = new GameObject("RodTip");
                tipObj.transform.SetParent(tipPivot.transform, false);
                tipObj.transform.localPosition = new Vector3(0f, 0.34f, 0.74f);
                RodTipTransform = tipObj.transform;
                break;

            default:
                CreatePart(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.05f, 0.34f, 0.05f), Vector3.zero, runtimeHandleMat);
                CreatePart(PrimitiveType.Cube, "ToolTip", root.transform, new Vector3(0f, 0.50f, 0.08f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero, runtimeHeadMat);
                break;
        }

        return root;
    }

    private void AttachRarityGlow(GameObject root, MutationRarity rarity)
    {
        Color glowColor = MutationRarityUtility.GetColor(rarity);
        float intensity = rarity == MutationRarity.Legendary ? 2.1f : 1.25f;

        if (runtimeHeadMat != null && runtimeHeadMat.HasProperty("_EmissionColor"))
        {
            runtimeHeadMat.EnableKeyword("_EMISSION");
            runtimeHeadMat.SetColor("_EmissionColor", glowColor * intensity);
        }

        GameObject auraObj = new GameObject("RarityAuraFX");
        auraObj.transform.SetParent(root.transform, false);
        auraObj.transform.localPosition = new Vector3(0f, 0.48f, 0f);

        auraParticles = auraObj.AddComponent<ParticleSystem>();
        var main = auraParticles.main;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = 0.75f;
        main.startSpeed = 0.25f;
        main.startSize = rarity == MutationRarity.Legendary ? 0.09f : 0.065f;
        main.startColor = glowColor;
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = auraParticles.emission;
        emission.rateOverTime = rarity == MutationRarity.Legendary ? 18f : 10f;

        var shape = auraParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.18f, 0.55f, 0.18f);

        ParticleSystemRenderer psr = auraParticles.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (psShader != null)
            {
                Material pMat = new Material(psShader);
                if (pMat.HasProperty("_BaseColor")) pMat.SetColor("_BaseColor", glowColor);
                if (pMat.HasProperty("_Color")) pMat.SetColor("_Color", glowColor);
                psr.sharedMaterial = pMat;
            }
        }

        auraLight = auraObj.AddComponent<Light>();
        auraLight.type = LightType.Point;
        auraLight.color = glowColor;
        auraLight.range = 2.6f;
        auraLight.intensity = rarity == MutationRarity.Legendary ? 1.8f : 1.1f;
    }

    private static Color ResolveHeadColor(ItemData item, ForgedEquipmentInstance forged)
    {
        if (forged != null && forged.IsValid && forged.alloyColor.a > 0.1f)
            return forged.alloyColor;

        string id = $"{item.name} {item.itemName}".ToLowerInvariant();
        if (id.Contains("slime")) return new Color(0.28f, 0.88f, 0.65f, 1f);
        if (id.Contains("iron") || id.Contains("sắt")) return new Color(0.68f, 0.74f, 0.82f, 1f);
        if (id.Contains("wood") || id.Contains("gỗ")) return new Color(0.56f, 0.36f, 0.18f, 1f);
        return new Color(0.58f, 0.62f, 0.68f, 1f);
    }

    private static void CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEuler;
        if (mat != null)
            part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void SetMatColor(Material mat, Color color, float metallic, float smoothness)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
    }

    private void EnsureHandAnchor()
    {
        if (handAnchor != null) return;
        Transform existing = transform.Find("HeldItemAnchor");
        if (existing != null)
        {
            handAnchor = existing;
            return;
        }
        GameObject anchorObj = new GameObject("HeldItemAnchor");
        anchorObj.transform.SetParent(transform, false);
        anchorObj.transform.localPosition = anchorLocalPosition;
        anchorObj.transform.localEulerAngles = anchorLocalEuler;
        handAnchor = anchorObj.transform;
    }

    private void BuildBowVisual(Transform root, Shader shader)
    {
        // Wooden grip center
        CreatePart(PrimitiveType.Cylinder, "BowGrip", root, new Vector3(0f, 0f, 0.08f), new Vector3(0.055f, 0.14f, 0.055f), Vector3.zero, runtimeHeadMat);

        // Upper flexing limb
        GameObject upPivot = new GameObject("BowUpperLimb");
        upPivot.transform.SetParent(root, false);
        upPivot.transform.localPosition = new Vector3(0f, 0.12f, 0.08f);
        upPivot.transform.localEulerAngles = new Vector3(-22f, 0f, 0f);
        bowUpperLimb = upPivot.transform;
        CreatePart(PrimitiveType.Cube, "UpperArmA", upPivot.transform, new Vector3(0f, 0.19f, 0f), new Vector3(0.042f, 0.38f, 0.052f), Vector3.zero, runtimeHandleMat);
        CreatePart(PrimitiveType.Cube, "UpperArmB", upPivot.transform, new Vector3(0f, 0.44f, -0.07f), new Vector3(0.032f, 0.26f, 0.040f), new Vector3(-26f, 0f, 0f), runtimeHandleMat);
        GameObject topTip = new GameObject("BowTopTip");
        topTip.transform.SetParent(upPivot.transform, false);
        topTip.transform.localPosition = new Vector3(0f, 0.54f, -0.14f);
        bowTopTip = topTip.transform;

        // Lower flexing limb
        GameObject lowPivot = new GameObject("BowLowerLimb");
        lowPivot.transform.SetParent(root, false);
        lowPivot.transform.localPosition = new Vector3(0f, -0.12f, 0.08f);
        lowPivot.transform.localEulerAngles = new Vector3(22f, 0f, 0f);
        bowLowerLimb = lowPivot.transform;
        CreatePart(PrimitiveType.Cube, "LowerArmA", lowPivot.transform, new Vector3(0f, -0.19f, 0f), new Vector3(0.042f, 0.38f, 0.052f), Vector3.zero, runtimeHandleMat);
        CreatePart(PrimitiveType.Cube, "LowerArmB", lowPivot.transform, new Vector3(0f, -0.44f, -0.07f), new Vector3(0.032f, 0.26f, 0.040f), new Vector3(26f, 0f, 0f), runtimeHandleMat);
        GameObject botTip = new GameObject("BowBottomTip");
        botTip.transform.SetParent(lowPivot.transform, false);
        botTip.transform.localPosition = new Vector3(0f, -0.54f, -0.14f);
        bowBottomTip = botTip.transform;

        // Arrow spawn point at front of bow
        GameObject spawnPt = new GameObject("BowArrowSpawn");
        spawnPt.transform.SetParent(root, false);
        spawnPt.transform.localPosition = new Vector3(0f, 0f, 0.42f);
        BowArrowSpawnPoint = spawnPt.transform;

        // Dynamic 3-vertex Bowstring LineRenderer
        GameObject strObj = new GameObject("BowString");
        strObj.transform.SetParent(root, false);
        bowStringLine = strObj.AddComponent<LineRenderer>();
        bowStringLine.useWorldSpace = false;
        bowStringLine.positionCount = 3;
        bowStringLine.startWidth = 0.015f;
        bowStringLine.endWidth = 0.015f;
        bowStringLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        runtimeStringMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? shader);
        SetMatColor(runtimeStringMat, new Color(0.95f, 0.94f, 0.88f, 1f), 0f, 0.2f);
        bowStringLine.sharedMaterial = runtimeStringMat;

        // Nocked arrow visual (pulls back with string while drawing!)
        GameObject nockArrow = new GameObject("NockedArrow");
        nockArrow.transform.SetParent(root, false);
        nockArrow.transform.localPosition = new Vector3(0f, 0f, 0.22f);
        CreatePart(PrimitiveType.Cylinder, "NockShaft", nockArrow.transform, Vector3.zero, new Vector3(0.026f, 0.36f, 0.026f), new Vector3(90f, 0f, 0f), runtimeHandleMat);
        CreatePart(PrimitiveType.Cube, "NockTip", nockArrow.transform, new Vector3(0f, 0f, 0.36f), new Vector3(0.065f, 0.03f, 0.14f), new Vector3(0f, 0f, 45f), runtimeHeadMat);
        nockArrow.SetActive(false);
        bowNockedArrow = nockArrow.transform;
    }

    private void ClearCurrentModel()
    {
        if (currentModelRoot != null)
        {
            Destroy(currentModelRoot);
            currentModelRoot = null;
        }
        auraParticles = null;
        auraLight = null;
        RodTipTransform = null;
        BowArrowSpawnPoint = null;
        rodBendSegment = null;
        bowStringLine = null;
        bowTopTip = null;
        bowBottomTip = null;
        bowUpperLimb = null;
        bowLowerLimb = null;
        bowNockedArrow = null;
    }

    private void CleanupRuntimeMaterials()
    {
        if (runtimeHandleMat != null) Destroy(runtimeHandleMat);
        if (runtimeHeadMat != null) Destroy(runtimeHeadMat);
        if (runtimeStringMat != null) Destroy(runtimeStringMat);
        runtimeHandleMat = null;
        runtimeHeadMat = null;
        runtimeStringMat = null;
    }
}
