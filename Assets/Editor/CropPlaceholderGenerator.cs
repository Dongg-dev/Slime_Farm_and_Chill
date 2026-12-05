using UnityEditor;
using UnityEngine;

public class CropPlaceholderGenerator
{
    [MenuItem("Tools/Tạo Model Cây Test (Placeholder)")]
    public static void GenerateCropPlaceholders()
    {
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "CropPlaceholders");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "CropPlaceholders");

        Material matLeaf = GetOrCreateMat("Mat_CropLeaf", new Color(0.2f, 0.72f, 0.25f));
        Material matCarrot = GetOrCreateMat("Mat_CropCarrot", new Color(0.95f, 0.45f, 0.1f));
        Material matTomato = GetOrCreateMat("Mat_CropTomato", new Color(0.9f, 0.15f, 0.15f));
        Material matWood = GetOrCreateMat("Mat_CropTrellis", new Color(0.45f, 0.28f, 0.14f));

        // --- 1. CÀ RỐT (Thu hoạch 1 lần) ---
        CreateCarrotStage0(matLeaf);
        CreateCarrotStage1(matLeaf);
        CreateCarrotStage2(matLeaf, matCarrot);

        // --- 2. CÀ CHUA LEO GIÀN (Thu hoạch nhiều lần) ---
        CreateTomatoStage(0, matWood, matLeaf, matTomato);
        CreateTomatoStage(1, matWood, matLeaf, matTomato);
        CreateTomatoStage(2, matWood, matLeaf, matTomato);
        // --- 3. LÚA (Thu hoạch bằng Liềm) ---
        Material matRiceRipe = GetOrCreateMat("Mat_CropRiceRipe", new Color(0.95f, 0.8f, 0.15f));
        CreateRiceStage(0, matLeaf, matRiceRipe);
        CreateRiceStage(1, matLeaf, matRiceRipe);
        CreateRiceStage(2, matLeaf, matRiceRipe);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Đã tạo xong 6 Prefab cây test trong Assets/Prefabs/CropPlaceholders!");
    }

    static void CreateCarrotStage0(Material leaf)
    {
        GameObject root = new GameObject("Carrot_Stage0");
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(-0.05f, 0.08f, 0f), new Vector3(0.06f, 0.16f, 0.06f), new Vector3(0, 0, 20));
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0.05f, 0.08f, 0f), new Vector3(0.06f, 0.16f, 0.06f), new Vector3(0, 0, -20));
        SaveAndClean(root);
    }

    static void CreateCarrotStage1(Material leaf)
    {
        GameObject root = new GameObject("Carrot_Stage1");
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.36f, 0.18f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(-0.12f, 0.16f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0, 0, 28));
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0.12f, 0.16f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0, 0, -28));
        SaveAndClean(root);
    }

    static void CreateCarrotStage2(Material leaf, Material carrot)
    {
        GameObject root = new GameObject("Carrot_Stage2");
        // Phần đầu củ cà rốt nhô lên khỏi đất
        AddPart(root, PrimitiveType.Cylinder, carrot, new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.1f, 0.24f), Vector3.zero);
        // Tán lá lớn bên trên
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0f, 0.32f, 0f), new Vector3(0.22f, 0.42f, 0.22f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(-0.16f, 0.28f, 0f), new Vector3(0.14f, 0.36f, 0.14f), new Vector3(0, 0, 32));
        AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0.16f, 0.28f, 0f), new Vector3(0.14f, 0.36f, 0.14f), new Vector3(0, 0, -32));
        SaveAndClean(root);
    }

    static void CreateTomatoStage(int stage, Material wood, Material leaf, Material tomato)
    {
        GameObject root = new GameObject($"Tomato_Stage{stage}");

        // Khung giàn gỗ (2 cột đứng + 2 thanh ngang)
        AddPart(root, PrimitiveType.Cube, wood, new Vector3(-0.35f, 0.65f, 0f), new Vector3(0.08f, 1.3f, 0.08f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, wood, new Vector3(0.35f, 0.65f, 0f), new Vector3(0.08f, 1.3f, 0.08f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, wood, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 0.06f, 0.06f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, wood, new Vector3(0f, 1.15f, 0f), new Vector3(0.8f, 0.06f, 0.06f), Vector3.zero);

        if (stage == 0)
        {
            // Mầm nhỏ dưới chân giàn
            AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.24f, 0.18f), Vector3.zero);
        }
        else
        {
            // Dây leo phủ kín giàn (Stage 1 và 2)
            AddPart(root, PrimitiveType.Cube, leaf, new Vector3(0f, 0.65f, 0f), new Vector3(0.65f, 1.0f, 0.28f), Vector3.zero);
        }

        if (stage == 2)
        {
            // 4 quả cà chua đỏ chín mọng (2 mặt trước/sau)
            AddPart(root, PrimitiveType.Sphere, tomato, new Vector3(-0.18f, 0.85f, 0.16f), Vector3.one * 0.18f, Vector3.zero);
            AddPart(root, PrimitiveType.Sphere, tomato, new Vector3(0.16f, 0.55f, 0.16f), Vector3.one * 0.18f, Vector3.zero);
            AddPart(root, PrimitiveType.Sphere, tomato, new Vector3(0.15f, 0.9f, -0.16f), Vector3.one * 0.18f, Vector3.zero);
            AddPart(root, PrimitiveType.Sphere, tomato, new Vector3(-0.15f, 0.5f, -0.16f), Vector3.one * 0.18f, Vector3.zero);
        }

        SaveAndClean(root);
    }
    static void CreateRiceStage(int stage, Material leaf, Material ripe)
    {
        GameObject root = new GameObject($"Rice_Stage{stage}");
        Material mat = (stage == 2) ? ripe : leaf;
        float height = (stage == 0) ? 0.25f : (stage == 1 ? 0.55f : 0.75f);

        // Tạo bụi gồm 5 nhánh lúa mọc xòe ra xung quanh
        Vector3[] offsets = {
            new Vector3(0f, 0f, 0f),
            new Vector3(-0.18f, 0f, -0.15f),
            new Vector3(0.18f, 0f, -0.15f),
            new Vector3(-0.15f, 0f, 0.18f),
            new Vector3(0.15f, 0f, 0.18f)
        };
        Vector3[] rots = {
            Vector3.zero,
            new Vector3(-12f, 0f, 12f),
            new Vector3(-12f, 0f, -12f),
            new Vector3(12f, 0f, 12f),
            new Vector3(12f, 0f, -12f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            Vector3 pos = offsets[i] + Vector3.up * (height * 0.5f);
            AddPart(root, PrimitiveType.Cube, mat, pos, new Vector3(0.06f, height, 0.06f), rots[i]);
        }

        SaveAndClean(root);
    }
    static void AddPart(GameObject parent, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale, Vector3 rot)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rot;
        part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static Material GetOrCreateMat(string name, Color color)
    {
        string path = $"Assets/Materials/CropPlaceholders/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static void SaveAndClean(GameObject obj)
    {
        string path = $"Assets/Prefabs/CropPlaceholders/{obj.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
    }

    static void EnsureFolder(string parent, string newFolder)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{newFolder}"))
            AssetDatabase.CreateFolder(parent, newFolder);
    }
}