#if UNITY_EDITOR
// 将天空盒 B（Poly Haven CC0 · kloofendal_overcast_puresky 柔和阴天）配置到两个实验室场景。
// 用法：Unity 恢复后复制到 Assets/Editor/SkyboxB_Applier.cs，菜单 Tools/Skybox B/Apply Skybox B
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SkyboxB_Applier
{
    const string HDR_SRC = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/raw/skybox/kloofendal_overcast_puresky_1k.hdr";
    const string DST_DIR = "Assets/Scene/Test/Skyboxes";
    const string HDR_DST = DST_DIR + "/kloofendal_overcast_puresky_1k.hdr";
    const string MAT_DST = DST_DIR + "/Sky_B_Overcast.mat";
    const string S1 = "Assets/Scene/Test/Lab_BSL2.unity";
    const string S2 = "Assets/Scene/Test/Lab_DS3.unity";

    [MenuItem("Tools/Skybox B/Apply Skybox B")]
    public static void Apply()
    {
        if (!AssetDatabase.IsValidFolder(DST_DIR))
        {
            AssetDatabase.CreateFolder("Assets/Scene/Test", "Skyboxes");
        }
        if (!File.Exists(HDR_DST))
        {
            File.Copy(HDR_SRC, HDR_DST, true);
            AssetDatabase.ImportAsset(HDR_DST, ImportAssetOptions.ForceSynchronousImport);
        }
        var imp = AssetImporter.GetAtPath(HDR_DST) as TextureImporter;
        if (imp == null) { Debug.LogError("[SkyB] HDR importer missing"); return; }
        imp.textureType = TextureImporterType.Default;
        imp.textureShape = TextureImporterShape.TextureCube;
        imp.sRGBTexture = false;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.SaveAndReimport();

        var cubemap = AssetDatabase.LoadAssetAtPath<Texture>(HDR_DST);
        Debug.Log("[SkyB] cubemap=" + (cubemap == null ? "null" : cubemap.name + " " + cubemap.width + "x" + cubemap.height + " type=" + cubemap.GetType().Name));

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_DST);
        var shader = Shader.Find("Skybox/Cubemap");
        if (shader == null) { Debug.LogError("[SkyB] Skybox/Cubemap shader missing"); return; }
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MAT_DST); }
        mat.shader = shader;
        mat.SetTexture("_Tex", cubemap);
        if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.0f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        foreach (var scene in new[] { S1, S2 })
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            RenderSettings.skybox = mat;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene);
            Debug.Log("[SkyB] applied to " + scene);
        }
        EditorSceneManager.OpenScene(S2, OpenSceneMode.Single);
        Debug.Log("[SkyB] DONE");
    }
}
#endif
