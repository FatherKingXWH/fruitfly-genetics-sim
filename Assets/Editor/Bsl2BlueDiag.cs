using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class Bsl2BlueDiag
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_bluediag.txt";
    [MenuItem("Tools/Art/BSL2/999 Blue Area Diagnose")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== blue diag " + DateTime.Now.ToString("s"));
        try
        {
            int ndCount = 0;
            foreach (var uo in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                if (uo != null && uo.GetType().Name == "NavMeshData")
                {
                    ndCount++;
                    sb.AppendLine("  NavMeshData " + uo.name + " instanceID=" + uo.GetInstanceID());
                }
            }
            sb.AppendLine("NavMeshData count=" + ndCount);
            var tri = NavMesh.CalculateTriangulation();
            sb.AppendLine("NavMesh triangulation verts=" + tri.vertices.Length + " indices=" + tri.indices.Length);
            if (tri.vertices.Length > 0)
            {
                var nb = new Bounds(tri.vertices[0], Vector3.zero);
                foreach (var v in tri.vertices) nb.Encapsulate(v);
                sb.AppendLine("  NavMesh bounds c=" + nb.center.ToString("F3") + " s=" + nb.size.ToString("F3"));
            }
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name.IndexOf("overlay", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    go.name.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    go.name.IndexOf("airflow", StringComparison.OrdinalIgnoreCase) >= 0)
                    sb.AppendLine("  OVERLAY " + go.name + " active=" + go.activeInHierarchy);

            int n = 0;
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
            {
                if (r.gameObject.scene.name != "Lab_BSL2") continue;
                var b = r.bounds;
                if (b.size.x > 3f || b.size.y > 3f || b.size.z > 3f)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        Color c = Color.white;
                        if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                        else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
                        if (c.b > c.r * 1.4f && c.b > c.g * 1.2f)
                        {
                            n++;
                            if (n <= 30) sb.AppendLine("  BLUE BIG " + r.name + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F2") + " mat=" + m.name + " col=" + c.ToString("F2"));
                        }
                    }
                }
            }
            sb.AppendLine("blue big count=" + n);

            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name.IndexOf("nav", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    go.name.IndexOf("probe", StringComparison.OrdinalIgnoreCase) >= 0)
                    sb.AppendLine("  NAMED " + go.name + " active=" + go.activeSelf);
            }
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[999] blue diag -> " + LOG);
    }
}
