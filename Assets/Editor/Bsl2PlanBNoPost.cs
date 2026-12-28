using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2PlanBNoPost
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2_PlanB.unity";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_planb_log.txt";
    [MenuItem("Tools/Art/PlanB/7 Disable Post (PlanBGuard, no LabPolish)")]
    public static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            foreach (var g in Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (g == null) continue;
                if (g.GetType().Name == "LabStartupGuard")
                {
                    var go = g.gameObject;
                    if (go.GetComponent<PlanBGuard>() == null) go.AddComponent<PlanBGuard>();
                    Object.DestroyImmediate(g);
                    sb.AppendLine("LabStartupGuard -> PlanBGuard on " + go.name);
                }
            }
            foreach (var v in Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true))
            {
                if (v.gameObject.name == "URP_LabPostVolume") { v.gameObject.SetActive(false); sb.AppendLine("volume off " + v.name); }
            }
            // 主相机序列化层面也关掉后处理
            foreach (var c in Object.FindObjectsOfType<Camera>(true))
            {
                if (c == null) continue;
                var d = c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (d != null) { d.renderPostProcessing = false; sb.AppendLine("post off on cam " + c.name); }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
    }
}
