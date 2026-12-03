using UnityEditor;
using UnityEngine;

/// <summary>Design pass: swap the yard ground texture live (play mode).</summary>
public static class GroundLab
{
    public static string Swap(string albedo, string normal, float tile)
    {
        AssetDatabase.Refresh();
        foreach (var p in new[] { albedo, normal })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            bool n = p.Contains("_Normal");
            if (ti.textureType != (n ? TextureImporterType.NormalMap : TextureImporterType.Default) || ti.anisoLevel != 8)
            {
                ti.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !n; ti.anisoLevel = 8; ti.maxTextureSize = 2048; ti.wrapMode = TextureWrapMode.Repeat;
                ti.SaveAndReimport();
            }
        }
        var a = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
        var nm = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
        int c = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m != null && m.shader.name == "KW/Gravel")
                {
                    m.SetTexture("_SandMap", a); m.SetTexture("_SandNormal", nm); m.SetFloat("_SandTile", tile); c++;
                }
        return $"swapped {c} {a != null} {nm != null}";
    }
}
