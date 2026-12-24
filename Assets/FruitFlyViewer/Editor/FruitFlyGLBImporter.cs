#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>强制把 FruitFlyViewer/Models 下的 GLB 重新导入为 glTFast 模型资产。</summary>
public static class FruitFlyGLBImporter
{
    public const string MODELS_DIR = "Assets/FruitFlyViewer/Models";

    [MenuItem("FruitFlyViewer/Reimport GLB Models (glTFast)")]
    public static void Reimport()
    {
        var files = Directory.GetFiles(MODELS_DIR, "*.glb", SearchOption.TopDirectoryOnly);
        Debug.Log("[FFV GLB] found " + files.Length + " glb files");
        foreach (var abs in files)
        {
            var rel = abs.Replace("\\", "/");
            var meta = rel + ".meta";
            if (File.Exists(meta)) File.Delete(meta);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var abs in files)
        {
            var rel = abs.Replace("\\", "/");
            AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(rel);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(rel);
            var all = AssetDatabase.LoadAllAssetsAtPath(rel);
            Debug.Log("[FFV GLB] " + Path.GetFileName(rel) +
                      " importer=" + (imp == null ? "null" : imp.GetType().Name) +
                      " mainGO=" + (go == null ? "null" : go.name) +
                      " subAssets=" + all.Length +
                      " goCount=" + all.Count(x => x is GameObject));
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[FFV GLB] REIMPORT DONE");
    }
}
#endif
