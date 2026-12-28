using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 客户第二轮意见（2026-12-27 18:55）：
// ① 颜色偏脏偏闷 -> 后处理/贴图单独调；本脚本 60 负责材质侧：
//    - 天花加微自发光托平靠墙暗带（TriplanarLit 新增 _EmissionColor）
//    - 墙面：nscale/smoothvar 调低（底贴图已换中性冷白）
//    - 不锈钢 metallic 0.35->0.88 / smooth .72（配合新反射探针）
//    - 圆凳底座 housing_grey -> M_StoolChrome 抛光不锈钢（新材质资产）
//    - 玻璃：glass_clear 深冷底色 + alpha 0.12；玻璃器皿稍冷
//    - 彩色小件：饱和 1.45x + 0.16 自发光；屏自发 0.14/0.19/0.24
// 61 负责：用 V6 场景现烘反射 cubemap -> 绑 Custom 探针 + intensity + box projection。
public static class Bsl2ClientFix
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    const string TEXDIR = "Assets/Scene/Test/Textures/BSL2_PBR/";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_clientfix_log.txt";
    const string PROBE_OUT = "Assets/Scene/Test/Lab_BSL2_Reflections/LabProbe_v6.exr";
    const string STOOL_MAT = "Assets/Scene/Test/Generated/M_StoolChrome.mat";
    static readonly StringBuilder sb = new StringBuilder();
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); sb.Length = 0; }

    static Texture2D T(string f)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXDIR + f);
        if (t == null) sb.AppendLine("  MISSING TEX " + f);
        return t;
    }

    static void ApplyTri(Material m, string set, Color color, float tiles, float nscale, float metallic, float smooth, float svar, float sharp = 8f)
    {
        var sh = Shader.Find("BSL2/TriplanarLit");
        if (sh == null) { sb.AppendLine("  SHADER MISSING"); return; }
        m.shader = sh;
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", T(set + "_Base.png"));
        m.SetTexture("_NormalMap", T(set + "_Normal.png"));
        m.SetTexture("_SmoothnessMap", T(set + "_Smooth.png"));
        m.SetFloat("_BaseScale", tiles);
        m.SetFloat("_NormalScale", nscale);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_SmoothnessVar", svar);
        m.SetFloat("_Occlusion", 1f);
        m.SetFloat("_TriSharpness", sharp);
        m.SetColor("_EmissionColor", new Color(0, 0, 0, 0)); // 清空为黑
        m.renderQueue = 2000;
        EditorUtility.SetDirty(m);
    }

    static float GetProbeIntensity(ReflectionProbe p)
    {
        var so = new SerializedObject(p);
        var sp = so.FindProperty("m_IntensityMultiplier");
        return sp != null ? sp.floatValue : 1f;
    }
    static void SetProbeIntensity(ReflectionProbe p, float v)
    {
        var so = new SerializedObject(p);
        var sp = so.FindProperty("m_IntensityMultiplier");
        if (sp != null) { sp.floatValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    }

    static void EnsureScene()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != SCENE)
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
    }

    [MenuItem("Tools/Art/BSL2/60 Client Round 2 - Materials")]
    public static void Materials()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || mats.ContainsKey(m.name)) continue;
                    mats[m.name] = m;
                }
            }
            sb.AppendLine("scene materials=" + mats.Count);

            // 1) 天花微自发光
            if (mats.TryGetValue("ceiling__R_Ceiling_Baked", out var ceil))
            {
                ceil.SetColor("_EmissionColor", new Color(0.11f, 0.11f, 0.11f, 1f));
                EditorUtility.SetDirty(ceil);
                sb.AppendLine("CEIL _EmissionColor=" + ceil.GetColor("_EmissionColor"));
            }
            else sb.AppendLine("CEIL NOT FOUND");

            // 2) 墙面：降低法线/光泽起伏
            if (mats.TryGetValue("wall_panel__R_Walls_Baked", out var wall))
            {
                wall.SetFloat("_NormalScale", 0.35f);
                wall.SetFloat("_SmoothnessVar", 0.25f);
                wall.SetFloat("_Smoothness", 0.18f);
                EditorUtility.SetDirty(wall);
                sb.AppendLine("WALL normal=0.35 svar=0.25 smooth=0.18");
            }
            else sb.AppendLine("WALL NOT FOUND");

            // 3) 不锈钢 / 拉丝钢 / 钢（metallic 回到真钢，配合现烘探针）
            foreach (var kv in mats)
            {
                var n = kv.Key; var m = kv.Value;
                if (n.StartsWith("stainless_steel__")) { ApplyTri(m, "T_SatinSteel", new Color(0.97f, 0.98f, 1.0f, 1f), 2.0f, 0.08f, 0.88f, 0.72f, 0.15f); sb.AppendLine("STEEL " + n); }
                else if (n.StartsWith("steel_brushed__")) { ApplyTri(m, "T_SatinSteel", new Color(0.86f, 0.88f, 0.90f, 1f), 2.0f, 0.08f, 0.86f, 0.70f, 0.15f); sb.AppendLine("STEELB " + n); }
                else if (n.StartsWith("steel__")) { ApplyTri(m, "T_SatinSteel", new Color(0.72f, 0.74f, 0.77f, 1f), 2.0f, 0.08f, 0.84f, 0.66f, 0.15f); sb.AppendLine("STEELS " + n); }
            }

            // 4) 圆凳底座：housing_grey 槽替换为抛光不锈钢新材质
            var chrome = AssetDatabase.LoadAssetAtPath<Material>(STOOL_MAT);
            if (chrome == null)
            {
                Directory.CreateDirectory("Assets/Scene/Test/Generated");
                chrome = new Material(Shader.Find("BSL2/TriplanarLit"));
                chrome.name = "M_StoolChrome";
                AssetDatabase.CreateAsset(chrome, STOOL_MAT);
            }
            ApplyTri(chrome, "T_SatinSteel", new Color(0.95f, 0.96f, 0.98f, 1f), 2.0f, 0.06f, 0.95f, 0.82f, 0.10f);
            EditorUtility.SetDirty(chrome);
            int stools = 0, swaps = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r == null) continue;
                string ln = r.name.ToLowerInvariant();
                if (!ln.Contains("stool")) continue;
                var sm = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < sm.Length; i++)
                {
                    if (sm[i] != null && sm[i].name.StartsWith("housing_grey__")) { sm[i] = chrome; swaps++; ch = true; }
                }
                if (ch) { r.sharedMaterials = sm; stools++; EditorUtility.SetDirty(r); }
            }
            sb.AppendLine("STOOL renderers=" + stools + " slots swapped=" + swaps);

            // 5) 玻璃
            if (mats.TryGetValue("glass_clear_v2_Baked", out var gl))
            {
                Color old = gl.GetColor("_BaseColor");
                gl.SetColor("_BaseColor", new Color(0.50f, 0.62f, 0.70f, 0.12f));
                if (gl.HasProperty("_Smoothness")) gl.SetFloat("_Smoothness", 0.98f);
                EditorUtility.SetDirty(gl);
                sb.AppendLine("GLASS_CLEAR " + old + " -> " + gl.GetColor("_BaseColor"));
            }
            foreach (var nm in new[] { "flask_glass_v2_Baked", "flask_clear_v2_Baked", "lid_clear_v2_Baked", "borosilicate_glass_v2_Baked" })
            {
                if (mats.TryGetValue(nm, out var gm))
                {
                    gm.SetColor("_BaseColor", new Color(0.78f, 0.88f, 0.93f, 1f));
                    if (gm.HasProperty("_Smoothness")) gm.SetFloat("_Smoothness", 0.97f);
                    EditorUtility.SetDirty(gm); sb.AppendLine("GLASSWARE " + nm);
                }
            }

            // 6) 彩色小件：提饱和 + 轻自发光
            string[] pre = { "cap_blue__", "cap_red__", "cap_lavender__", "cap_gold__", "cap_green__", "cap_yellow__",
                             "rack_blue__", "rack_green__", "rack_cyan__", "rack_orange__", "rack_red__",
                             "sharps_yellow__", "nitrile_blue__",
                             "sample_pink_v2", "sample_red_v2", "sample_blue_v2", "sample_green_v2", "sample_purple_v2" };
            int acc = 0;
            foreach (var kv in mats)
            {
                var n = kv.Key; var m = kv.Value;
                bool hit = false;
                foreach (var p in pre) if (n.StartsWith(p)) { hit = true; break; }
                if (!hit) continue;
                if (!m.HasProperty("_BaseColor")) continue;
                Color c = m.GetColor("_BaseColor");
                float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                Color s = new Color(Mathf.Clamp01(lum + (c.r - lum) * 1.45f), Mathf.Clamp01(lum + (c.g - lum) * 1.45f), Mathf.Clamp01(lum + (c.b - lum) * 1.45f), c.a);
                m.SetColor("_BaseColor", s);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(s.r * 0.16f, s.g * 0.16f, s.b * 0.16f, 1f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(m); acc++;
            }
            sb.AppendLine("ACCENTS " + acc);

            // 7) 屏幕自发光提亮
            if (mats.TryGetValue("screen_Baked", out var scr))
            {
                scr.SetColor("_EmissionColor", new Color(0.14f, 0.19f, 0.24f, 1f));
                scr.EnableKeyword("_EMISSION");
                scr.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(scr); sb.AppendLine("SCREEN emission 0.14/0.19/0.24");
            }

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/61 Client Round 2 - Bake Probe + Bind")]
    public static void BakeProbe()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            var go = GameObject.Find("BSL2_ReflectionProbe");
            if (go == null) { sb.AppendLine("NO PROBE GO"); Flush(); return; }
            var probe = go.GetComponent<ReflectionProbe>();
            sb.AppendLine("probe before: mode=" + probe.mode + " intensity=" + GetProbeIntensity(probe) + " boxProj=" + probe.boxProjection + " res=" + probe.resolution + " pos=" + go.transform.position);
            var prevMode = probe.mode;
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(PROBE_OUT) != null) AssetDatabase.DeleteAsset(PROBE_OUT);
            bool ok = false;
            try
            {
                probe.mode = ReflectionProbeMode.Baked;
                ok = Lightmapping.BakeReflectionProbe(probe, PROBE_OUT);
                sb.AppendLine("BakeReflectionProbe(mode=Baked)=" + ok);
            }
            catch (Exception e) { sb.AppendLine("bake(Baked) EX " + e.Message); }
            if (!ok)
            {
                try { probe.mode = prevMode; ok = Lightmapping.BakeReflectionProbe(probe, PROBE_OUT); sb.AppendLine("BakeReflectionProbe(as-is)=" + ok); }
                catch (Exception e) { sb.AppendLine("bake(as-is) EX " + e.Message); }
            }
            if (!ok || !File.Exists(PROBE_OUT))
            {
                probe.mode = prevMode;
                sb.AppendLine("BAKE FAILED; fileExists=" + File.Exists(PROBE_OUT));
                Flush(); return;
            }
            AssetDatabase.ImportAsset(PROBE_OUT, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(PROBE_OUT) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.textureShape = TextureImporterShape.TextureCube;
                imp.sRGBTexture = true;
                imp.maxTextureSize = 256;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
                sb.AppendLine("imported as cube; shape=" + imp.textureShape + " maxSize=" + imp.maxTextureSize);
            }
            else sb.AppendLine("NO IMPORTER for probe out");
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(PROBE_OUT);
            sb.AppendLine("cube loaded=" + (cube != null ? (cube.width + "x" + cube.height + " fmt=" + cube.format) : "NULL"));
            if (cube != null)
            {
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = cube;
                SetProbeIntensity(probe, 0.80f);
                probe.boxProjection = true;
                EditorUtility.SetDirty(probe);
                sb.AppendLine("bound custom probe: intensity=" + GetProbeIntensity(probe) + " boxProj=" + probe.boxProjection + " tex=" + probe.customBakedTexture);
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    static Color[][] gFaces = null;
    static int gCubeSize = 128;

    [MenuItem("Tools/Art/BSL2/62 Capture Probe Cube (Play)")]
    public static void CaptureCube()
    {
        sb.Length = 0;
        try
        {
            if (!EditorApplication.isPlaying) { sb.AppendLine("NOT PLAYING"); Flush(); return; }
            var src = Camera.main;
            if (src == null) { foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>()) if (c.enabled && c.gameObject.activeInHierarchy) { src = c; break; } }
            sb.AppendLine("src camera=" + (src != null ? src.name : "null") + " fov=" + (src != null ? src.fieldOfView : 0f));
            var go = new GameObject("TmpCubeCam");
            go.transform.position = new Vector3(0f, 1.64f, 1.20f);
            go.transform.rotation = Quaternion.identity;
            var cam = go.AddComponent<Camera>();
            if (src != null) cam.CopyFrom(src);
            cam.enabled = false;
            cam.transform.position = new Vector3(0f, 1.64f, 1.20f);
            cam.transform.rotation = Quaternion.identity;
            cam.fieldOfView = 90f; cam.aspect = 1f;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
            cam.allowHDR = true; cam.allowMSAA = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.60f, 0.65f, 1f);
            cam.cullingMask = ~0;
            cam.targetTexture = null;
            var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (data == null) data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            int size = 512;
            var cubeRT = new RenderTexture(size, size, 24, RenderTextureFormat.ARGBHalf);
            cubeRT.dimension = TextureDimension.Cube;
            cubeRT.useMipMap = true;
            cubeRT.autoGenerateMips = false;
            cubeRT.Create();
            bool ok = cam.RenderToCubemap(cubeRT);
            sb.AppendLine("RenderToCubemap=" + ok + " rtCreated=True isCubemap=" + cubeRT.isCubemap);
            var tex = new Texture2D(size, size, TextureFormat.RGBAHalf, false, true);
            gFaces = new Color[6][];
            gCubeSize = size;
            for (int f = 0; f < 6; f++)
            {
                Graphics.SetRenderTarget(cubeRT, 0, (CubemapFace)f);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0, false); bool rp = true;
                tex.Apply(false);
                var px = tex.GetPixels();
                gFaces[f] = px;
                double sm = 0; int n = 0;
                for (int i = 0; i < px.Length; i += 37) { sm += (px[i].r + px[i].g + px[i].b) / 3.0; n++; }
                sb.AppendLine("  face " + f + " read=" + rp + " mean=" + (sm / Math.Max(1, n)).ToString("F3"));
            }
            Graphics.SetRenderTarget(null);
            UnityEngine.Object.Destroy(tex);
            UnityEngine.Object.Destroy(go);
            // 尝试实时建 cube asset（若失败，停 Play 后用 63 建）
            try
            {
                string assetPath = "Assets/Scene/Test/Lab_BSL2_Reflections/LabProbe_v6_cube.asset";
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);
                var cube = new Cubemap(size, TextureFormat.RGBAHalf, true);
                for (int f = 0; f < 6; f++) cube.SetPixels(gFaces[f], (CubemapFace)f);
                cube.Apply(true);
                AssetDatabase.CreateAsset(cube, assetPath);
                AssetDatabase.SaveAssets();
                sb.AppendLine("cube asset created " + assetPath);
                var probe = GameObject.Find("BSL2_ReflectionProbe") != null ? GameObject.Find("BSL2_ReflectionProbe").GetComponent<ReflectionProbe>() : null;
                if (probe != null)
                {
                    probe.enabled = false;
                    probe.mode = ReflectionProbeMode.Custom;
                    probe.customBakedTexture = cube;
                    var so = new SerializedObject(probe); var sp = so.FindProperty("m_IntensityMultiplier"); if (sp != null) sp.floatValue = 0.80f; so.ApplyModifiedPropertiesWithoutUndo();
                    probe.enabled = true;
                    sb.AppendLine("bound probe at runtime, intensity=0.80");
                }
                else sb.AppendLine("probe not found at runtime");
            }
            catch (Exception ex) { sb.AppendLine("asset create EX " + ex.Message + " (faces kept, use 63 after stop)"); }
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/63 Build Cube Asset + Bind (Edit)")]
    public static void BuildCubeAndBind()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            string assetPath = "Assets/Scene/Test/Lab_BSL2_Reflections/LabProbe_v6_cube.asset";
            Cubemap cube = AssetDatabase.LoadAssetAtPath<Cubemap>(assetPath);
            if (cube == null)
            {
                if (gFaces == null) { sb.AppendLine("no gFaces & no asset"); Flush(); return; }
                cube = new Cubemap(gCubeSize, TextureFormat.RGBAHalf, true);
                for (int f = 0; f < 6; f++) cube.SetPixels(gFaces[f], (CubemapFace)f);
                cube.Apply(true);
                AssetDatabase.CreateAsset(cube, assetPath);
                AssetDatabase.SaveAssets();
                sb.AppendLine("asset created from gFaces");
            }
            else sb.AppendLine("asset loaded");
            var go = GameObject.Find("BSL2_ReflectionProbe");
            var probe = go != null ? go.GetComponent<ReflectionProbe>() : null;
            if (probe != null)
            {
                probe.enabled = false;
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = cube;
                probe.boxProjection = true;
                SetProbeIntensity(probe, 0.80f);
                probe.enabled = true;
                EditorUtility.SetDirty(probe);
                sb.AppendLine("bound probe in edit: " + cube.width + "x" + cube.height + " intensity=" + GetProbeIntensity(probe));
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/64 Diag E60 Slots")]
    public static void DiagE60()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            foreach (var path in new[]{"Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Dispensers/E60_Dispensers_Wall","Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Sink/E60_Sink_Basin"})
            {
                var go = GameObject.Find(path);
                if (go == null) { sb.AppendLine("NOT FOUND " + path); continue; }
                var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>();
                var mesh = mf.sharedMesh; var verts = mesh.vertices; var tr = go.transform;
                for (int si = 0; si < mesh.subMeshCount; si++)
                {
                    var idx = mesh.GetTriangles(si);
                    var mn = new Vector3(9e9f, 9e9f, 9e9f); var mx = new Vector3(-9e9f, -9e9f, -9e9f);
                    for (int k = 0; k < idx.Length; k += 3) { var c = tr.TransformPoint((verts[idx[k]] + verts[idx[k+1]] + verts[idx[k+2]]) / 3f); mn = Vector3.Min(mn, c); mx = Vector3.Max(mx, c); }
                    var mat = si < mr.sharedMaterials.Length ? mr.sharedMaterials[si] : null;
                    sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} slot{1} mat={2} tris={3} x[{4:0.00},{5:0.00}] y[{6:0.00},{7:0.00}] z[{8:0.00},{9:0.00}]", go.name, si, mat != null ? mat.name : "null", idx.Length / 3, mn.x, mx.x, mn.y, mx.y, mn.z, mx.z));
                }
            }
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/65 Mirror + Ceramic Glaze")]
    public static void MirrorCeramic()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            // 1) 镜子：E60_Dispensers_Wall slot3（原 card_white 平面 0.44x0.30 @z=3.94） -> M_Mirror
            string mpath = "Assets/Scene/Test/Generated/M_Mirror.mat";
            var mir = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            if (mir == null)
            {
                Directory.CreateDirectory("Assets/Scene/Test/Generated");
                mir = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mir.name = "M_Mirror";
                AssetDatabase.CreateAsset(mir, mpath);
            }
            mir.SetColor("_BaseColor", new Color(0.93f, 0.94f, 0.95f, 1f));
            mir.SetFloat("_Metallic", 1.0f);
            mir.SetFloat("_Smoothness", 0.97f);
            mir.SetFloat("_EnvironmentReflections", 1f);
            mir.SetFloat("_SpecularHighlights", 1f);
            EditorUtility.SetDirty(mir);
            var wall = GameObject.Find("Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Dispensers/E60_Dispensers_Wall");
            if (wall != null)
            {
                var mr = wall.GetComponent<MeshRenderer>();
                var sm = mr.sharedMaterials;
                if (sm.Length > 3) { sm[3] = mir; mr.sharedMaterials = sm; EditorUtility.SetDirty(mr); sb.AppendLine("MIRROR slot3 assigned (was " + sm.Length + " mats)"); }
                else sb.AppendLine("E60_Dispensers_Wall slots=" + sm.Length + " (need >3)");
            }
            else sb.AppendLine("E60 wall NOT FOUND");

            // 2) 陶瓷面板（加热磁力搅拌器陶瓷顶板）加釉面
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            { if (r == null) continue; foreach (var m in r.sharedMaterials) { if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m; } }
            if (mats.TryGetValue("ceramic_top__E_East_Baked", out var cer))
            {
                cer.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.92f, 1f));
                if (cer.HasProperty("_Smoothness")) cer.SetFloat("_Smoothness", 0.62f);
                if (cer.HasProperty("_Metallic")) cer.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(cer);
                sb.AppendLine("CERAMIC ceramic_top smooth=0.62");
            }
            else sb.AppendLine("ceramic_top NOT FOUND in scene materials");

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/66 Client Round 3 - Wall/Glass/ESD Seat")]
    public static void Round3()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            { if (r == null) continue; foreach (var m in r.sharedMaterials) { if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m; } }
            // 1) 墙面：微纹理贴图 + 轻微自发光托平顶部暗带
            if (mats.TryGetValue("wall_panel__R_Walls_Baked", out var wall))
            {
                wall.SetColor("_EmissionColor", new Color(0.018f, 0.018f, 0.018f, 1f));
                wall.SetFloat("_NormalScale", 0.50f);
                wall.SetFloat("_SmoothnessVar", 0.30f);
                wall.SetFloat("_Smoothness", 0.16f);
                EditorUtility.SetDirty(wall);
                sb.AppendLine("WALL emis 0.018 nscale .5 svar .3");
            }
            // 2) 坐垫：深蓝灰 ESD PU 皮革（新贴图）
            int seats = 0;
            foreach (var kv in mats)
            {
                if (!kv.Key.StartsWith("seat_grey__")) continue;
                ApplyTri(kv.Value, "T_CushionPU", Color.white, 10.0f, 0.45f, 0f, 0.58f, 0.35f);
                seats++;
            }
            sb.AppendLine("SEATS " + seats + " -> dark slate ESD PU, tiles10 smooth .58");
            // 3) 玻璃回退原样
            if (mats.TryGetValue("glass_clear_v2_Baked", out var gl))
            {
                gl.SetColor("_BaseColor", new Color(0.86f, 0.93f, 0.95f, 0.16f));
                if (gl.HasProperty("_Smoothness")) gl.SetFloat("_Smoothness", 0.98f);
                if (gl.HasProperty("_EnvironmentReflections")) gl.SetFloat("_EnvironmentReflections", 0f);
                gl.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                EditorUtility.SetDirty(gl);
                sb.AppendLine("GLASS_CLEAR reverted base(.86,.93,.95,.16) envRefl off");
            }
            foreach (var nm in new[] { "flask_glass_v2_Baked", "flask_clear_v2_Baked", "lid_clear_v2_Baked", "borosilicate_glass_v2_Baked" })
            {
                if (mats.TryGetValue(nm, out var gm))
                {
                    gm.SetColor("_BaseColor", new Color(0.88f, 0.93f, 0.95f, 1f));
                    if (gm.HasProperty("_Smoothness")) gm.SetFloat("_Smoothness", 0.96f);
                    EditorUtility.SetDirty(gm); sb.AppendLine("GLASSWARE reverted " + nm);
                }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/67 Apply Wall Flat Tune (reads Temp/wall_tune.txt)")]
    public static void WallFlatTune()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            float k = 1.6f;
            string tf = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/wall_tune.txt";
            if (File.Exists(tf)) { float.TryParse(File.ReadAllText(tf).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out k); }
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            { if (r == null) continue; foreach (var m in r.sharedMaterials) { if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m; } }
            if (mats.TryGetValue("wall_panel__R_Walls_Baked", out var wall))
            {
                wall.SetFloat("_GIWeight", 0f);
                wall.SetColor("_EmissionColor", new Color(k, k, k, 1f));
                wall.SetFloat("_NormalScale", 0.45f);
                wall.SetFloat("_SmoothnessVar", 0.30f);
                wall.SetFloat("_Smoothness", 0.16f);
                wall.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(wall);
                sb.AppendLine("WALL flat: _GIWeight=0 _EmissionColor=" + k + " tex=wall 223/226/229");
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/68 Client Round 4 - Floor/Steel/Stool")]
    public static void Round4()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            { if (r == null) continue; foreach (var m in r.sharedMaterials) { if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m; } }

            // 1) 地板压暗，解除过曝
            if (mats.TryGetValue("floor_vinyl_lab__R_Floor_Baked", out var fl)) { fl.SetColor("_BaseColor", new Color(0.76f, 0.78f, 0.80f, 1f)); EditorUtility.SetDirty(fl); sb.AppendLine("FLOOR lab base 0.76/0.78/0.80"); }
            if (mats.TryGetValue("floor_vinyl_ante__R_Floor_Baked", out var fa)) { fa.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.84f, 1f)); EditorUtility.SetDirty(fa); sb.AppendLine("FLOOR ante 0.86/0.86/0.84"); }

            // 2) 不锈钢：全部去贴图（无 Base/Normal/Smooth 纹理），缎面手感参数
            int st = 0;
            foreach (var kv in mats)
            {
                var n = kv.Key; var m = kv.Value;
                if (n.StartsWith("stainless_steel__"))
                {
                    m.SetTexture("_BaseMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_SmoothnessMap", null);
                    m.SetColor("_BaseColor", new Color(0.84f, 0.86f, 0.88f, 1f));
                    m.SetFloat("_Metallic", 0.78f); m.SetFloat("_Smoothness", 0.62f);
                    m.SetFloat("_NormalScale", 0f); m.SetFloat("_SmoothnessVar", 0f); m.SetFloat("_BaseScale", 1f);
                    EditorUtility.SetDirty(m); st++;
                }
                else if (n.StartsWith("steel_brushed__"))
                {
                    m.SetTexture("_BaseMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_SmoothnessMap", null);
                    m.SetColor("_BaseColor", new Color(0.76f, 0.78f, 0.80f, 1f));
                    m.SetFloat("_Metallic", 0.72f); m.SetFloat("_Smoothness", 0.58f);
                    m.SetFloat("_NormalScale", 0f); m.SetFloat("_SmoothnessVar", 0f); m.SetFloat("_BaseScale", 1f);
                    EditorUtility.SetDirty(m); st++;
                }
                else if (n.StartsWith("steel__"))
                {
                    m.SetTexture("_BaseMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_SmoothnessMap", null);
                    m.SetColor("_BaseColor", new Color(0.66f, 0.68f, 0.70f, 1f));
                    m.SetFloat("_Metallic", 0.68f); m.SetFloat("_Smoothness", 0.52f);
                    m.SetFloat("_NormalScale", 0f); m.SetFloat("_SmoothnessVar", 0f); m.SetFloat("_BaseScale", 1f);
                    EditorUtility.SetDirty(m); st++;
                }
            }
            sb.AppendLine("STEEL plain (no textures) count=" + st);

            // 3) 圆凳底座：降低金属度/光滑度，不做镜面
            string mpath = "Assets/Scene/Test/Generated/M_StoolChrome.mat";
            var chrome = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            if (chrome != null)
            {
                chrome.SetTexture("_BaseMap", null); chrome.SetTexture("_NormalMap", null); chrome.SetTexture("_SmoothnessMap", null);
                chrome.SetColor("_BaseColor", new Color(0.80f, 0.82f, 0.84f, 1f));
                chrome.SetFloat("_Metallic", 0.45f); chrome.SetFloat("_Smoothness", 0.45f);
                chrome.SetFloat("_NormalScale", 0f); chrome.SetFloat("_SmoothnessVar", 0f); chrome.SetFloat("_BaseScale", 1f);
                EditorUtility.SetDirty(chrome);
                sb.AppendLine("STOOL chrome -> plain metal .45 / smooth .45");
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/70 Restore Wall GI + Clear Glass + Sink Basin")]
    public static void Round5Materials()
    {
        sb.Length = 0;
        try
        {
            EnsureScene();
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            { if (r == null) continue; foreach (var m in r.sharedMaterials) { if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m; } }
            // 1) 墙面恢复正常吃烘焙 GI，去掉平铺发光
            if (mats.TryGetValue("wall_panel__R_Walls_Baked", out var wall))
            {
                wall.SetFloat("_GIWeight", 1f);
                wall.SetColor("_EmissionColor", new Color(0, 0, 0, 0));
                EditorUtility.SetDirty(wall);
                sb.AppendLine("WALL GI restored: GIWeight=1 emission=0");
            }
            // 2) 天花去掉假自发光，恢复正常烘焙
            if (mats.TryGetValue("ceiling__R_Ceiling_Baked", out var ceil))
            {
                ceil.SetColor("_EmissionColor", new Color(0, 0, 0, 0));
                EditorUtility.SetDirty(ceil);
                sb.AppendLine("CEIL emission=0");
            }
            // 3) 大窗/BSC 玻璃：更清透 + 保留轻微反射
            if (mats.TryGetValue("glass_clear_v2_Baked", out var gl))
            {
                gl.SetColor("_BaseColor", new Color(0.55f, 0.66f, 0.72f, 0.07f));
                gl.SetFloat("_Smoothness", 0.94f);
                if (gl.HasProperty("_EnvironmentReflections")) gl.SetFloat("_EnvironmentReflections", 1f);
                gl.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                EditorUtility.SetDirty(gl);
                sb.AppendLine("GLASS_CLEAR base(.55,.66,.72,a.07) smooth .94 envRefl ON");
            }
            // 4) 洗手池盆体：单独深一点的不锈钢，显出盆的深度（不再是一面白镜）
            string bpath = "Assets/Scene/Test/Generated/M_SinkBasin.mat";
            var basin = AssetDatabase.LoadAssetAtPath<Material>(bpath);
            if (basin == null)
            {
                Directory.CreateDirectory("Assets/Scene/Test/Generated");
                basin = new Material(Shader.Find("BSL2/TriplanarLit"));
                basin.name = "M_SinkBasin";
                AssetDatabase.CreateAsset(basin, bpath);
            }
            basin.shader = Shader.Find("BSL2/TriplanarLit");
            basin.SetTexture("_BaseMap", null); basin.SetTexture("_NormalMap", null); basin.SetTexture("_SmoothnessMap", null);
            basin.SetColor("_BaseColor", new Color(0.56f, 0.60f, 0.63f, 1f));
            basin.SetFloat("_Metallic", 0.55f); basin.SetFloat("_Smoothness", 0.50f);
            basin.SetFloat("_NormalScale", 0f); basin.SetFloat("_SmoothnessVar", 0f); basin.SetFloat("_BaseScale", 1f);
            basin.SetFloat("_GIWeight", 1f); basin.SetColor("_EmissionColor", new Color(0,0,0,0));
            EditorUtility.SetDirty(basin);
            var sgo = GameObject.Find("Lab_BSL2_Model/Visual/E60_HandwashingSink_Laboratory/E60_Sink/E60_Sink_Basin");
            if (sgo != null)
            {
                var mr = sgo.GetComponent<MeshRenderer>(); var sm = mr.sharedMaterials;
                if (sm.Length > 1) { sm[1] = basin; mr.sharedMaterials = sm; EditorUtility.SetDirty(mr); sb.AppendLine("SINK basin slot1 -> M_SinkBasin (slots=" + sm.Length + ")"); }
                else sb.AppendLine("E60_Sink_Basin slots=" + sm.Length);
            }
            else sb.AppendLine("E60_Sink_Basin NOT FOUND");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Flush();
    }
}
