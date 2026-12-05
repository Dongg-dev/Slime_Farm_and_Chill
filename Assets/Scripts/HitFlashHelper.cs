using System.Collections.Generic;
using UnityEngine;

public struct HitFlashMaterialEntry
{
    public Material material;
    public bool hasBaseColor;
    public Color originalBaseColor;
    public bool hasColor;
    public Color originalColor;
}

public static class HitFlashHelper
{
    public static void CaptureMaterials(
        GameObject root,
        List<HitFlashMaterialEntry> entries,
        List<Material> ownedMaterials)
    {
        if (root == null) return;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null) continue;

                ownedMaterials.Add(mat);

                bool hasBase = mat.HasProperty("_BaseColor");
                bool hasCol = mat.HasProperty("_Color");
                if (!hasBase && !hasCol) continue;

                entries.Add(new HitFlashMaterialEntry
                {
                    material = mat,
                    hasBaseColor = hasBase,
                    originalBaseColor = hasBase ? mat.GetColor("_BaseColor") : Color.white,
                    hasColor = hasCol,
                    originalColor = hasCol ? mat.GetColor("_Color") : Color.white
                });
            }
        }
    }

    public static void SetColors(List<HitFlashMaterialEntry> entries, bool flashing, Color flashColor)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            HitFlashMaterialEntry entry = entries[i];
            if (entry.material == null) continue;

            if (entry.hasBaseColor)
                entry.material.SetColor("_BaseColor", flashing ? flashColor : entry.originalBaseColor);
            if (entry.hasColor)
                entry.material.SetColor("_Color", flashing ? flashColor : entry.originalColor);
        }
    }

    public static void DestroyOwnedMaterials(List<HitFlashMaterialEntry> entries, List<Material> ownedMaterials)
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            if (ownedMaterials[i] != null)
                Object.Destroy(ownedMaterials[i]);
        }
        ownedMaterials.Clear();
        entries.Clear();
    }
}
