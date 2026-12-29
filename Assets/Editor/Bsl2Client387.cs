using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Client387
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client387.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/client_20261229";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }
    static string GetPath(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static Bounds UnionBounds(Transform t)
    {
        Bounds b = new Bounds(); bool init = false;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            if (r.gameObject.activeInHierarchy) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
        return b;
    }

    static void FitBounds(Transform t, Vector3 target)
    {
        t.localScale = Vector3.one;
        var b = UnionBounds(t);
        if (b.size.x < 1e-6f || b.size.y < 1e-6f || b.size.z < 1e-6f) return;
        var s = t.localScale;
        s.x *= target.x / b.size.x; s.y *= target.y / b.size.y; s.z *= target.z / b.size.z;
        t.localScale = s;
    }

    static void PlaceAt(Transform t, Vector3 bottomCenter)
    {
        var b = UnionBounds(t);
        t.position += new Vector3(bottomCenter.x - b.center.x, bottomCenter.y - b.min.y, bottomCenter.z - b.center.z);
    }

    static Material MakeLit(string path, Color col, float metal, float smooth)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Obs_TweezersSteel.mat");
            if (src == null) src = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_G01_SpatulaMatteSteel.mat");
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void PrepRenderer(Renderer r, Material m)
    {
        r.sharedMaterials = new Material[] { m };
        r.lightmapIndex = -1;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        var col = r.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localRotation = localRot;
        PrepRenderer(go.GetComponent<Renderer>(), mat);
        return go;
    }

    // 按客户简模线稿做果蝇：椭圆躯干 + 双翅 + 六足 + 触角
    static void BuildOneFly(string name, Transform parent, Vector3 worldPos, Vector3 euler, Material mBody, Material mWing, Material mLeg)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = worldPos;
        root.transform.rotation = Quaternion.Euler(euler);
        // 躯干（沿本地 X 轴，头在 +X）约 11mm，按客户线稿放大到可辨识尺寸
        Prim(PrimitiveType.Sphere, "Body", root.transform, new Vector3(-0.0010f, 0f, 0f), new Vector3(0.0110f, 0.0034f, 0.0048f), Quaternion.identity, mBody);
        Prim(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0.0054f, 0.0005f, 0f), new Vector3(0.0034f, 0.0030f, 0.0034f), Quaternion.identity, mBody);
        // 双翅：向后外展的浅灰薄片（线稿的对称翅）
        Prim(PrimitiveType.Sphere, "Wing_L", root.transform, new Vector3(-0.0028f, 0.0022f, 0.0045f), new Vector3(0.0092f, 0.0006f, 0.0046f), Quaternion.Euler(16f, -14f, 6f), mWing);
        Prim(PrimitiveType.Sphere, "Wing_R", root.transform, new Vector3(-0.0028f, 0.0022f, -0.0045f), new Vector3(0.0092f, 0.0006f, 0.0046f), Quaternion.Euler(-16f, 14f, 6f), mWing);
        // 六足：深灰细棒，向前/侧/后放射
        float[] legX = { 0.0028f, -0.0010f, -0.0044f };
        float[] legRotZ = { 32f, 6f, -30f };
        for (int i = 0; i < 3; i++)
        {
            Prim(PrimitiveType.Cylinder, "Leg_L" + i, root.transform,
                new Vector3(legX[i] - 0.0010f, -0.0016f, 0.0052f), new Vector3(0.00046f, 0.0056f, 0.00046f),
                Quaternion.Euler(0f, 0f, legRotZ[i]) * Quaternion.Euler(52f, 0f, 0f), mLeg);
            Prim(PrimitiveType.Cylinder, "Leg_R" + i, root.transform,
                new Vector3(legX[i] - 0.0010f, -0.0016f, -0.0052f), new Vector3(0.00046f, 0.0056f, 0.00046f),
                Quaternion.Euler(0f, 0f, legRotZ[i]) * Quaternion.Euler(-52f, 0f, 0f), mLeg);
        }
        // 触角
        Prim(PrimitiveType.Cylinder, "Antenna_L", root.transform, new Vector3(0.0082f, 0.0012f, 0.0012f), new Vector3(0.00034f, 0.0026f, 0.00034f), Quaternion.Euler(0f, 0f, -42f), mLeg);
        Prim(PrimitiveType.Cylinder, "Antenna_R", root.transform, new Vector3(0.0082f, 0.0012f, -0.0012f), new Vector3(0.00034f, 0.0026f, 0.00034f), Quaternion.Euler(0f, 0f, -42f), mLeg);
        L("  " + name + " c=" + UnionBounds(root.transform).center.ToString("F4") + " s=" + UnionBounds(root.transform).size.ToString("F4"));
    }

    static void BuildDropperStand(Transform grp, Vector3 bottomCenter, Material steel)
    {
        var old = grp.Find("Obs_DropperStand");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Obs_DropperStand");
        root.transform.SetParent(grp, false);
        // 圆形配重底座 + 立柱 + 横臂 + 环形夹口（与镊子架同材质）
        Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.062f, 0.008f, 0.062f), Quaternion.identity, steel);
        Prim(PrimitiveType.Cylinder, "Rod", root.transform, new Vector3(-0.024f, 0.086f, 0f), new Vector3(0.005f, 0.168f, 0.005f), Quaternion.identity, steel);
        Prim(PrimitiveType.Cube, "Arm", root.transform, new Vector3(-0.012f, 0.142f, 0f), new Vector3(0.030f, 0.004f, 0.005f), Quaternion.identity, steel);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            Prim(PrimitiveType.Cube, "Ring_" + i, root.transform,
                new Vector3(Mathf.Cos(a) * 0.010f, 0.142f, Mathf.Sin(a) * 0.010f),
                new Vector3(0.006f, 0.003f, 0.003f),
                Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), steel);
        }
        var b = UnionBounds(root.transform);
        root.transform.position += new Vector3(bottomCenter.x - b.center.x, bottomCenter.y - b.min.y, bottomCenter.z - b.center.z);
        L("  DropperStand c=" + UnionBounds(root.transform).center.ToString("F4") + " s=" + UnionBounds(root.transform).size.ToString("F4"));
    }

    static void BuildTweezerStand(Transform grp, Vector3 bottomCenter, Material steel)
    {
        var old = grp.Find("Obs_TweezersStand");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Obs_TweezersStand");
        root.transform.SetParent(grp, false);
        // 底座：4.2cm × 0.7cm × 11cm
        Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.0035f, 0f), new Vector3(0.042f, 0.007f, 0.110f), Quaternion.identity, steel);
        // 两根支架立柱 + V 型托槽（沿 Z 放置，V 口向上）
        foreach (float z in new[] { -0.032f, 0.032f })
        {
            Prim(PrimitiveType.Cube, "Post_" + z.ToString("F2"), root.transform, new Vector3(0f, 0.018f, z), new Vector3(0.007f, 0.028f, 0.006f), Quaternion.identity, steel);
            Prim(PrimitiveType.Cube, "V_L_" + z.ToString("F2"), root.transform, new Vector3(-0.008f, 0.029f, z), new Vector3(0.018f, 0.004f, 0.006f), Quaternion.Euler(0f, 0f, 26f), steel);
            Prim(PrimitiveType.Cube, "V_R_" + z.ToString("F2"), root.transform, new Vector3(0.008f, 0.029f, z), new Vector3(0.018f, 0.004f, 0.006f), Quaternion.Euler(0f, 0f, -26f), steel);
        }
        var b = UnionBounds(root.transform);
        root.transform.position += new Vector3(bottomCenter.x - b.center.x, bottomCenter.y - b.min.y, bottomCenter.z - b.center.z);
        L("  TweezersStand c=" + UnionBounds(root.transform).center.ToString("F4") + " s=" + UnionBounds(root.transform).size.ToString("F4"));
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam387");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
            cam.allowHDR = true; cam.allowMSAA = true;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt; cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        L("  SHOT " + name);
    }

    // 389 恢复用户手调的滴管 1:1 姿态（此后 387 只读滴管，不再改体积/姿态/材质）
    [MenuItem("Tools/Art/BSL2/389 Restore Dropper 1to1")]
    static void RestoreDropper()
    {
        var grp = GameObject.Find("Group_观察台").transform;
        var drop = grp.Find("Obs_Dropper");
        if (drop == null) { Debug.Log("[389] dropper missing"); return; }
        // Group_观察台 自身有 (2.78,-1.16,8.78) 平移，必须设世界坐标
        drop.position = new Vector3(-5.9250f, 1.0868f, -0.7062f);
        drop.eulerAngles = new Vector3(270f, 22f, 0f);
        drop.localScale = Vector3.one;
        var b = UnionBounds(drop.transform);
        Debug.Log("[389] restored dropper scale=1 pos=" + drop.position.ToString("F4") + " bounds=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4"));
    }

    [MenuItem("Tools/Art/BSL2/387 Build Anesthesia Station Props")]
    static void Build()
    {
        sb.Length = 0;
        L("== 387 build anesthesia props " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台").transform;
            // 绝对不碰 Obs_AnesthesiaBottle、Obs_CottonPlug，也不改 Obs_Dropper 体积/姿态/材质
            RestoreDropper();
            var bottle = grp.transform.Find("Obs_AnesthesiaBottle");
            var medium = bottle.transform.Find("Bottle_Medium").GetComponent<MeshRenderer>();
            L("  bottle medium top=" + medium.bounds.max.y.ToString("F4") + " center=" + medium.bounds.center.ToString("F4"));

            var mBody = MakeLit(GEN + "/M_Obs_FlyBody.mat", new Color(0.085f, 0.065f, 0.055f, 1f), 0f, 0.32f);
            var mLeg = MakeLit(GEN + "/M_Obs_FlyLeg.mat", new Color(0.055f, 0.045f, 0.042f, 1f), 0f, 0.20f);
            var mWing = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Obs_PlateClear.mat");
            if (mWing != null)
            {
                var w = new Material(mWing);
                w.name = "M_Obs_FlyWing";
                string wp = GEN + "/M_Obs_FlyWing.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(wp) != null) AssetDatabase.DeleteAsset(wp);
                AssetDatabase.CreateAsset(w, wp);
                mWing = w;
                if (mWing.HasProperty("_Tint")) mWing.SetColor("_Tint", new Color(0.92f, 0.94f, 0.97f, 0.72f));
                if (mWing.HasProperty("_EdgeOpacity")) mWing.SetFloat("_EdgeOpacity", 0.60f);
                EditorUtility.SetDirty(mWing);
            }
            var mSteel = MakeLit(GEN + "/M_Obs_StandSteel.mat", new Color(0.76f, 0.79f, 0.82f, 1f), 0.72f, 0.38f);
            var mTweez = MakeLit(GEN + "/M_Obs_TweezersSteel.mat", new Color(0.93f, 0.95f, 0.97f, 1f), 0.42f, 0.50f);

            // 1) 清理写实果蝇，换成客户简模版 ×4
            foreach (var n in new[] { "Obs_SimpleFlies", "Obs_Flies", "Obs_Fly_2", "Obs_Fly_3" })
            {
                var old = grp.transform.Find(n);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            var fliesRoot = new GameObject("Obs_SimpleFlies");
            fliesRoot.transform.SetParent(grp, false);
            var bc = medium.bounds.center;
            float top = medium.bounds.max.y;
            // 2 只贴在瓶壁中段（对应线稿左右两只），2 只躺在培养基上（对应线稿下中一只 + 补 1 只）
            BuildOneFly("Obs_SimpleFly_1", fliesRoot.transform, new Vector3(bc.x + 0.055f, top + 0.045f, bc.z - 0.038f), new Vector3(12f, 155f, 18f), mBody, mWing, mLeg);
            BuildOneFly("Obs_SimpleFly_2", fliesRoot.transform, new Vector3(bc.x + 0.055f, top + 0.062f, bc.z + 0.036f), new Vector3(-10f, 25f, -16f), mBody, mWing, mLeg);
            BuildOneFly("Obs_SimpleFly_3", fliesRoot.transform, new Vector3(bc.x + 0.018f, top + 0.0012f, bc.z + 0.020f), new Vector3(0f, 35f, 0f), mBody, mWing, mLeg);
            BuildOneFly("Obs_SimpleFly_4", fliesRoot.transform, new Vector3(bc.x - 0.022f, top + 0.0012f, bc.z - 0.028f), new Vector3(0f, 205f, 0f), mBody, mWing, mLeg);

            // 2) 滴管架：只围着用户 1:1 滴管的现有位置做底座+立柱+环形夹口，滴管本体完全不动
            var drop = grp.Find("Obs_Dropper");
            var db = UnionBounds(drop.transform);
            L("  drop(untouched) pos=" + drop.position.ToString("F4") + " scale=" + drop.localScale.ToString("F4") + " c=" + db.center.ToString("F4") + " s=" + db.size.ToString("F4"));
            Vector3 standPos = new Vector3(db.center.x, 0.9005f, db.center.z);
            BuildDropperStand(grp, standPos, mSteel);

            // 3) 镊子 + 镊子架：置于载物皿右侧空位
            Vector3 tweePos = new Vector3(-5.950f, 0.9005f, 0.320f);
            BuildTweezerStand(grp, tweePos, mSteel);
            var twee = grp.transform.Find("Obs_Tweezers");
            if (twee != null)
            {
                foreach (var r in twee.GetComponentsInChildren<MeshRenderer>(true)) PrepRenderer(r, mTweez);
                twee.localRotation = Quaternion.identity;
                FitBounds(twee.transform, new Vector3(0.011f, 0.010f, 0.132f));
                var tb = UnionBounds(twee.transform);
                twee.transform.position += new Vector3(tweePos.x - tb.center.x, 0.930f - tb.min.y, tweePos.z - tb.center.z);
                L("  tweezers c=" + UnionBounds(twee.transform).center.ToString("F4") + " s=" + UnionBounds(twee.transform).size.ToString("F4"));
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("station_obs", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f, 1600, 1000);
            Shot("station_close", new Vector3(-5.15f, 1.20f, -1.25f), new Vector3(-5.95f, 0.98f, -0.65f), 36f, 1600, 1000);
            Shot("station_twee", new Vector3(-5.25f, 1.18f, 0.05f), new Vector3(-5.95f, 0.93f, 0.32f), 34f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[387] done -> " + LOG);
    }

    // 388 灭火器墙面对比（隐藏 vs 显示）
    [MenuItem("Tools/Art/BSL2/392 Clean Duplicate Extinguishers")]
    static void CleanExt()
    {
        sb.Length = 0;
        L("== 392 clean duplicate extinguishers " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go.name.EndsWith("_FireExtinguisher")) continue;
                var mf = go.GetComponent<MeshFilter>();
                var mr = go.GetComponent<MeshRenderer>();
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                L("  " + GetPath(go.transform) + " mesh=" + (mf == null || mf.sharedMesh == null ? "null" : mf.sharedMesh.name) + " tris=" + tris + " active=" + go.activeSelf);
                if (tris < 100) UnityEngine.Object.DestroyImmediate(go);
            }
            // 同名重复时只保留三角形数正确的一份
            foreach (var nm in new[] { "Lab_FireExtinguisher", "Corridor_FireExtinguisher" })
            {
                var list = new List<GameObject>();
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (go.name == nm) list.Add(go);
                for (int i = 1; i < list.Count; i++) { L("  DUP destroy " + nm); UnityEngine.Object.DestroyImmediate(list[i]); }
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[392] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/388 Extinguisher Wall Verify")]
    static void ExtVerify()
    {
        sb.Length = 0;
        L("== 388 extinguisher wall verify " + DateTime.Now.ToString("s"));
        try
        {
            GameObject ext = null;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == "Lab_FireExtinguisher") { ext = go; break; }
            if (ext == null) { L("MISSING ext"); return; }
            ext.SetActive(true);
            var b = ext.GetComponent<MeshRenderer>().bounds;
            L("  ext bounds c=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4"));
            Vector3 cam = new Vector3(-3.20f, 1.50f, -0.60f);
            Vector3 look = new Vector3(-4.60f, 1.55f, -3.53f);
            Shot("extwall_shown", cam, look, 55f, 1600, 1000);
            ext.SetActive(false);
            Shot("extwall_hidden", cam, look, 55f, 1600, 1000);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("  left hidden");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[388] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/391 Clock Wall Verify")]
    static void ClockVerify()
    {
        sb.Length = 0;
        L("== 391 clock wall verify " + DateTime.Now.ToString("s"));
        try
        {
            Shot("clock_wall", new Vector3(-3.20f, 1.50f, -0.60f), new Vector3(-4.60f, 1.75f, -3.53f), 58f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[391] done -> " + LOG);
    }
}
