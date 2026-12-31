using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply453
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply453.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam453");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.01f; c.farClipPlane = 80f;
        c.allowHDR = true; c.allowMSAA = true;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1000, 700, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1000, 700, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1000, 700), 0, 0); tex.Apply();
        RenderTexture.active = null; c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static Material MakeOpaque(string name, Color bc, Color em, float sm)
    {
        var path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.name = name;
        m.SetColor("_BaseColor", bc);
        m.SetColor("_EmissionColor", em);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", sm);
        EditorUtility.SetDirty(m);
        return m;
    }

    // 生成略带起伏的浅米色酵母粉层圆盘（局部坐标，瓶轴为 +Z）
    static Mesh MakeYeastLayer(float radius, float zBase, float thickness)
    {
        const int seg = 40;
        const int rings = 5;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        // 顶面中心
        verts.Add(new Vector3(0f, 0f, zBase + thickness + 0.00015f));
        norms.Add(Vector3.forward); uvs.Add(new Vector2(0.5f, 0.5f));
        float Wave(float x, float y) => 0.00018f * Mathf.Sin(x * 260f + 0.4f) * Mathf.Cos(y * 230f - 0.3f)
                                     + 0.00010f * Mathf.Sin((x + y) * 410f);
        for (int r = 1; r <= rings; r++)
        {
            float rr = radius * r / rings;
            for (int s = 0; s < seg; s++)
            {
                float a = 2f * Mathf.PI * s / seg;
                float x = rr * Mathf.Cos(a), y = rr * Mathf.Sin(a);
                float edgeFall = r == rings ? 0.3f : 1f;
                verts.Add(new Vector3(x, y, zBase + thickness + Wave(x, y) * edgeFall));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(0.5f + x / (2f * radius), 0.5f + y / (2f * radius)));
            }
        }
        // 中心扇形
        for (int s = 0; s < seg; s++)
        {
            tris.Add(0); tris.Add(1 + s); tris.Add(1 + (s + 1) % seg);
        }
        // 环形
        for (int r = 1; r < rings; r++)
        {
            int b0 = 1 + (r - 1) * seg, b1 = 1 + r * seg;
            for (int s = 0; s < seg; s++)
            {
                int s1 = (s + 1) % seg;
                tris.Add(b0 + s); tris.Add(b1 + s); tris.Add(b1 + s1);
                tris.Add(b0 + s); tris.Add(b1 + s1); tris.Add(b0 + s1);
            }
        }
        // 侧壁（薄边）
        int topStart = 1 + (rings - 1) * seg, botStart = verts.Count;
        for (int s = 0; s < seg; s++)
        {
            float a = 2f * Mathf.PI * s / seg;
            float x = radius * Mathf.Cos(a), y = radius * Mathf.Sin(a);
            verts.Add(new Vector3(x, y, zBase));
            norms.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            uvs.Add(new Vector2(s / (float)seg, 0f));
        }
        for (int s = 0; s < seg; s++)
        {
            int s1 = (s + 1) % seg;
            tris.Add(topStart + s); tris.Add(botStart + s); tris.Add(botStart + s1);
            tris.Add(topStart + s); tris.Add(botStart + s1); tris.Add(topStart + s1);
        }
        var m = new Mesh();
        m.name = "M_E50_FlyFood_YeastLayer";
        m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    [MenuItem("Tools/Art/BSL2/453 Fly Food Cornmeal Agar")]
    static void Run()
    {
        sb.Length = 0;
        L("== 453 " + DateTime.Now.ToString("s"));
        try
        {
            var med = GameObject.Find("Group_培养基配制台/原料瓶/E50_Medium");
            if (med == null) { L("MISSING E50_Medium"); return; }
            var mf = med.GetComponent<MeshFilter>();
            var r = med.GetComponent<MeshRenderer>();
            var src = mf.sharedMesh;
            var verts = src.vertices;
            // 压缩为瓶底 2.7cm 厚（果蝇标准配方 2~3cm）
            float zMin = 1e9f, zMax = -1e9f;
            foreach (var v in verts) { zMin = Mathf.Min(zMin, v.z); zMax = Mathf.Max(zMax, v.z); }
            float targetTop = zMin + 0.0272f;
            float scale = (targetTop - zMin) / (zMax - zMin);
            var nv = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                nv[i] = new Vector3(verts[i].x, verts[i].y, zMin + (verts[i].z - zMin) * scale);
            var m = new Mesh();
            m.name = "M_E50_FlyFoodCornmeal";
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(nv); m.SetNormals(src.normals); m.SetTangents(src.tangents);
            m.SetUVs(0, src.uv); m.SetUVs(1, src.uv2);
            m.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++) m.SetTriangles(src.GetTriangles(s), s);
            m.RecalculateBounds();
            var meshPath = GEN + "/M_E50_FlyFoodCornmeal.asset";
            var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (oldMesh != null) AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(m, meshPath);
            mf.sharedMesh = m;
            L("GEL mesh " + meshPath + " z=" + zMin.ToString("F4") + ".." + targetTop.ToString("F4") + " scale=" + scale.ToString("F4"));

            // 玉米琼脂凝胶：黄褐不透明膏体（HiMedia M224: yellowish brown opaque gel）
            var gel = MakeOpaque("M_E50_CornmealGel",
                new Color(0.50f, 0.33f, 0.16f, 1f),
                new Color(0.075f, 0.048f, 0.022f, 1f), 0.34f);
            r.sharedMaterials = new[] { gel };
            EditorUtility.SetDirty(r);
            L("GEL mat " + gel.name + " bc=" + gel.GetColor("_BaseColor").ToString("F3"));

            // 表面浅米色酵母层
            var oldYeast = med.transform.Find("E50_FlyFood_YeastLayer");
            if (oldYeast != null) UnityEngine.Object.DestroyImmediate(oldYeast.gameObject);
            var ygo = new GameObject("E50_FlyFood_YeastLayer");
            ygo.transform.SetParent(med.transform, false);
            var ymf = ygo.AddComponent<MeshFilter>();
            var ymesh = MakeYeastLayer(0.0386f, targetTop - 0.0004f, 0.0005f);
            var ymeshPath = GEN + "/M_E50_FlyFood_YeastLayer.asset";
            var oldYm = AssetDatabase.LoadAssetAtPath<Mesh>(ymeshPath);
            if (oldYm != null) AssetDatabase.DeleteAsset(ymeshPath);
            AssetDatabase.CreateAsset(ymesh, ymeshPath);
            ymf.sharedMesh = ymesh;
            var yr = ygo.AddComponent<MeshRenderer>();
            var yeast = MakeOpaque("M_E50_YeastLayer",
                new Color(0.83f, 0.76f, 0.60f, 1f),
                new Color(0.12f, 0.105f, 0.08f, 1f), 0.10f);
            yr.sharedMaterials = new[] { yeast };
            L("YEAST " + ymesh.name + " verts=" + ymesh.vertexCount + " mat=" + yeast.name);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Selection.activeObject = null;
            var wp = med.transform.position;
            Shot("flyfood_453_after", wp + new Vector3(0.20f, 0.12f, -0.25f), wp + new Vector3(0f, 0.02f, 0f), 28f);
            Shot("flyfood_453_close", wp + new Vector3(0.16f, 0.09f, -0.20f), wp + new Vector3(0f, -0.02f, 0f), 24f);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[453] done -> " + LOG);
    }
}
