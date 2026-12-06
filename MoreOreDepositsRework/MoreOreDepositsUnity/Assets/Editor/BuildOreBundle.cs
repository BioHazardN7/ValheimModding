using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Put this file into <UnityProject>/Assets/Editor/
// Menu: Tools -> Build MoreOreDepositsRework bundle
// Output: Assets/AssetBundles/more_ore_deposits_bundle  ->  copy to MoreOreDepositsRework/assets/
public static class BuildOreBundle
{
    const string BundleName = "more_ore_deposits_bundle";

    static readonly string[] Prefabs =
    {
        "MineRock_Gold", "MineRock_Iron_Small", "MineRock_Silver_Small",
        "MineRock_Blackmetal", "MineRock_Coal",
        "GoldOre", "GoldOre_LowGrade"
    };

    static readonly string[] IconSprites = { "GoldOre", "GoldOre_LowGrade", "GoldIngot" };

    [MenuItem("Tools/Build MoreOreDepositsRework bundle")]
    static void Build()
    {
        var assets = new List<string>();
        foreach (var name in Prefabs)
        {
            string found = null;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == name) { found = p; break; }
            }
            if (found == null) { Debug.LogError("Prefab not found: " + name); return; }
            assets.Add(found);
        }

        // Item icons (Sprites). Game components are added by the mod code, so the icons are added explicitly.
        foreach (var spriteName in IconSprites)
        {
            bool found = false;
            foreach (var guid in AssetDatabase.FindAssets(spriteName + " t:Sprite"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == spriteName) { assets.Add(p); found = true; break; }
            }
            if (!found) Debug.LogWarning("Sprite not found: " + spriteName + " - the item icon will be missing.");
        }

        const string outDir = "Assets/AssetBundles";
        Directory.CreateDirectory(outDir);
        var build = new AssetBundleBuild { assetBundleName = BundleName, assetNames = assets.ToArray() };
        BuildPipeline.BuildAssetBundles(outDir, new[] { build },
            BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows64);
        Debug.Log("Built " + outDir + "/" + BundleName + " (" + assets.Count + " assets)");
        AssetDatabase.Refresh();
    }
}
