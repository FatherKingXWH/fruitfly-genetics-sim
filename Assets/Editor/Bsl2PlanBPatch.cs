using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2PlanBPatch
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2_PlanB.unity";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_planb_log.txt";
    [MenuItem("Tools/Art/PlanB/3 Restore LabStartupGuard + volume weight 0")]
    public static void Patch()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            foreach (var g in Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (g == null) continue;
                if (g.GetType().Name == "PlanBGuard")
                {
                    var go = g.gameObject;
                    if (go.GetComponent<LabStartupGuard>() == null) go.AddComponent<LabStartupGuard>();
                    Object.DestroyImmediate(g);
                    sb.AppendLine("replaced PlanBGuard with LabStartupGuard on " + go.name);
                }
            }
            foreach (var v in Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true))
            {
                if (v.gameObject.name == "URP_LabPostVolume") { v.gameObject.SetActive(true); v.weight = 0f; v.enabled = true; EditorUtility.SetDirty(v); sb.AppendLine("volume active weight=0 " + v.name); }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
    }
}
