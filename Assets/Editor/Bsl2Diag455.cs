using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag455
{
    static void L(StringBuilder sb, string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/455 Scene View Mobility Diagnostic")]
    static void Run()
    {
        var sb = new StringBuilder();
        L(sb, "=== EDITOR STATE ===");
        L(sb, "isPlaying=" + EditorApplication.isPlaying + " isPaused=" + EditorApplication.isPaused
            + " isCompiling=" + EditorApplication.isCompiling + " isUpdating=" + EditorApplication.isUpdating
            + " Application.isPlaying=" + Application.isPlaying);
        L(sb, "Tools.current=" + Tools.current + " pivot=" + Tools.pivotMode + " handleRotation=" + Tools.handleRotation);

        try
        {
            var vt = typeof(Tools).GetProperty("viewTool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            L(sb, "Tools.viewTool=" + (vt != null ? vt.GetValue(null).ToString() : "N/A"));
        }
        catch (Exception e) { L(sb, "viewTool err: " + e.Message); }

        L(sb, "=== SCENE VIEWS ===");
        var svs = SceneView.sceneViews;
        L(sb, "count=" + svs.Count + " lastActive=" + (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.name : "NULL"));
        foreach (SceneView sv in svs)
        {
            L(sb, "  [" + sv.name + "] pos=" + sv.camera.transform.position.ToString("F3")
                + " rot=" + sv.camera.transform.rotation.eulerAngles.ToString("F2")
                + " is2D=" + sv.in2DMode + " viewMode=" + (typeof(SceneView).GetField("m_ViewMode", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(sv) ?? "n/a")
                + " size=" + sv.position.size.ToString("F0")
                + " focused=" + sv.hasFocus + " maximized=" + sv.maximized);
            try
            {
                var f = typeof(SceneView).GetField("m_IsLocked", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null) L(sb, "    locked=" + f.GetValue(sv));
                var f2 = typeof(SceneView).GetField("m_ViewTool", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f2 != null) L(sb, "    viewTool=" + f2.GetValue(sv));
            }
            catch (Exception e) { L(sb, "    reflect err: " + e.Message); }
        }

        L(sb, "=== EDITOR PREFS (SNAP / NAV) ===");
        string[] keys = {
            "SceneView/Snap/Enabled", "SceneView/Snap/Move", "SceneView/Snap/Rotate",
            "SceneView/Snap/Scale", "SceneView/SnapIncrement", "SceneView/Grid",
            "SceneView/Snap", "SceneView/Fly/Enabled", "SceneView/Orbit/Enabled",
            "SceneView/Depth", "SceneView/Camera/AlwaysOnTop", "SceneView/FocusOnSelection"
        };
        foreach (var k in keys)
            L(sb, "  " + k + " = " + EditorPrefs.GetString(k, "<unset>"));

        L(sb, "=== SELECTION & CONTROLLER ===");
        L(sb, "selection=" + (Selection.activeGameObject != null ? Selection.activeGameObject.name : "NONE"));
        foreach (var t in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (t == null) continue;
            var tn = t.GetType().Name;
            if (tn.Contains("FirstPerson") || tn.Contains("PlayerMove") || tn.Contains("CameraControl"))
                L(sb, "  MB " + tn + " enabled=" + t.enabled + " go=" + (t.gameObject != null ? t.gameObject.name : "?"));
        }
        foreach (var cc in Resources.FindObjectsOfTypeAll<CharacterController>())
            L(sb, "  CharCtrl " + cc.name + " enabled=" + cc.enabled + " active=" + cc.gameObject.activeInHierarchy);

        L(sb, "=== CAMERAS IN SCENE ===");
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>())
            L(sb, "  " + c.name + " enabled=" + c.enabled + " pos=" + c.transform.position.ToString("F2"));

        string outPath = @"D:\WorkBuddyProjects\虚仿-遗传学实验虚拟仿真实验\建模\过程文件\lab_models\work\bsl2_diag455.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag455] written " + outPath);
    }
}
