using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2GrilleFix
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_grille_log.txt";

    [MenuItem("Tools/Art/BSL2/45 Brighten Ceiling Grilles")]
    public static void Brighten()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Ceiling");
            if (go == null) sb.AppendLine("Shell_Ceiling NOT FOUND");
            else
            {
                var mr = go.GetComponent<MeshRenderer>();
                foreach (var m in mr.sharedMaterials)
                {
                    if (m == null) continue;
                    bool hepa = m.name.StartsWith("hepa_grille__");
                    bool ret = m.name.StartsWith("return_grille__");
                    if (!hepa && !ret) continue;
                    m.SetColor("_BaseColor", hepa ? new Color(0.56f, 0.60f, 0.62f, 1f) : new Color(0.46f, 0.50f, 0.51f, 1f));
                    m.SetFloat("_Metallic", 0.0f);
                    m.SetFloat("_Smoothness", 0.22f);
                    EditorUtility.SetDirty(m);
                    sb.AppendLine("fixed " + m.name + " base=" + m.GetColor("_BaseColor") + " metal=" + m.GetFloat("_Metallic") + " smooth=" + m.GetFloat("_Smoothness"));
                }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
    }
}
