using System.IO;
using UnityEditor;
using UnityEngine;

// Tools -> Pack Metallic + Smoothness map
// Unity's Standard shader wants ONE texture: R = metallic, A = smoothness.
// This tool builds it from two grey-scale maps (e.g. "Fresnel IOR" and "Reflection Glossiness").
public class PackMetallicSmoothness : ScriptableWizard
{
    [Tooltip("Optional. Grey-scale metallic map (R is used). Empty = fully metallic, which is right for gold.")]
    public Texture2D metallicSource;

    [Tooltip("Reflection Glossiness map: white = smooth, black = rough.")]
    public Texture2D glossinessSource;

    [Tooltip("Tick if the glossiness map is a ROUGHNESS map (white = rough).")]
    public bool invertGlossiness = false;

    [Tooltip("The existing gold2_metallic.png is overwritten in place, so the material keeps its reference.")]
    public string outputPath = "Assets/Texture2D/gold2_metallic.png";

    [MenuItem("Tools/Pack Metallic + Smoothness map")]
    static void Open()
    {
        DisplayWizard<PackMetallicSmoothness>("Pack Metallic + Smoothness", "Pack");
    }

    void OnWizardUpdate()
    {
        isValid = glossinessSource != null && !string.IsNullOrEmpty(outputPath);
        helpString = "Output: R = metallic, A = smoothness. Source maps are switched to linear (sRGB off) automatically.";
    }

    void OnWizardCreate()
    {
        SetLinear(metallicSource);
        SetLinear(glossinessSource);

        int w = glossinessSource.width;
        int h = glossinessSource.height;
        Color[] gloss = Read(glossinessSource, w, h);
        Color[] metal = metallicSource != null ? Read(metallicSource, w, h) : null;

        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++)
        {
            float m = metal != null ? metal[i].r : 1f;
            float s = gloss[i].r;
            if (invertGlossiness) s = 1f - s;
            pixels[i] = new Color(m, m, m, s);
        }

        var result = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        result.SetPixels(pixels);
        result.Apply();
        File.WriteAllBytes(outputPath, result.EncodeToPNG());
        DestroyImmediate(result);

        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
        if (importer != null)
        {
            importer.sRGBTexture = false;          // data texture, not a colour
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;  // the alpha channel is smoothness
            importer.SaveAndReimport();
        }
        Debug.Log("Packed metallic (R) + smoothness (A) into " + outputPath + " (" + w + "x" + h + ")");
    }

    static void SetLinear(Texture2D texture)
    {
        if (texture == null) return;
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
        if (importer != null && importer.sRGBTexture)
        {
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
        }
    }

    // Works for textures that are not marked "Read/Write"
    static Color[] Read(Texture2D source, int w, int h)
    {
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(source, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        copy.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        Color[] result = copy.GetPixels();
        DestroyImmediate(copy);
        return result;
    }
}
