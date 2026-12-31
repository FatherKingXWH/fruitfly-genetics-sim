using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply457
{
    [MenuItem("Tools/Art/BSL2/457 Restore FPSController Move")]
    static void Run()
    {
        var sb = new StringBuilder();
        var go = GameObject.Find("FPSController");
        if (go == null) { sb.AppendLine("FPSController NOT FOUND"); }
        else
        {
            var cc = go.GetComponent<CharacterController>();
            var fpc = go.GetComponent<FirstPersonController>();
            sb.AppendLine("go=" + go.name + " active=" + go.activeInHierarchy
                + " pos=" + go.transform.position.ToString("F3"));
            if (cc != null)
            {
                sb.AppendLine("CharCtrl before enabled=" + cc.enabled + " isTrigger=" + cc.isTrigger
                    + " height=" + cc.height + " radius=" + cc.radius);
                cc.enabled = true;
                sb.AppendLine("CharCtrl after enabled=" + cc.enabled);
            }
            if (fpc != null)
            {
                fpc.enabled = true;
                sb.AppendLine("FPC enabled=" + fpc.enabled + " m_Camera=" + (fpc.m_Camera != null ? fpc.m_Camera.name : "NULL"));
            }
            EditorUtility.SetDirty(go);
            if (cc != null) EditorUtility.SetDirty(cc);
        }
        var sc = SceneManager.GetActiveScene();
        bool saved = EditorSceneManager.SaveScene(sc);
        sb.AppendLine("scene=" + sc.path + " saved=" + saved);
        string outPath = @"D:\WorkBuddyProjects\虚仿-遗传学实验虚拟仿真实验\建模\过程文件\lab_models\work\bsl2_apply457.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply457] " + sb.ToString().Replace("\n", " | "));
    }
}
