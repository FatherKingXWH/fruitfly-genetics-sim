using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client395
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client395.txt";
    const string GEN = "Assets/Scene/Test/Generated";
    const string SHOTDIR = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/client_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 52f)
    {
        Directory.CreateDirectory(SHOTDIR);
        var go = new GameObject("_ShotCam");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.02f;
        c.farClipPlane = 100f;
        c.allowHDR = true;
        c.allowMSAA = true;
        go.transform.position = cam;
        go.transform.LookAt(look);
        var rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        c.targetTexture = rt;
        c.Render();
        var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(SHOTDIR, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("  SHOT " + name);
    }

    static Mesh LoadMesh(string name)
    {
        string path = GEN + "/" + name + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }
        return m;
    }

    static float MaxEdge(Mesh m, out int triCount)
    {
        var v = m.vertices;
        float max = 0f;
        int n = 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                n++;
                for (int e = 0; e < 3; e++)
                {
                    float d = Vector3.Distance(v[t[i + e]], v[t[i + (e + 1) % 3]]);
                    if (d > max) max = d;
                }
            }
        }
        triCount = n;
        return max;
    }

    [MenuItem("Tools/Art/BSL2/395 Verify And Repair After Crash")]
    static void Run()
    {
        sb.Length = 0;
        L("== 395 verify " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var nm in new[] { "M_Lab_Extinguisher", "M_Lab_WithoutExtinguisher", "M_Corridor_Extinguisher", "M_Corridor_WithoutExtinguisher" })
            {
                var m = LoadMesh(nm);
                L("ASSET " + nm + " -> " + (m == null ? "NULL" : ("verts=" + m.vertexCount + " sub=" + m.subMeshCount + " idxFmt=" + m.indexFormat)));
            }

            string[][] pairs = new string[][] {
                new string[] { "Lab_BSL2_Model/Visual/Lab/Lab_Fittings", "M_Lab_WithoutExtinguisher" },
                new string[] { "Lab_BSL2_Model/Visual/Lab/Lab_FireExtinguisher", "M_Lab_Extinguisher" },
                new string[] { "Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings", "M_Corridor_WithoutExtinguisher" },
                new string[] { "Lab_BSL2_Model/Visual/Corridor/Corridor_FireExtinguisher", "M_Corridor_Extinguisher" }
            };
            foreach (var pr in pairs)
            {
                var go = GameObject.Find(pr[0]);
                if (go == null) { L("MISSING GO " + pr[0]); continue; }
                var mf = go.GetComponent<MeshFilter>();
                var cur = mf.sharedMesh;
                L(pr[0] + " cur=" + (cur == null ? "NULL" : cur.name) + " active=" + go.activeSelf);
                if (cur == null)
                {
                    var m = LoadMesh(pr[1]);
                    if (m != null)
                    {
                        mf.sharedMesh = m;
                        EditorUtility.SetDirty(mf);
                        var r = go.GetComponent<MeshRenderer>();
                        if (r != null) EditorUtility.SetDirty(r);
                        L("  -> REASSIGNED " + pr[1]);
                    }
                    else L("  -> ASSET NULL " + pr[1]);
                }
                var mm = mf.sharedMesh;
                if (mm != null)
                {
                    int tc;
                    float me = MaxEdge(mm, out tc);
                    L("  mesh " + mm.name + " verts=" + mm.vertexCount + " sub=" + mm.subMeshCount + " tris=" + tc + " maxEdge=" + me.ToString("F3"));
                }
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("recover_main", new Vector3(-4.6f, 1.65f, 2.9f), new Vector3(1.5f, 2.1f, -3.95f), 52f);
            Shot("recover_station", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[395] done");
    }
}
