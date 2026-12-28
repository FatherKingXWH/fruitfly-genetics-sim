using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 修复墙面大窗（Shell_Window_Glass）叠面闪烁：
// 原因：原玻璃是两层 8mm 厚盒子，其 ±z 面与 Shell_Window_Frame 横梁/竖框的 z=3.958 / 4.042 面完全共面，
//       其四条侧边面又与 Shell_Walls 窗洞侧壁（y=1 / y=2.1 / x≈0.65 / x≈-4.15）共面 → z-fighting。
// 处理：保留原对象（仅禁用 MeshRenderer，碰撞体仍在），新增 Sheet 子物体：一张位于 z=3.998（双层玻璃中面）的
//       单面四边形，覆盖窗洞净空并略伸入窗框内侧 5mm（被窗框遮挡），无厚边 → 不存在任何共面重叠。
public static class Bsl2WindowFix
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_windowfix_log.txt";
    const string MESH_ASSET = "Assets/Scene/Test/Generated/BSL2_WindowGlassQuad.asset";
    const string NEW_NAME = "Shell_Window_Glass_Clean";

    [MenuItem("Tools/Art/BSL2/30 Fix Window Glass Flicker (Single Quad)")]
    public static void Fix()
    {
        var sb = new StringBuilder();
        try
        {
            var old = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass");
            if (old == null) { sb.AppendLine("NOT FOUND Shell_Window_Glass"); Flush(sb); return; }
            var oldMr = old.GetComponent<MeshRenderer>();
            if (oldMr == null) { sb.AppendLine("no MeshRenderer on old"); Flush(sb); return; }
            Material glass = oldMr.sharedMaterial;
            var shell = old.transform.parent;

            var prev = GameObject.Find("Lab_BSL2_Model/Visual/Shell/" + NEW_NAME);
            if (prev != null) UnityEngine.Object.DestroyImmediate(prev);

            var go = new GameObject(NEW_NAME);
            go.layer = old.layer;
            go.transform.SetParent(shell, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            // 4 片单面四边形（模拟原双层玻璃的 4 层透明叠加，色调与原版一致），
            // 平面取 z=3.951/3.957/4.043/4.049 —— 避开墙内面 3.95、窗框前后面 3.958/4.042 与墙外面 4.05。
            // 尺寸：覆盖窗洞净空并各向窗框内伸 5mm（边缘藏在窗框实体后），无厚度/无边面 → 与墙洞侧壁不共面。
            float x0 = -4.14f, x1 = 0.64f, y0 = 1.01f, y1 = 2.09f;
            float[] zs = { 3.951f, 3.957f, 4.043f, 4.049f };
            var vs = new List<Vector3>();
            var ns = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (float z in zs)
            {
                int b = vs.Count;
                Vector3[] w = {
                    new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z)
                };
                Vector3 n = (Mathf.Abs(z - 3.957f) < 1e-4f || Mathf.Abs(z - 4.049f) < 1e-4f) ? Vector3.forward : Vector3.back; // 成对正反法线，复现原双层盒体内外两面各自的环境光
                for (int i = 0; i < 4; i++) { vs.Add(go.transform.InverseTransformPoint(w[i])); ns.Add(n); }
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            var mesh = new Mesh();
            mesh.name = "BSL2_WindowGlassQuad";
            mesh.SetVertices(vs);
            mesh.SetNormals(ns);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            Directory.CreateDirectory("Assets/Scene/Test/Generated");
            AssetDatabase.CreateAsset(mesh, MESH_ASSET);
            AssetDatabase.SaveAssets();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MESH_ASSET);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glass;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;

            oldMr.enabled = false;
            EditorUtility.SetDirty(oldMr);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene);
            sb.AppendLine("old renderer disabled: " + old.name + " | new: " + NEW_NAME + " mesh=" + MESH_ASSET + " mat=" + glass.name + " saved=" + ok);
            sb.AppendLine("world quads: x[" + x0 + "," + x1 + "] y[" + y0 + "," + y1 + "] z=3.951/3.957/4.043/4.049");
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); }
        Flush(sb);
    }

    [MenuItem("Tools/Art/BSL2/31 Rollback Window Glass Flicker Fix")]
    public static void Rollback()
    {
        var sb = new StringBuilder();
        try
        {
            var old = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass");
            if (old != null)
            {
                var mr = old.GetComponent<MeshRenderer>();
                if (mr != null) { mr.enabled = true; EditorUtility.SetDirty(mr); }
            }
            var nw = GameObject.Find("Lab_BSL2_Model/Visual/Shell/" + NEW_NAME);
            if (nw != null) UnityEngine.Object.DestroyImmediate(nw);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene);
            sb.AppendLine("rollback done saved=" + ok);
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); }
        Flush(sb);
    }

    static void Flush(StringBuilder sb) { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }
}
