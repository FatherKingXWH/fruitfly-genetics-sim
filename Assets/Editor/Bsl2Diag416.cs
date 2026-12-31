using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Diag416
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag416.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string MatInfo(Material m)
    {
        if (m == null) return "null";
        string p = AssetDatabase.GetAssetPath(m);
        string bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "-";
        string em = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString("F3") : "-";
        string tex = "";
        if (m.HasProperty("_BaseMap")) { var t = m.GetTexture("_BaseMap"); if (t != null) tex += " map=" + t.name; }
        if (m.HasProperty("_MainTex")) { var t = m.GetTexture("_MainTex"); if (t != null && tex == "") tex += " tex=" + t.name; }
        return m.name + " [id=" + m.GetInstanceID() + " path=" + (p == "" ? "inMemory" : p) + " sh=" + m.shader.name + " bc=" + bc + " em=" + em + tex + "]";
    }

    static void DumpRenderer(string path)
    {
        var go = GameObject.Find(path);
        if (go == null) { L("MISSING " + path); return; }
        var r = go.GetComponent<MeshRenderer>();
        var mf = go.GetComponent<MeshFilter>();
        var m = mf != null ? mf.sharedMesh : null;
        L("== " + path + " active=" + go.activeSelf + " pos=" + go.transform.position.ToString("F3") + " rot=" + go.transform.eulerAngles.ToString("F1"));
        if (m != null)
        {
            L("  MESH " + m.name + " verts=" + m.vertexCount + " subs=" + m.subMeshCount + " localBounds=" + m.bounds.center.ToString("F3") + "/" + m.bounds.size.ToString("F3"));
            var wp = go.transform.TransformPoint(m.bounds.center);
            L("  WORLD BOUNDS center=" + wp.ToString("F3") + " size=" + (Vector3.Scale(m.bounds.size, go.transform.lossyScale)).ToString("F3"));
            if (r != null)
            {
                var mats = r.sharedMaterials;
                for (int s = 0; s < mats.Length; s++)
                {
                    var tr = m.GetTriangles(s);
                    var b = new Bounds(); bool first = true;
                    for (int i = 0; i < tr.Length; i++)
                    {
                        var p = go.transform.TransformPoint(m.vertices[tr[i]]);
                        if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                    }
                    L("  SUB" + s + " tris=" + tr.Length / 3 + " bounds=" + b.center.ToString("F3") + "/" + b.size.ToString("F3") + " | " + MatInfo(mats[s]));
                }
            }
        }
        if (r != null) L("  lm=" + r.lightmapIndex + " scaleOffset=" + r.lightmapScaleOffset.ToString("F4") + " probe=" + r.lightProbeUsage);
    }

    static string HierPath(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    [MenuItem("Tools/Art/BSL2/416 Door And Shared Material Diagnostic")]
    static void Run()
    {
        sb.Length = 0;
        L("== 416 " + DateTime.Now.ToString("s"));
        try
        {
            DumpRenderer("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings");
            DumpRenderer("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            DumpRenderer("Lab_BSL2_Model/Visual/E04_CO2Incubator/E04_Incubator");

            L("");
            L("== DOOR OBJECTS");
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Door_"))
                    {
                        var r = t.GetComponent<MeshRenderer>();
                        var mf = t.GetComponent<MeshFilter>();
                        var m = mf != null ? mf.sharedMesh : null;
                        string ms = m == null ? "null" : m.name + " v=" + m.vertexCount + " sub=" + m.subMeshCount;
                        L("  " + HierPath(t) + " active=" + t.gameObject.activeSelf + " pos=" + t.position.ToString("F3") + " mesh=" + ms
                          + " lm=" + (r != null ? r.lightmapIndex.ToString() : "-")
                          + " mats=" + (r == null ? "-" : string.Join(",", Array.ConvertAll(r.sharedMaterials, x => x == null ? "null" : x.name))));
                    }

            L("");
            L("== SHARED MATERIAL USERS (IslandShelf & E04_Incubator)");
            var shelf = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            var inc = GameObject.Find("Lab_BSL2_Model/Visual/E04_CO2Incubator/E04_Incubator");
            var targets = new Dictionary<int, string>();
            if (shelf != null) foreach (var mm in shelf.GetComponent<MeshRenderer>().sharedMaterials) if (mm != null) targets[mm.GetInstanceID()] = "SHELF:" + mm.name;
            if (inc != null) foreach (var mm in inc.GetComponent<MeshRenderer>().sharedMaterials) if (mm != null) targets[mm.GetInstanceID()] = "INC:" + mm.name;
            var users = new Dictionary<int, List<string>>();
            foreach (var kv in targets) users[kv.Key] = new List<string>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var mm in r.sharedMaterials)
                        if (mm != null && users.ContainsKey(mm.GetInstanceID())) users[mm.GetInstanceID()].Add(HierPath(r.transform));
            foreach (var kv in users)
            {
                L("  MAT " + kv.Key + " " + targets[kv.Key] + " users=" + kv.Value.Count);
                foreach (var u in kv.Value) L("    " + u);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[416] done -> " + LOG);
    }
}
