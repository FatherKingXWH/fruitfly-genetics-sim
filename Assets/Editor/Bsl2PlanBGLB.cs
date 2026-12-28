using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2PlanBGLB
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2_PlanB.unity";
    const string GLB = "Assets/Scene/Test/PlanB/Models/BSL2_Lab_100m2.glb";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_planb_glb_log.txt";
    [MenuItem("Tools/Art/PlanB/5 Remap Meshes from GLB (original UV1)")]
    public static void RemapGLB()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            var all = AssetDatabase.LoadAllAssetsAtPath(GLB);
            sb.AppendLine("glb sub-assets=" + all.Length);
            var nodeMap = new Dictionary<string, Mesh>();
            var meshNameMap = new Dictionary<string, Mesh>();
            int withUV2 = 0, tot = 0;
            foreach (var o in all)
            {
                var go = o as GameObject;
                if (go != null)
                {
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var m = mf.sharedMesh;
                        if (m == null) continue;
                        if (!nodeMap.ContainsKey(mf.gameObject.name)) nodeMap[mf.gameObject.name] = m;
                    }
                }
                var mesh = o as Mesh;
                if (mesh != null)
                {
                    tot++;
                    if (mesh.uv2 != null && mesh.uv2.Length > 0) withUV2++;
                    if (!meshNameMap.ContainsKey(mesh.name)) meshNameMap[mesh.name] = mesh;
                }
            }
            sb.AppendLine("glb meshes=" + tot + " withUV2=" + withUV2 + " nodeMap=" + nodeMap.Count + " meshNameMap=" + meshNameMap.Count);
            int hit = 0, miss = 0; var missNames = new HashSet<string>();
            foreach (var mf in Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh nm = null;
                if (!nodeMap.TryGetValue(mf.gameObject.name, out nm) && !meshNameMap.TryGetValue(mf.sharedMesh.name, out nm))
                { miss++; if (missNames.Count < 15) missNames.Add(mf.gameObject.name + "|" + mf.sharedMesh.name); continue; }
                if (mf.sharedMesh != nm) { mf.sharedMesh = nm; hit++; }
            }
            sb.AppendLine("remap hit=" + hit + " miss=" + miss + " missNames=" + string.Join(",", missNames));
            var sw = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Walls");
            if (sw != null)
            {
                var m2 = sw.GetComponent<MeshFilter>().sharedMesh; var uv = m2.uv2;
                if (uv == null || uv.Length == 0) sb.AppendLine("Shell_Walls uv2 EMPTY (mesh=" + m2.name + ")");
                else { float x0 = 9, x1 = -9; for (int i = 0; i < uv.Length; i++) { x0 = Mathf.Min(x0, uv[i].x); x1 = Mathf.Max(x1, uv[i].x); } sb.AppendLine("Shell_Walls uv2 x[" + x0.ToString("0.###") + "," + x1.ToString("0.###") + "] n=" + uv.Length); }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
    }

    [MenuItem("Tools/Art/PlanB/6 Revert Meshes to FBX (UV0 already atlas)")]
    public static void RevertFBX()
    {
        var sb = new StringBuilder();
        try
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            var map = new Dictionary<string, Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx"))
            { var m = o as Mesh; if (m != null && !map.ContainsKey(m.name)) map[m.name] = m; }
            int hit = 0, miss = 0;
            foreach (var mf in Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (map.TryGetValue(mf.sharedMesh.name, out var nm)) { mf.sharedMesh = nm; hit++; } else miss++;
            }
            sb.AppendLine("fbx meshes=" + map.Count + " revert hit=" + hit + " miss=" + miss);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
    }
}
