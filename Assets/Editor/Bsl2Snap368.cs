using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Snap368
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_snap368.txt";

    [MenuItem("Tools/Art/BSL2/368 Diagnose SceneView Snap")]
    static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine("=== EditorPrefs probes ===");
            string[] bkeys = {
                "Snap/SceneViewSnap", "SceneViewSnap", "SceneView..snap",
                "SceneView/Snap/Enabled", "SceneView/Snap Enable", "SceneView/Grid",
                "Scene/Grid", "Scene View/Vertex Snapping"
            };
            foreach (var k in bkeys)
                sb.AppendLine("  bool " + k + " = " + EditorPrefs.GetBool(k, false));
            string[] fkeys = { "SceneView/Snap Increment", "SceneView/SnapMove", "SceneView/Snap/Move" };
            foreach (var k in fkeys)
                sb.AppendLine("  float " + k + " = " + EditorPrefs.GetFloat(k, -1f));
            string[] skeys = { "SceneView/Snap Increment", "SceneView/SnapSettings", "Scene/Grid", "Snap/SnapIncrement", "Tools/Snap Settings" };
            foreach (var k in skeys)
                sb.AppendLine("  string " + k + " = " + EditorPrefs.GetString(k, "<none>"));
            sb.AppendLine("  isPlaying = " + EditorApplication.isPlaying);
            int mrCount = UnityEngine.Object.FindObjectsOfType<MeshRenderer>().Length;
            int probeCount = UnityEngine.Object.FindObjectsOfType<ReflectionProbe>().Length;
            int lightCount = UnityEngine.Object.FindObjectsOfType<Light>().Length;
            sb.AppendLine("  scene stats: MeshRenderer=" + mrCount + " ReflectionProbe=" + probeCount + " Light=" + lightCount);

            sb.AppendLine("=== SceneView fields (snap/grid) ===");
            var sv = SceneView.lastActiveSceneView;
            sb.AppendLine("  lastActiveSceneView=" + (sv == null ? "NULL" : sv.name));
            if (sv != null)
            {
                for (Type t = sv.GetType(); t != null; t = t.BaseType)
                {
                    foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        string n = f.Name.ToLower();
                        if (n.Contains("snap") || n.Contains("grid"))
                        {
                            object v = null;
                            try { v = f.GetValue(sv); } catch { }
                            sb.AppendLine("  " + t.Name + "." + f.Name + " : " + f.FieldType.Name + " = " + Describe(v));
                        }
                    }
                }
                sb.AppendLine("  view position=" + sv.position.ToString("F2") + " size=" + sv.size.ToString("F2"));
            }

            sb.AppendLine("=== Tools static ===");
            foreach (var p in typeof(Tools).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                try { sb.AppendLine("  " + p.Name + " = " + p.GetValue(null, null)); } catch { }
            }

            sb.AppendLine("=== Object transforms ===");
            string[] paths = {
                "Group_培养基配制台",
                "Group_培养基配制台/G01_WeighingBoat_and_Spatula",
                "Group_培养基配制台/Spatula",
                "Group_培养基配制台/Spatula/Spatula_Spoon"
            };
            foreach (var path in paths)
            {
                var go = GameObject.Find(path);
                if (go == null) { sb.AppendLine("  MISSING " + path); continue; }
                var tr = go.transform;
                sb.AppendLine("  " + path);
                sb.AppendLine("    localPos=" + tr.localPosition.ToString("F4") + " localRot=" + tr.localEulerAngles.ToString("F2") + " localScale=" + tr.localScale.ToString("F4"));
                sb.AppendLine("    worldPos=" + tr.position.ToString("F4") + " worldRot=" + tr.eulerAngles.ToString("F2"));
            }
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        System.IO.File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[368] done -> " + LOG);
    }

    static string Describe(object v)
    {
        if (v == null) return "null";
        var t = v.GetType();
        if (t.IsPrimitive || t == typeof(string) || t == typeof(Vector3) || t == typeof(Vector2) || t == typeof(Quaternion))
            return v.ToString();
        var sb = new StringBuilder();
        foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            try { sb.Append(f.Name + "=" + f.GetValue(v) + "; "); } catch { }
        }
        return "{" + sb + "}";
    }
}
