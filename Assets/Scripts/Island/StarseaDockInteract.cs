using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Con Thuyền Sao 3D neo đậu tại Cầu Cảng (nhấn F để mở bảng Du Hành Biển Sao hoặc Quay Về Đảo Nhà).
/// </summary>
public class StarseaDockInteract : MonoBehaviour
{
    public static event Action OnAnyBoatInteractRequested;

    public float interactRadius = 5.4f;
    public KeyCode interactKey = KeyCode.F;

    private Transform player;
    private GameObject promptGo;
    private TMP_Text promptText;
    private float bobPhase;
    private Vector3 basePos;

    void Start()
    {
        basePos = transform.position;
        BuildBoatVisual();
        FindPlayer();
    }

    void Update()
    {
        // Thuyền nhấp nhô nhẹ trên sóng nước
        bobPhase += Time.deltaTime * 1.6f;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(bobPhase) * 0.08f, 0f);

        if (player == null) FindPlayer();
        if (player == null) return;

        bool blocked = GameStateManager.GameplayBlocked;
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;

        if (promptGo != null)
        {
            bool show = inRange && !blocked;
            if (promptGo.activeSelf != show) promptGo.SetActive(show);
            if (show)
            {
                if (promptText != null)
                {
                    bool onWild = StarseaVoyageManager.Instance != null && StarseaVoyageManager.Instance.IsOnWildIslet;
                    promptText.text = onWild
                        ? $"Nhấn [{interactKey}] Quay Về Đảo Nhà"
                        : $"Nhấn [{interactKey}] Ra Khơi Biển Sao";
                }
                if (Camera.main != null)
                    promptGo.transform.forward = Camera.main.transform.forward;
            }
        }

        if (inRange && !blocked && Input.GetKeyDown(interactKey))
            OnAnyBoatInteractRequested?.Invoke();
    }

    private void BuildBoatVisual()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material hullMat = CreateMat(s, new Color(0.56f, 0.34f, 0.18f));
        Material sailMat = CreateMat(s, new Color(0.96f, 0.94f, 0.88f));
        Material starLanternMat = CreateMat(s, new Color(1f, 0.88f, 0.42f), emissive: true);

        // Thân thuyền
        GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hull.name = "BoatHull";
        hull.transform.SetParent(transform, false);
        hull.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        hull.transform.localScale = new Vector3(2.2f, 0.65f, 4.4f);
        hull.GetComponent<Renderer>().sharedMaterial = hullMat;

        // Cột buồm
        GameObject mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mast.name = "BoatMast";
        mast.transform.SetParent(transform, false);
        mast.transform.localPosition = new Vector3(0f, 2.2f, 0.2f);
        mast.transform.localScale = new Vector3(0.16f, 2.0f, 0.16f);
        mast.GetComponent<Renderer>().sharedMaterial = hullMat;
        Destroy(mast.GetComponent<Collider>());

        // Cánh buồm trắng ấm
        GameObject sail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sail.name = "BoatSail";
        sail.transform.SetParent(transform, false);
        sail.transform.localPosition = new Vector3(0f, 2.4f, 0.35f);
        sail.transform.localScale = new Vector3(2.5f, 2.2f, 0.08f);
        sail.GetComponent<Renderer>().sharedMaterial = sailMat;
        Destroy(sail.GetComponent<Collider>());

        // Đèn lồng sao ở mũi thuyền
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "StarLantern";
        orb.transform.SetParent(transform, false);
        orb.transform.localPosition = new Vector3(0f, 1.05f, 2.15f);
        orb.transform.localScale = Vector3.one * 0.42f;
        orb.GetComponent<Renderer>().sharedMaterial = starLanternMat;
        Destroy(orb.GetComponent<Collider>());

        GameObject lightGo = new GameObject("BoatLight");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.3f, 2.2f);
        Light pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.88f, 0.45f);
        pt.intensity = 2.6f;
        pt.range = 8f;

        promptGo = new GameObject("BoatPromptCanvas", typeof(Canvas));
        promptGo.transform.SetParent(transform, false);
        promptGo.transform.localPosition = new Vector3(0f, 3.65f, 0f);
        promptGo.transform.localScale = Vector3.one * 0.01f;
        promptGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(promptGo.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"Nhấn [{interactKey}] Ra Khơi Biển Sao";
        tmp.fontSize = 38f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.65f, 0.95f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(540f, 70f);
        promptText = tmp;
        promptGo.SetActive(false);
    }

    private static Material CreateMat(Shader s, Color c, bool emissive = false)
    {
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 2.0f);
        }
        return m;
    }

    private void FindPlayer()
    {
        ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
        if (mv != null) player = mv.transform;
    }
}
