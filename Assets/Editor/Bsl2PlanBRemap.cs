using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Plan B 修正：旧 FBX 导入时 generateSecondaryUV=1，Unity 重算了 uv2 覆盖了原版光图 UV → LM 采样错乱。
// 这里换成 PlanB/Models 下 generateSecondaryUV=0 的副本 FBX，按网格名把 PlanB 场景的 MeshFilter 重新挂上原始 UV2 网格。
public static class Bsl2PlanBRemap
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2_PlanB.unity";
    const string NEWFBX = "Assets/Scene/Test/PlanB/Models/BSL2_Lab_100m2_uv2.fbx";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_planb_remap_log.txt";

    [MenuItem("Tools/Art/PlanB/4 Remap Meshes (original UV2)")]
    public static void Remap()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            var all = AssetDatabase.LoadAllAssetsAtPath(NEWFBX);
            var map = new Dictionary<string, Mesh>();
            int uvsOk = 0;
            foreach (var o in all)
            {
                var m = o as Mesh;
                if (m == null) continue;
                if (!map.ContainsKey(m.name)) map[m.name] = m;
                var uv2 = m.uv2;
                if (uv2 != null && uv2.Length > 0)
                {
                    float mn = 9f, mx = -9f;
                    for (int i = 0; i < uv2.Length; i += Mathf.Max(1, uv2.Length / 200)) { mn = Mathf.Min(mn, uv2[i].x); mx = Mathf.Max(mx, uv2[i].x); }
                    if (mx > 0.001f || mn < -0.001f) uvsOk++;
                }
            }
            sb.AppendLine("new fbx meshes=" + map.Count + " withNonZeroUV2=" + uvsOk);
            if (map.Count == 0) { Flush(sb); return; }

            int hit = 0, miss = 0; var missNames = new HashSet<string>();
            foreach (var mf in Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (map.TryGetValue(mf.sharedMesh.name, out var nm)) { mf.sharedMesh = nm; hit++; }
                else { miss++; if (missNames.Count < 12) missNames.Add(mf.sharedMesh.name); }
            }
            sb.AppendLine("remapped hit=" + hit + " miss=" + miss + " missNames=" + string.Join(",", missNames));

            // 核查：Shell_Walls 的 uv2 是否分布在整个图集
            var sw = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Walls");
            if (sw != null)
            {
                var m2 = sw.GetComponent<MeshFilter>().sharedMesh; var uv = m2.uv2;
                float x0 = 9, x1 = -9, y0 = 9, y1 = -9;
                for (int i = 0; i < uv.Length; i++) { x0 = Mathf.Min(x0, uv[i].x); x1 = Mathf.Max(x1, uv[i].x); y0 = Mathf.Min(y0, uv[i].y); y1 = Mathf.Max(y1, uv[i].y); }
                sb.AppendLine("Shell_Walls uv2 range x[" + x0.ToString("0.###") + "," + x1.ToString("0.###") + "] y[" + y0.ToString("0.###") + "," + y1.ToString("0.###") + "]");
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
        Flush(sb);
    }
    static void Flush(StringBuilder sb) { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }
}
