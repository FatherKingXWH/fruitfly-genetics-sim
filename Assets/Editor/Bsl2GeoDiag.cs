using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// 几何诊断：子网格材质/包围盒 + 窗区三角形检查（排查 z-fight / 黑屏 / 挂钟材质）
public static class Bsl2GeoDiag
{
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_geodiag.txt";

    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }

    static void SubMeshDump(StringBuilder sb, string path)
    {
        var go = GameObject.Find(path);
        if (go == null) { sb.AppendLine("NOT FOUND " + path); return; }
        var mf = go.GetComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();
        if (mf == null || mf.sharedMesh == null) { sb.AppendLine("NO MESH " + path); return; }
        var mesh = mf.sharedMesh;
        sb.AppendLine(string.Format("== {0} | verts={1} tris={2} submeshes={3} | lm={4} | mats=[{5}]",
            path, mesh.vertexCount, mesh.triangles.Length / 3, mesh.subMeshCount, mr != null ? mr.lightmapIndex : -99,
            mr != null ? string.Join(",", mr.sharedMaterials.Select(m => m == null ? "null" : m.name)) : "-"));
        var verts = mesh.vertices;
        var tr = go.transform;
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            var desc = mesh.GetSubMesh(i);
            var mat = (mr != null && i < mr.sharedMaterials.Length) ? mr.sharedMaterials[i] : null;
            var idx = mesh.GetTriangles(i);
            Vector3 mn = Vector3.one * 1e9f, mx = Vector3.one * -1e9f;
            int c = 0; Vector3 sum = Vector3.zero;
            for (int k = 0; k < idx.Length; k += 3)
            {
                Vector3 a = tr.TransformPoint(verts[idx[k]]);
                Vector3 b = tr.TransformPoint(verts[idx[k + 1]]);
                Vector3 d = tr.TransformPoint(verts[idx[k + 2]]);
                Vector3 ctr = (a + b + d) / 3f;
                sum += ctr; c++;
                mn = Vector3.Min(mn, Vector3.Min(a, Vector3.Min(b, d)));
                mx = Vector3.Max(mx, Vector3.Max(a, Vector3.Max(b, d)));
            }
            Vector3 cen = c > 0 ? sum / c : Vector3.zero;
            sb.AppendLine(string.Format("   sub{0} mat={1} tris={2} bbox min({3:0.##},{4:0.##},{5:0.##}) max({6:0.##},{7:0.##},{8:0.##}) cen({9:0.##},{10:0.##},{11:0.##})",
                i, mat != null ? mat.name : "null", idx.Length / 3, mn.x, mn.y, mn.z, mx.x, mx.y, mx.z, cen.x, cen.y, cen.z));
        }
    }

    [MenuItem("Tools/Art/BSL2/21 Diag Geometry Dump")]
    public static void Dump()
    {
        var sb = new StringBuilder();
        var paths = new List<string>{
            "Lab_BSL2_Model/Visual/Shell/Shell_Walls",
            "Lab_BSL2_Model/Visual/Shell/Shell_Window_Frame",
            "Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass",
            "Lab_BSL2_Model/Visual/Shell/Shell_Ceiling",
            "Lab_BSL2_Model/Visual/Shell/Shell_Coves",
            "Lab_BSL2_Model/Visual/Lab/Lab_Fittings",
            "Lab_BSL2_Model/Visual/Anteroom/Anteroom_Fittings",
            "Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings",
            "Lab_BSL2_Model/Visual/WasteRoom/WasteRoom_Fittings",
            "Lab_BSL2_Model/Visual/BSL2plus/BSL2plus_Sign_Lab",
            "Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Sink/E60_Sink_Basin",
            "Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Sink/E60_Sink_Elbow_Lever",
            "Lab_BSL2_Model/Visual/E58_CleanroomStool_Stainless/E58_Stool",
            "Lab_BSL2_Model/Visual/E01_BSC_ClassII_A2_1200/E01_Sash/E01_BSC_Sash/E01_BSC_Sash_Glass",
            "Lab_BSL2_Model/Visual/E01_BSC_ClassII_A2_1200/E01_Cabinet/E01_BSC_Body",
            "Lab_BSL2_Model/Visual/E02_BSC_ClassII_A2_1200/E02_Cabinet/E02_BSC_Body",
        };
        foreach (var p in paths) SubMeshDump(sb, p);

        // 窗区三角形：检查 Shell_Walls 在窗区是否有实体面（未开洞），以及玻璃是否有两层
        sb.AppendLine("\n### WINDOW REGION TRIS (x -4.3..0.8, y 0.9..2.2, z 3.8..4.2)");
        foreach (var p in new[] { "Lab_BSL2_Model/Visual/Shell/Shell_Walls", "Lab_BSL2_Model/Visual/Shell/Shell_Window_Frame", "Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass" })
        {
            var go = GameObject.Find(p);
            if (go == null) { sb.AppendLine("NOT FOUND " + p); continue; }
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var tr = go.transform;
            var verts = mesh.vertices;
            int hit = 0, front = 0;
            float zmin = 999, zmax = -999;
            var normals = new Dictionary<string, int>();
            var zs = new List<string>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetTriangles(s);
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 a = verts[idx[k]], b = verts[idx[k + 1]], c = verts[idx[k + 2]];
                    Vector3 cenL = (a + b + c) / 3f;
                    Vector3 cen = tr.TransformPoint(cenL);
                    if (cen.x < -4.3f || cen.x > 0.8f || cen.y < 0.9f || cen.y > 2.2f || cen.z < 3.8f || cen.z > 4.2f) continue;
                    hit++;
                    Vector3 n = tr.TransformDirection(Vector3.Cross(b - a, c - a).normalized);
                    string key = string.Format("n({0:0.#},{1:0.#},{2:0.#})", n.x, n.y, n.z);
                    if (!normals.ContainsKey(key)) normals[key] = 0;
                    normals[key]++;
                    zmin = Mathf.Min(zmin, cen.z); zmax = Mathf.Max(zmax, cen.z);
                    if (n.z > 0.5f) front++;
                }
            }
            sb.AppendLine(string.Format("{0}: tris_in_region={1} z=[{2:0.###},{3:0.###}] frontTris={4} normals={5}", p, hit, zmin, zmax, front,
                string.Join(" ", normals.OrderByDescending(k => k.Value).Take(6).Select(k => k.Key + "x" + k.Value))));
        }

        File.WriteAllText(OUT, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] written");
    }


    // 北墙带（z≈-3.95, 挂屏/挂钟所在墙面）三角形按材质/包围盒汇总，定位「还是太黑」的物件用哪个材质
    [MenuItem("Tools/Art/BSL2/23 Diag North Wall Items")]
    public static void NorthWall()
    {
        var sb = new StringBuilder();
        var seen = new HashSet<string>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r == null) continue;
            var mfilter = r.GetComponent<MeshFilter>();
            if (mfilter == null || mfilter.sharedMesh == null) continue;
            string path = PathOf(r.transform);
            if (path.IndexOf("Colliders", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (path.IndexOf("Shell/", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var mesh = mfilter.sharedMesh;
            var verts = mesh.vertices; var tr = r.transform;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetTriangles(s);
                var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                string mn = mat != null ? mat.name : "null";
                int cnt = 0;
                float x0=9e9f,x1=-9e9f,y0=9e9f,y1=-9e9f,z0=9e9f,z1=-9e9f;
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 a = tr.TransformPoint(verts[idx[k]]); Vector3 b = tr.TransformPoint(verts[idx[k+1]]); Vector3 c = tr.TransformPoint(verts[idx[k+2]]);
                    Vector3 cen = (a+b+c)/3f;
                    if (cen.z < -4.06f || cen.z > -3.84f || cen.y < 1.5f || cen.y > 2.85f || cen.x < -4.5f || cen.x > 1.5f) continue;
                    cnt++;
                    x0=Mathf.Min(x0,Mathf.Min(a.x,Mathf.Min(b.x,c.x))); x1=Mathf.Max(x1,Mathf.Max(a.x,Mathf.Max(b.x,c.x)));
                    y0=Mathf.Min(y0,Mathf.Min(a.y,Mathf.Min(b.y,c.y))); y1=Mathf.Max(y1,Mathf.Max(a.y,Mathf.Max(b.y,c.y)));
                    z0=Mathf.Min(z0,Mathf.Min(a.z,Mathf.Min(b.z,c.z))); z1=Mathf.Max(z1,Mathf.Max(a.z,Mathf.Max(b.z,c.z)));
                }
                if (cnt == 0) continue;
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0} | mat={1} | tris={2} | x[{3:0.##},{4:0.##}] y[{5:0.##},{6:0.##}] z[{7:0.##},{8:0.##}]", path, mn, cnt, x0,x1,y0,y1,z0,z1));
            }
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_northwall.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] northwall written");
    }

    // 西墙带（x≈-6.85, 挂钟所在墙面）三角形按材质/包围盒汇总，定位「还是太黑」的物件用哪个材质
    [MenuItem("Tools/Art/BSL2/24 Diag West Wall Items")]
    public static void WestWall()
    {
        var sb = new StringBuilder();
        var seen = new HashSet<string>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r == null) continue;
            var mfilter = r.GetComponent<MeshFilter>();
            if (mfilter == null || mfilter.sharedMesh == null) continue;
            string path = PathOf(r.transform);
            if (path.IndexOf("Colliders", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (path.IndexOf("Shell/", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var mesh = mfilter.sharedMesh;
            var verts = mesh.vertices; var tr = r.transform;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetTriangles(s);
                var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                string mn = mat != null ? mat.name : "null";
                int cnt = 0;
                float x0=9e9f,x1=-9e9f,y0=9e9f,y1=-9e9f,z0=9e9f,z1=-9e9f;
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 a = tr.TransformPoint(verts[idx[k]]); Vector3 b = tr.TransformPoint(verts[idx[k+1]]); Vector3 c = tr.TransformPoint(verts[idx[k+2]]);
                    Vector3 cen = (a+b+c)/3f;
                    if (cen.x < -7.1f || cen.x > -6.5f || cen.y < 1.8f || cen.y > 2.95f || cen.z < -4.1f || cen.z > 4.1f) continue;
                    cnt++;
                    x0=Mathf.Min(x0,Mathf.Min(a.x,Mathf.Min(b.x,c.x))); x1=Mathf.Max(x1,Mathf.Max(a.x,Mathf.Max(b.x,c.x)));
                    y0=Mathf.Min(y0,Mathf.Min(a.y,Mathf.Min(b.y,c.y))); y1=Mathf.Max(y1,Mathf.Max(a.y,Mathf.Max(b.y,c.y)));
                    z0=Mathf.Min(z0,Mathf.Min(a.z,Mathf.Min(b.z,c.z))); z1=Mathf.Max(z1,Mathf.Max(a.z,Mathf.Max(b.z,c.z)));
                }
                if (cnt == 0) continue;
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0} | mat={1} | tris={2} | x[{3:0.##},{4:0.##}] y[{5:0.##},{6:0.##}] z[{7:0.##},{8:0.##}]", path, mn, cnt, x0,x1,y0,y1,z0,z1));
            }
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_westwall.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] northwall written");
    }


    [MenuItem("Tools/Art/BSL2/25 Diag Small High Renderers")]
    public static void SmallHigh()
    {
        var sb = new StringBuilder();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r == null) continue;
            string path = PathOf(r.transform);
            if (path.IndexOf("Colliders", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var b = r.bounds;
            float maxd = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (b.center.y < 2.0f || maxd > 0.9f) continue;
            sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0} | mats=[{1}] | cen({2:0.##},{3:0.##},{4:0.##}) size({5:0.##},{6:0.##},{7:0.##}) | rlm={8}",
                path, string.Join(",", r.sharedMaterials.Select(m => m == null ? "null" : m.name)), b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, r.realtimeLightmapIndex));
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_smallhigh.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] smallhigh written");
    }


    [MenuItem("Tools/Art/BSL2/26 Diag Dense Tri Cells")]
    public static void DenseCells()
    {
        var sb = new StringBuilder();
        foreach (var go in new[] { GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings") })
        {
            if (go == null) continue;
            var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>();
            var mesh = mf.sharedMesh; var verts = mesh.vertices; var tr = go.transform;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                string mn = mat != null ? mat.name : "null";
                if (!(mn.StartsWith("print_grey") || mn.StartsWith("housing_dark") || mn.StartsWith("sign_black"))) continue;
                var idx = mesh.GetTriangles(s);
                var cells = new Dictionary<string, int[]>();
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 c = (tr.TransformPoint(verts[idx[k]]) + tr.TransformPoint(verts[idx[k+1]]) + tr.TransformPoint(verts[idx[k+2]])) / 3f;
                    string key = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}|{1:0.00}|{2:0.00}", Mathf.Floor(c.x / 0.25f) * 0.25f, Mathf.Floor(c.y / 0.25f) * 0.25f, Mathf.Floor(c.z / 0.25f) * 0.25f);
                    if (!cells.ContainsKey(key)) cells[key] = new int[] { 0, (int)mn.GetHashCode() };
                    cells[key][0]++;
                }
                sb.AppendLine("== " + mn + " cells=" + cells.Count);
                foreach (var kv in cells.OrderByDescending(x => x.Value[0]).Take(14))
                    sb.AppendLine("   " + kv.Key + " tris=" + kv.Value[0]);
            }
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_densecells.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] densecells written");
    }


    [MenuItem("Tools/Art/BSL2/27 Diag Clock Box")]
    public static void ClockBox()
    {
        var sb = new StringBuilder();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r == null) continue;
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            string path = PathOf(r.transform);
            if (path.IndexOf("Shell/", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var mesh = mf.sharedMesh; var verts = mesh.vertices; var tr = r.transform;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetTriangles(s);
                var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                int cnt = 0; float x0=9e9f,x1=-9e9f,y0=9e9f,y1=-9e9f,z0=9e9f,z1=-9e9f;
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 a = tr.TransformPoint(verts[idx[k]]); Vector3 b = tr.TransformPoint(verts[idx[k+1]]); Vector3 c = tr.TransformPoint(verts[idx[k+2]]);
                    Vector3 cen = (a+b+c)/3f;
                    if (cen.x < -6.45f || cen.x > -5.95f || cen.y < 2.05f || cen.y > 2.7f || cen.z < -3.65f || cen.z > -3.0f) continue;
                    cnt++;
                    x0=Mathf.Min(x0,Mathf.Min(a.x,Mathf.Min(b.x,c.x))); x1=Mathf.Max(x1,Mathf.Max(a.x,Mathf.Max(b.x,c.x)));
                    y0=Mathf.Min(y0,Mathf.Min(a.y,Mathf.Min(b.y,c.y))); y1=Mathf.Max(y1,Mathf.Max(a.y,Mathf.Max(b.y,c.y)));
                    z0=Mathf.Min(z0,Mathf.Min(a.z,Mathf.Min(b.z,c.z))); z1=Mathf.Max(z1,Mathf.Max(a.z,Mathf.Max(b.z,c.z)));
                }
                if (cnt == 0) continue;
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0} | mat={1} | tris={2} | x[{3:0.###},{4:0.###}] y[{5:0.###},{6:0.###}] z[{7:0.###},{8:0.###}]", path, mat != null ? mat.name : "null", cnt, x0,x1,y0,y1,z0,z1));
            }
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_clockbox.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] clockbox written");
    }


    [MenuItem("Tools/Art/BSL2/28 Diag Fridge Lightmap")]
    public static void FridgeLM()
    {
        var sb = new StringBuilder();
        string[] paths = {
            "Lab_BSL2_Model/Visual/E64_LaboratoryRefrigerator_GlassDoor/E64_Cabinet/E64_Cabinet_Body",
            "Lab_BSL2_Model/Visual/Shell/Shell_Walls",
            "Lab_BSL2_Model/Visual/Shell/Shell_Floor",
            "Lab_BSL2_Model/Visual/E58_CleanroomStool_Stainless/E58_Stool",
        };
        foreach (var p in paths)
        {
            var go = GameObject.Find(p);
            if (go == null) { sb.AppendLine("NOT FOUND " + p); continue; }
            var r = go.GetComponent<MeshRenderer>();
            var mf = go.GetComponent<MeshFilter>();
            int lm = r.lightmapIndex;
            var so = r.lightmapScaleOffset;
            sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0} | lm={1} scaleOffset=({2:0.####},{3:0.####},{4:0.####},{5:0.####}) | shadowmask={6} | realtimeLM={7} | staticBatchRoot={8}",
                p, lm, so.x, so.y, so.z, so.w, 0, r.realtimeLightmapIndex,
                r.isPartOfStaticBatch ? "batched" : "no"));
            var b = r.bounds;
            sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "   bounds center({0:0.##},{1:0.##},{2:0.##}) size({3:0.##},{4:0.##},{5:0.##}) mesh={6} tris={7}",
                b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, mf.sharedMesh.name, mf.sharedMesh.triangles.Length / 3));
        }
        for (int i = 0; i < 5; i++)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Scene/Test/Lab_BSL2/Lightmap-" + i + "_comp_light.exr");
            sb.AppendLine("LM" + i + " " + (t != null ? (t.width + "x" + t.height + " fmt=" + t.format) : "null"));
        }
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fridgelm.txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] fridgelm written");
    }


    [MenuItem("Tools/Art/BSL2/29 Diag Fridge Side LM Values")]
    public static void FridgeSideLM()
    {
        var sb = new StringBuilder();
        var go = GameObject.Find("Lab_BSL2_Model/Visual/E64_LaboratoryRefrigerator_GlassDoor/E64_Cabinet/E64_Cabinet_Body");
        if (go == null) { sb.AppendLine("no fridge"); return; }
        var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>();
        var mesh = mf.sharedMesh; var verts = mesh.vertices; var nrm = mesh.normals; var uv2 = mesh.uv2; var tr = go.transform;
        var lms = LightmapSettings.lightmaps;
        if (mr.lightmapIndex < 0 || mr.lightmapIndex >= lms.Length || lms[mr.lightmapIndex].lightmapColor == null) { sb.AppendLine("fridge no lm: " + mr.lightmapIndex); FlushDiag("fridgesidlm", sb); return; }
        var tex = lms[mr.lightmapIndex].lightmapColor;
        var so = mr.lightmapScaleOffset;
        int idx = 0; int side = 0; double sum = 0, sum2 = 0, jitter = 0; int jn = 0;
        var idxArr = mesh.triangles;
        for (int k = 0; k < idxArr.Length; k += 3)
        {
            Vector3 a = verts[idxArr[k]], b = verts[idxArr[k + 1]], c = verts[idxArr[k + 2]];
            Vector3 na = nrm[idxArr[k]], nb = nrm[idxArr[k + 1]], nc = nrm[idxArr[k + 2]];
            Vector3 nW = tr.TransformDirection((na + nb + nc).normalized);
            if (nW.x > -0.7f) continue;
            side++;
            Vector3 uva = uv2[idxArr[k]], uvb = uv2[idxArr[k + 1]], uvc = uv2[idxArr[k + 2]];
            Vector2 u = new Vector2((uva.x + uvb.x + uvc.x) / 3f * so.x + so.z, (uva.y + uvb.y + uvc.y) / 3f * so.y + so.w);
            float v = SampleL(lms, mr.lightmapIndex, u.x, u.y, out float r, out float g, out float bb);
            sum += v; sum2 += v * v;
            // 局部抖动：UV 四周 ±0.004 采样 8 点
            float mn = 9f, mx = -9f;
            for (int j = 0; j < 8; j++)
            {
                float ang = j * Mathf.PI * 2f / 8f;
                float jv = SampleL(lms, mr.lightmapIndex, u.x + Mathf.Cos(ang) * 0.004f, u.y + Mathf.Sin(ang) * 0.004f, out float rr, out float gg, out float b2);
                if (jv < mn) mn = jv; if (jv > mx) mx = jv;
            }
            jitter += (mx - mn); jn++;
            if (side <= 6) sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  tri world({0:0.##},{1:0.##},{2:0.##}) uv({3:0.###},{4:0.###}) lm rgb({5:0.###},{6:0.###},{7:0.###})", tr.TransformPoint((a + b + c) / 3f).x, tr.TransformPoint((a + b + c) / 3f).y, tr.TransformPoint((a + b + c) / 3f).z, u.x, u.y, r, g, bb));
            idx++;
        }
        double m = sum / Mathf.Max(1, idx), sd = Math.Sqrt(Math.Max(0, sum2 / Mathf.Max(1, idx) - m * m));
        sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "E64_Body -X side: tris={0} lmIndex={1} meanLum={2:0.###} std={3:0.###} localJitter(8dir ±0.004uv)={4:0.###} (uv delta {5:0.###} = lightmap px {6:0} at {7}x{8})",
            idx, mr.lightmapIndex, m, sd, jitter / Mathf.Max(1, jn), 0.004f, 0.004f * tex.width, tex.width, tex.height));
        FlushDiag("fridgesidlm", sb);
    }

    static float SampleL(LightmapData[] lms, int i, float u, float v, out float r, out float g, out float b)
    {
        r = g = b = 0;
        if (i < 0 || i >= lms.Length || lms[i].lightmapColor == null) return 0;
        Color c;
        try { c = lms[i].lightmapColor.GetPixelBilinear(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f)); }
        catch { return 0; }
        r = c.r; g = c.g; b = c.b;
        return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }

    static void FlushDiag(string name, StringBuilder sb)
    {
        File.WriteAllText(@"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_" + name + ".txt", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] " + name + " written");
    }

    // 逐三角形导出窗区三个网格（世界坐标），用于分析共面重叠（z-fight）
    [MenuItem("Tools/Art/BSL2/22 Diag Window Tris Export")]
    public static void ExportWindowTris()
    {
        var sb = new StringBuilder();
        string[] objs = {
            "Lab_BSL2_Model/Visual/Shell/Shell_Walls",
            "Lab_BSL2_Model/Visual/Shell/Shell_Window_Frame",
            "Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass",
        };
        foreach (var p in objs)
        {
            var go = GameObject.Find(p);
            if (go == null) { sb.AppendLine("NOT FOUND " + p); continue; }
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var tr = go.transform;
            var verts = mesh.vertices;
            sb.AppendLine("#OBJ " + p);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetTriangles(s);
                for (int k = 0; k < idx.Length; k += 3)
                {
                    Vector3 a = tr.TransformPoint(verts[idx[k]]);
                    Vector3 b = tr.TransformPoint(verts[idx[k + 1]]);
                    Vector3 c = tr.TransformPoint(verts[idx[k + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (cen.x < -4.6f || cen.x > 1.1f || cen.y < 0.7f || cen.y > 2.4f || cen.z < 3.6f || cen.z > 4.4f) continue;
                    sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "T {0:0.####} {1:0.####} {2:0.####} | {3:0.####} {4:0.####} {5:0.####} | {6:0.####} {7:0.####} {8:0.####}",
                        a.x, a.y, a.z, b.x, b.y, b.z, c.x, c.y, c.z));
                }
            }
        }
        const string P2 = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_window_tris.txt";
        File.WriteAllText(P2, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Bsl2GeoDiag] window tris written");
    }
}
