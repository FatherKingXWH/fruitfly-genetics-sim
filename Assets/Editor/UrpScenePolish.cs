#if UNITY_EDITOR
// URP 收尾：1) FruitFlyViewer 升级 URP（glTFast 材质重建 + 旧 FFV 材质转换 + 相机/后处理）
//           2) Lab_BSL2：修复天花灯盘自发光 + 灯盘下补 Spot 光源 + 场景内固化 ReflectionProbe（烘焙）
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class UrpScenePolish
{
    const string URP_DIR = "Assets/Settings/URP";
    const string BSL2_SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    const string FFV_SCENE = "Assets/FruitFlyViewer/Scenes/FruitFlyViewer.unity";
    const string FFV_MODELS = "Assets/FruitFlyViewer/Models";
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/urp_polish_log.txt";
    static StringBuilder SB = new StringBuilder();
    static void L(string s) { SB.AppendLine(s); Debug.Log("[UrpPolish] " + s); }

    static void Flush() { try { File.WriteAllText(LOG, SB.ToString()); } catch { } }

    static void SaveIfDirty()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var sc = SceneManager.GetSceneAt(i);
            if (sc.isLoaded && sc.isDirty)
            {
                EditorSceneManager.SaveScene(sc);
                L("saved dirty scene before switch: " + sc.path);
            }
        }
    }

    // ============================================================
    // 1) FruitFlyViewer -> URP
    // ============================================================
    [MenuItem("Tools/URP/FFV/1 Upgrade FruitFlyViewer (URP)")]
    public static void UpgradeFruitFlyViewer()
    {
        SB = new StringBuilder();
        try
        {
            SaveIfDirty();
            var scene = EditorSceneManager.OpenScene(FFV_SCENE, OpenSceneMode.Single);

            // 1.1 强制重导 GLB：glTFast 在 URP 激活后重新生成 URP ShaderGraph 材质
            var glbs = Directory.GetFiles(FFV_MODELS, "*.glb", SearchOption.TopDirectoryOnly)
                .Select(p => p.Replace("\\", "/")).OrderBy(p => p).ToArray();
            L("reimport GLB count=" + glbs.Length);
            foreach (var g in glbs)
            {
                AssetDatabase.ImportAsset(g, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            AssetDatabase.Refresh();

            // 1.2 检查 GLB 子材质着色器
            int urpMat = 0, legacyMat = 0, otherMat = 0;
            foreach (var g in glbs)
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(g))
                {
                    if (sub is Material m)
                    {
                        string sn = m.shader == null ? "null" : m.shader.name;
                        if (sn.StartsWith("Universal Render Pipeline")) urpMat++;
                        else if (sn == "Standard" || sn.StartsWith("glTF/")) legacyMat++;
                        else otherMat++;
                    }
                }
            }
            L("GLB embedded materials: urp=" + urpMat + " legacy=" + legacyMat + " other=" + otherMat);

            // 1.3 旧版 FFV_* 材质（Standard / FruitFly/Wing）转 URP/Lit
            var matDir = "Assets/FruitFlyViewer/Art/Materials";
            int converted = 0;
            foreach (var f in Directory.GetFiles(matDir, "*.mat").OrderBy(x => x))
            {
                var p = f.Replace("\\", "/");
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;
                if (ConvertToUrpLit(m)) { converted++; EditorUtility.SetDirty(m); }
            }
            AssetDatabase.SaveAssets();
            L("FFV legacy materials converted=" + converted);

            // 1.4 主相机补 URP 数据 + 开后处理
            var cams = UnityEngine.Object.FindObjectsOfType<Camera>(true);
            foreach (var cam in cams)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.renderShadows = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                cam.allowHDR = false;
                cam.allowMSAA = true;
                // ACES 会压暗暗部：把背景色预补偿，使最终输出仍为原设计深蓝灰 #1B2028 (27,32,40)
                if (SceneManager.GetActiveScene().name == "FruitFlyViewer")
                    cam.backgroundColor = new Color(0.233f, 0.260f, 0.290f, 1f);
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(data);
                L("camera " + cam.name + " fov=" + cam.fieldOfView + " bg=" + cam.backgroundColor);
            }

            // 1.5 后处理 Volume（ACES + 轻微对比/饱和）
            var profPath = URP_DIR + "/FFV_PostProfile.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (prof == null)
            {
                prof = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(prof, profPath);
            }
            if (!prof.TryGet<Tonemapping>(out var tone)) tone = prof.Add<Tonemapping>(true);
            tone.mode.overrideState = true; tone.mode.value = TonemappingMode.ACES;
            if (!prof.TryGet<ColorAdjustments>(out var ca)) ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true; ca.postExposure.value = 0f;
            ca.contrast.overrideState = true; ca.contrast.value = 6f;
            ca.saturation.overrideState = true; ca.saturation.value = 6f;
            EditorUtility.SetDirty(prof);

            var oldVol = GameObject.Find("FFV_PostVolume");
            if (oldVol != null) UnityEngine.Object.DestroyImmediate(oldVol);
            var volGo = new GameObject("FFV_PostVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.weight = 1f; vol.sharedProfile = prof;

            // 启动守卫：卸载 SKFramework 旧入口 UI + 关掉覆盖 3D 画面的额外相机
            if (GameObject.Find("FFV_StartupGuard") == null)
            {
                var guard = new GameObject("FFV_StartupGuard");
                guard.AddComponent<FruitFlyStartupGuard>();
                L("added FFV_StartupGuard");
            }
            else
            {
                var g = GameObject.Find("FFV_StartupGuard");
                if (g.GetComponent<FruitFlyStartupGuard>() == null) g.AddComponent<FruitFlyStartupGuard>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("FruitFlyViewer scene saved");

            // 1.6 输出场景内材质诊断
            var diag = new Dictionary<string, int>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    string sn = m == null || m.shader == null ? "null" : m.shader.name;
                    diag[sn] = diag.TryGetValue(sn, out var c) ? c + 1 : 1;
                }
            foreach (var kv in diag) L("scene material shader [" + kv.Key + "] x" + kv.Value);
            L("FFV URP DONE");
        }
        catch (Exception e) { L("FFV ERROR: " + e); }
        Flush();
    }

    static bool ConvertToUrpLit(Material m)
    {
        if (m == null || m.shader == null) return false;
        string sn = m.shader.name;
        if (sn.StartsWith("Universal Render Pipeline")) return false;
        bool isWing = sn == "FruitFly/Wing";
        if (sn != "Standard" && sn != "Standard (Specular setup)" && !isWing) return false;

        Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
        float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        Color emi = Color.black;
        if (m.HasProperty("_EmissionColor")) emi = m.GetColor("_EmissionColor");
        if (isWing && m.HasProperty("_Emission")) emi = m.GetColor("_Emission");
        bool hasEmiKw = isWing || (m.IsKeywordEnabled("_EMISSION") || emi.maxColorComponent > 0.0001f);

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { L("missing URP/Lit shader!"); return false; }
        m.shader = lit;
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetFloat("_Cull", isWing ? 0f : 2f);
        if (hasEmiKw && emi.maxColorComponent > 0.0001f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emi);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        L("converted material " + m.name + " <- " + sn);
        return true;
    }

    // ============================================================
    // 2) Lab_BSL2: 灯盘发光 + 天花光源 + 场景内 ReflectionProbe
    // ============================================================
    [MenuItem("Tools/URP/BSL2/1 Fix LightPanels + Ceiling Lights + Probe")]
    public static void PolishBSL2()
    {
        SB = new StringBuilder();
        try
        {
            SaveIfDirty();
            if (SceneManager.GetActiveScene().path != BSL2_SCENE || !SceneManager.GetActiveScene().isLoaded)
                EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();

            // ---- 2.1 灯盘材质：自发光修正 ----
            const string panelPath = "Lab_BSL2_Model/Visual/Shell/Shell_LightPanels";
            var panelGo = GameObject.Find(panelPath);
            if (panelGo == null) { L("ERR Shell_LightPanels not found"); Flush(); return; }
            var pr = panelGo.GetComponent<MeshRenderer>();
            var pm = pr != null ? pr.sharedMaterial : null;
            if (pm == null) { L("ERR Shell_LightPanels material null"); Flush(); return; }
            L("panel material before: " + pm.name + " shader=" + pm.shader.name +
              " base=" + (pm.HasProperty("_BaseColor") ? pm.GetColor("_BaseColor").ToString() : "-") +
              " emi=" + (pm.HasProperty("_EmissionColor") ? pm.GetColor("_EmissionColor").ToString() : "-") +
              " emiKw=" + pm.IsKeywordEnabled("_EMISSION") +
              " emissionMap=" + (pm.HasProperty("_EmissionMap") && pm.GetTexture("_EmissionMap") != null));
            if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.97f, 1f));
            if (pm.HasProperty("_Smoothness")) pm.SetFloat("_Smoothness", 0.72f);
            if (pm.HasProperty("_Metallic")) pm.SetFloat("_Metallic", 0f);
            if (pm.HasProperty("_EmissionMap")) pm.SetTexture("_EmissionMap", null);
            pm.EnableKeyword("_EMISSION");
            pm.SetColor("_EmissionColor", new Color(2.4f, 2.5f, 2.75f, 1f));
            pm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(pm);
            L("panel material after: base=" + pm.GetColor("_BaseColor") + " emi=" + pm.GetColor("_EmissionColor") + " kw=" + pm.IsKeywordEnabled("_EMISSION"));

            // ---- 2.2 灯盘网格世界包围盒 & 顶点 -> 布置顶灯 ----
            var mf = panelGo.GetComponent<MeshFilter>();
            Vector3 bmin = Vector3.positiveInfinity, bmax = Vector3.negativeInfinity;
            var worldXZ = new List<Vector3>();
            if (mf != null && mf.sharedMesh != null)
            {
                var t = panelGo.transform;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = t.TransformPoint(v);
                    bmin = Vector3.Min(bmin, w); bmax = Vector3.Max(bmax, w);
                    worldXZ.Add(w);
                }
            }
            L("panel mesh world bounds min=" + bmin + " max=" + bmax + " verts=" + worldXZ.Count);

            // 顶灯已改为“每个灯盘一盏”：见菜单 8 Build Lights From Each Ceiling Lamp
            L("per-fixture ceiling lights are handled by menu 8; oldest 6-light block removed");

            // ---- 2.3 重烘 ReflectionProbe 并以 Custom 模式绑定 cubemap（Baked 模式的 bakedTexture 不落盘）----
            RebakeProbeAndAssign(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("Lab_BSL2 saved");
            Flush();
        }
        catch (Exception e) { L("BSL2 ERROR: " + e); Flush(); }
    }

    [MenuItem("Tools/URP/BSL2/2 Apply Decimated FBX 80pct")]
    public static void ApplyDecimatedBSL2()
    {
        SB = new StringBuilder();
        try
        {
            const string src = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out_bsl2/decimate/BSL2_Lab_100m2_dec80.fbx";
            const string dst = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
            if (!File.Exists(src)) { L("decimated fbx missing: " + src); Flush(); return; }
            SaveIfDirty();
            if (SceneManager.GetActiveScene().path != BSL2_SCENE || !SceneManager.GetActiveScene().isLoaded)
                EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single);

            long trisBefore = 0; int rendBefore = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (r.sharedMesh == null) continue;
                rendBefore++;
                var mf = r;
                if (mf.sharedMesh.isReadable) trisBefore += mf.sharedMesh.triangles.Length / 3;
                else trisBefore += (long)mf.sharedMesh.GetIndexCount(0) / 3;
            }
            L("before: meshFilters=" + rendBefore + " trisApprox=" + trisBefore);

            File.Copy(src, dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();

            // 校验场景内 prefab 实例的 MeshFilter 是否仍指向有效网格
            int ok = 0, nullMesh = 0; long trisAfter = 0; int missingMat = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) { nullMesh++; continue; }
                ok++;
                trisAfter += (long)mf.sharedMesh.GetIndexCount(0) / 3;
            }
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m == null) missingMat++;
            L("after: meshFilters ok=" + ok + " nullMesh=" + nullMesh + " tris=" + trisAfter + " missingMaterialSlots=" + missingMat);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved " + BSL2_SCENE);
        }
        catch (Exception e) { L("DECIMATE APPLY ERROR: " + e); }
        Flush();
    }

    /// <summary>源 glTF 中 231/262 材质为 doubleSided；URP/Lit 默认 Cull Back 导致从背面看到的墙板/柜体/天花板消失发黑。
    /// 统一把场景内所有 *_Baked 材质改成双面（_Cull = 0）。</summary>
    /// <summary>源 GLB 中 Colliders 组（88 个 12 面碰撞盒）与 26 个状态变体节点默认隐藏；
    /// 经 Blender 重导 FBX 后隐藏状态丢失，变成可见的深灰“重复模型”。这里恢复隐藏并保存。</summary>
    public static readonly string[] HiddenVariantNames = {
        "BSL2plus", "E01_Airflow", "E01_BSC_Status_Alarm", "E01_UV_Lamp", "E02_Airflow",
        "E02_BSC_Status_Alarm", "E02_UV_Lamp", "E15_Bath_Water_Low", "E15_Screen_Low_Water",
        "E15_Screen_Ready", "E27_Printed_Label", "E27_Screen_Error", "E27_Screen_Printing",
        "E43_Error_Tube_D1_Label_Hidden", "E52_Spray_Mist", "E60_Sink_Water_Stream",
        "E61_Water_Jets", "E62_Scenario_Broken_Tube_Spill", "E64_Screen_Door_Open",
        "E64_Screen_Temp_Alarm", "E65_Screen_Door_Open", "E65_Screen_Temp_Alarm",
        "E66_AC_Display_Complete", "E66_AC_Display_Running", "Overlay_Airflow", "Overlay_Flows"
    };

    /// <summary>回滚减面：把备份的原始 BSL2_Lab_100m2.fbx 拷回工程并重导（保留探针/灯光/灯盘材质/隐藏碰撞盒等其它优化）。</summary>
    [MenuItem("Tools/URP/BSL2/7 Restore Original FBX (Rollback Decimation)")]
    public static void RestoreOriginalFBX()
    {
        SB = new StringBuilder();
        try
        {
            const string bak = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/backup_before_optimize_20261224/BSL2_Lab_100m2.fbx";
            const string dst = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
            if (!File.Exists(bak)) { L("backup fbx missing: " + bak); Flush(); return; }
            SaveIfDirty();
            if (SceneManager.GetActiveScene().path != BSL2_SCENE || !SceneManager.GetActiveScene().isLoaded)
                EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single);
            File.Copy(bak, dst, true);
            L("copied backup fbx -> " + dst + " bytes=" + new FileInfo(dst).Length);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();

            long tris = 0; int meshes = 0, nullMesh = 0, missingMat = 0;
            foreach (var rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var mf in rootGo.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh;
                    if (m == null) { nullMesh++; continue; }
                    meshes++;
                    for (int s = 0; s < m.subMeshCount; s++) tris += (long)m.GetIndexCount(s) / 3;
                    foreach (var r in mf.GetComponents<Renderer>())
                        foreach (var mat in r.sharedMaterials) if (mat == null) missingMat++;
                }
            L("after restore: meshFilters=" + meshes + " nullMesh=" + nullMesh + " totalTris=" + tris + " missingMatSlots=" + missingMat);
            var model = GameObject.Find("Lab_BSL2_Model");
            if (model != null)
            {
                var col = model.transform.Find("Colliders");
                L("Colliders active=" + (col != null ? col.gameObject.activeSelf.ToString() : "not found"));
                int activeVariants = 0;
                var set = new HashSet<string>(HiddenVariantNames);
                foreach (var tr in model.GetComponentsInChildren<Transform>(true))
                    if (set.Contains(tr.name) && tr.gameObject.activeSelf) activeVariants++;
                L("hidden variant nodes still active=" + activeVariants);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("saved scene");
        }
        catch (Exception e) { L("RESTORE ERROR: " + e); }
        Flush();
    }

    /// <summary>按 Shell_LightPanels 网格的每个连通分量（真实灯盘，约 0.6×0.6m）在正下方放一盏 Spot 灯，
    /// 使画面光照看起来就是天花板上这些灯盘发出的；替换早期 6 盏按包围盒均匀摆的 CeilingLight。</summary>
    [MenuItem("Tools/URP/BSL2/8 Build Lights From Each Ceiling Lamp")]
    public static void BuildPanelLights()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            var panelGo = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_LightPanels");
            if (panelGo == null) { L("no Shell_LightPanels"); Flush(); return; }
            var mf = panelGo.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null) { L("panel mesh null"); Flush(); return; }
            var verts = mesh.vertices;
            int vc = verts.Length;
            var parent = new int[vc];
            for (int i = 0; i < vc; i++) parent[i] = i;
            Func<int, int> find = x => { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; };
            Action<int, int> union = (a, b) => { int ra = find(a), rb = find(b); if (ra != rb) parent[ra] = rb; };

            // 焊接重合顶点（面板网格每面独立顶点）
            var weld = new Dictionary<long, int>();
            for (int i = 0; i < vc; i++)
            {
                long kx = (long)Mathf.Round(verts[i].x * 500f), ky = (long)Mathf.Round(verts[i].y * 500f), kz = (long)Mathf.Round(verts[i].z * 500f);
                long key = (kx * 73856093L) ^ (ky * 19349663L) ^ (kz * 83492791L);
                if (weld.TryGetValue(key, out int j)) union(i, j); else weld[key] = i;
            }
            var tris = mesh.triangles;
            for (int i = 0; i + 2 < tris.Length; i += 3) { union(tris[i], tris[i + 1]); union(tris[i + 2], tris[i + 1]); }

            var comps = new Dictionary<int, List<Vector3>>();
            var tr = panelGo.transform;
            for (int i = 0; i < vc; i++)
            {
                int r = find(i);
                if (!comps.TryGetValue(r, out var list)) { list = new List<Vector3>(); comps[r] = list; }
                list.Add(tr.TransformPoint(verts[i]));
            }
            var fixtures = new List<Bounds>();
            foreach (var kv in comps)
            {
                var l = kv.Value; if (l.Count < 3) continue;
                var b = new Bounds(l[0], Vector3.zero);
                foreach (var p in l) b.Encapsulate(p);
                if (b.size.x > 0.15f && b.size.z > 0.15f) fixtures.Add(b); // 只保留方形灯盘，跳过细长收边条
            }
            fixtures = fixtures.OrderBy(b => (float)Math.Round(b.center.z, 1)).ThenBy(b => (float)Math.Round(b.center.x, 1)).ToList();

            // 兼容用户把灯归到 Lights 分组下的情况：全层级按名字查找旧灯
            int removed = 0;
            var oldLights = new List<GameObject>();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var lt in rootGo.GetComponentsInChildren<Transform>(true))
                    if (lt.name.StartsWith("BSL2_CeilingLight_") || lt.name.StartsWith("BSL2_PanelLight_"))
                        oldLights.Add(lt.gameObject);
            foreach (var o in oldLights) { if (o != null) UnityEngine.Object.DestroyImmediate(o); removed++; }

            int idx = 0;
            foreach (var b in fixtures)
            {
                var c = b.center;
                var go = new GameObject("BSL2_PanelLight_" + idx.ToString("00"));
                go.transform.position = new Vector3(c.x, b.min.y - 0.10f, c.z);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(0.96f, 0.98f, 1f);
                l.intensity = 2.0f;
                l.range = 7.5f;
                l.spotAngle = 118f;
                l.innerSpotAngle = 65f;
                l.shadows = LightShadows.None;
                L("light " + idx.ToString("00") + " at (" + c.x.ToString("F2") + "," + (b.min.y - 0.10f).ToString("F2") + "," + c.z.ToString("F2") + ") fixture " + b.size.x.ToString("F2") + "x" + b.size.z.ToString("F2"));
                idx++;
            }
            L("fixtures=" + fixtures.Count + " oldRemoved=" + removed + " connectedComponents=" + comps.Count);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("PANEL LIGHTS ERROR: " + e); }
        Flush();
    }

    /// <summary>重烘场景内 ReflectionProbe 并绑定为 Custom cubemap。
    /// 注意：Baked 模式的 Probe.bakedTexture 不会序列化进场景（m_CustomBakedTexture 仍为 0），
    /// 运行时不生效；改成 Custom 模式 + customBakedTexture 才能零运行时开销地生效（WebGL 友好）。</summary>
    public static bool RebakeProbeAndAssign(Scene scene)
    {
        var probeGo = GameObject.Find("BSL2_ReflectionProbe");
        if (probeGo == null) probeGo = new GameObject("BSL2_ReflectionProbe");
        probeGo.transform.position = new Vector3(0f, 1.64f, 1.2f);
        var probe = probeGo.GetComponent<ReflectionProbe>();
        if (probe == null) probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;      // 烘焙时必须是 Baked 模式
        probe.size = new Vector3(14.0f, 3.29f, 10.6f);
        probe.boxProjection = true;
        probe.resolution = 128;
        probe.hdr = true;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
        probe.backgroundColor = new Color(0.02f, 0.022f, 0.026f, 1f);
        probe.nearClipPlane = 0.05f;
        probe.farClipPlane = 80f;
        probe.intensity = 1f;
        probe.importance = 2;
        probe.blendDistance = 0f;
        probe.cullingMask = ~0;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;

        const string reflDir = "Assets/Scene/Test/Lab_BSL2_Reflections";
        if (!AssetDatabase.IsValidFolder(reflDir)) AssetDatabase.CreateFolder("Assets/Scene/Test", "Lab_BSL2_Reflections");
        const string reflPath = reflDir + "/BSL2_ReflectionProbe.exr";
        bool baked = false;
        try { baked = Lightmapping.BakeReflectionProbe(probe, reflPath); }
        catch (Exception ex) { L("BakeReflectionProbe ex: " + ex.Message); }
        AssetDatabase.ImportAsset(reflPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(reflPath);
        if (cube == null) cube = AssetDatabase.LoadAllAssetsAtPath(reflPath).OfType<Cubemap>().FirstOrDefault();
        L("BakeReflectionProbe ok=" + baked + " cube=" + (cube != null ? cube.name + " " + cube.width : "null"));
        if (cube != null)
        {
            probe.mode = ReflectionProbeMode.Custom;   // Custom：直接用烘焙 cubemap，无需运行时渲染
            probe.customBakedTexture = cube;
            EditorUtility.SetDirty(probe);
            L("probe -> Custom mode, customBakedTexture=" + cube.name);
            return true;
        }
        probe.mode = ReflectionProbeMode.Realtime;     // 兜底
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        L("fallback probe -> Realtime");
        return false;
    }

    [MenuItem("Tools/URP/BSL2/9 Re-bake Probe & Assign Cubemap (Custom)")]
    public static void RebakeProbeMenu()
    {
        SB = new StringBuilder();
        try
        {
            SaveIfDirty();
            if (SceneManager.GetActiveScene().path != BSL2_SCENE || !SceneManager.GetActiveScene().isLoaded)
                EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();
            RebakeProbeAndAssign(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("PROBE ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/11 Log Render Stats (During Play)")]
    public static void LogRenderStats()
    {
        SB = new StringBuilder();
        var t = typeof(Editor).Assembly.GetType("UnityEditor.UnityStats");
        if (t == null) { L("UnityStats type not found"); Flush(); return; }
        foreach (var p in t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            try { var v = p.GetValue(null); if (v != null) L(p.Name + "=" + v); } catch { }
        }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/10 Audit Performance")]
    public static void AuditPerf()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            int allRend = 0, activeRend = 0, castShadow = 0, meshColliders = 0;
            long trisVisible = 0;
            var matSet = new HashSet<int>();
            var shaderCount = new Dictionary<string, int>();
            var texSet = new Dictionary<int, Texture>();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<MeshRenderer>(true))
                {
                    allRend++;
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    activeRend++;
                    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) castShadow++;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                        for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) trisVisible += (long)mf.sharedMesh.GetIndexCount(s) / 3;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        matSet.Add(m.GetInstanceID());
                        string sn = m.shader != null ? m.shader.name : "null";
                        shaderCount[sn] = shaderCount.TryGetValue(sn, out var c) ? c + 1 : 1;
                        foreach (var pn in new[] { "_BaseMap", "_EmissionMap", "_BumpMap", "_MainTex", "_MetallicGlossMap" })
                            if (m.HasProperty(pn))
                            {
                                var tex = m.GetTexture(pn);
                                if (tex != null) texSet[tex.GetInstanceID()] = tex;
                            }
                    }
                }
                foreach (var mc in rootGo.GetComponentsInChildren<MeshCollider>(true)) if (mc.enabled) meshColliders++;
            }
            L("visible renderers=" + activeRend + "/" + allRend + " castShadow=" + castShadow + " visibleTris=" + trisVisible + " meshColliders=" + meshColliders);
            L("materialsInUse=" + matSet.Count + " shaders=" + string.Join(", ", shaderCount.Select(kv => kv.Key + "x" + kv.Value)));
            int lights = 0, spot = 0, dir = 0, shadowLights = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (!l.enabled) continue; lights++;
                    if (l.type == LightType.Spot) spot++;
                    if (l.type == LightType.Directional) dir++;
                    if (l.shadows != LightShadows.None) shadowLights++;
                    if (l.type == LightType.Directional) L("dir light '" + l.name + "' intensity=" + l.intensity + " shadows=" + l.shadows + " castShadows=" + l.shadows);
                }
            L("lights=" + lights + " spot=" + spot + " dir=" + dir + " withShadows=" + shadowLights);

            // 贴图审计
            long estBytes = 0; int big = 0;
            var rows = new List<string>();
            foreach (var tex in texSet.Values.OrderByDescending(x => x.width * x.height))
            {
                string fmtName = tex.graphicsFormat.ToString();
                long bpp = (fmtName.StartsWith("BC") || fmtName.StartsWith("DXT") || fmtName.StartsWith("ETC") || fmtName.StartsWith("EAC") || fmtName.StartsWith("ASTC")) ? 1 : 4;
                long bytes = (long)tex.width * tex.height * bpp;
                if (tex.mipmapCount > 1) bytes = bytes * 4 / 3;
                estBytes += bytes;
                string path = AssetDatabase.GetAssetPath(tex);
                string imp = "";
                if (!string.IsNullOrEmpty(path))
                {
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null) imp = "maxSize=" + ti.maxTextureSize + " compress=" + ti.textureCompression + " readable=" + ti.isReadable + " type=" + ti.textureType;
                    else if (path.EndsWith(".fbx")) imp = "(embedded in fbx)";
                }
                if (tex.width >= 1024 || tex.height >= 1024) big++;
                rows.Add("tex " + tex.name + " " + tex.width + "x" + tex.height + " fmt=" + tex.graphicsFormat + " mip=" + tex.mipmapCount + " ~" + (bytes / 1024 / 1024) + "MB " + imp + " @" + path);
            }
            foreach (var r in rows) L(r);
            L("distinctTextures=" + texSet.Count + " big(>=1024)=" + big + " estVideoMemAllLevels=" + (estBytes / 1024 / 1024) + "MB");

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
                L("URP: hdr=" + urp.supportsHDR + " msaa=" + urp.msaaSampleCount + " shadowDistance=" + urp.shadowDistance +
                  " mainShadowRes=" + urp.mainLightShadowmapResolution + " mainShadows=" + urp.supportsMainLightShadows +
                  " addLightsPerObject=" + urp.maxAdditionalLightsCount + " addLightsMode=" + urp.additionalLightsRenderingMode +
                  " addLightShadows=" + urp.supportsAdditionalLightShadows + " srpBatcher=" + urp.useSRPBatcher);
            L("quality: anisotropicTextures=" + QualitySettings.anisotropicFiltering + " vSync=" + QualitySettings.vSyncCount + " realtimeReflectionProbes=" + QualitySettings.realtimeReflectionProbes);
        }
        catch (Exception e) { L("AUDIT ERROR: " + e); }
        Flush();
    }

    /// <summary>MeshCollider 精简：只保留大件（世界包围盒最长边 >= 0.5m，墙/地/顶/柜/台/门/凳/大设备），
    /// 移除台面小仪器、瓶瓶罐罐、吸头盒等小物件的非凸 MeshCollider（胶囊半径 0.2m 本来也穿不过）。</summary>
    [MenuItem("Tools/URP/BSL2/15 Toggle SSAO Feature")]
    public static void ToggleSsao()
    {
        SB = new StringBuilder();
        try
        {
            const string rdPath = "Assets/Settings/URP/URP_Renderer.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            var so = new SerializedObject(rd);
            var arr = so.FindProperty("m_RendererFeatures");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var f = arr.GetArrayElementAtIndex(i).objectReferenceValue;
                if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var fso = new SerializedObject(f);
                var act = fso.FindProperty("m_Active");
                act.boolValue = !act.boolValue;
                fso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
                L("SSAO m_Active -> " + act.boolValue);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { L("TOGGLE SSAO ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/16 Remove SSAO Feature (No Visual Gain Here)")]
    public static void RemoveSsaoFeature()
    {
        SB = new StringBuilder();
        try
        {
            const string rdPath = "Assets/Settings/URP/URP_Renderer.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            var so = new SerializedObject(rd);
            var arr = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            var toDelete = new List<ScriptableRendererFeature>();
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                var f = arr.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererFeature;
                if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
                {
                    toDelete.Add(f);
                    arr.DeleteArrayElementAtIndex(i);
                    if (i < map.arraySize) map.DeleteArrayElementAtIndex(i);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();
            foreach (var f in toDelete) { AssetDatabase.RemoveObjectFromAsset(f); UnityEngine.Object.DestroyImmediate(f, true); }
            AssetDatabase.SaveAssets();
            L("SSAO removed count=" + toDelete.Count + " remainingFeatures=" + rd.rendererFeatures.Count);
        }
        catch (Exception e) { L("REMOVE SSAO ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/18 Diagnose SceneView PostFX")]
    public static void DiagnoseSceneView()
    {
        SB = new StringBuilder();
        try
        {
            var sv = SceneView.lastActiveSceneView;
            L("sceneView null=" + (sv == null));
            if (sv != null)
            {
                L("camera=" + (sv.camera != null ? sv.camera.name + " clear=" + sv.camera.clearFlags + " bg=" + sv.camera.backgroundColor : "null"));
                if (sv.camera != null)
                {
                    var d = sv.camera.GetComponent<UniversalAdditionalCameraData>();
                    L("sceneCam UACD=" + (d != null) + " renderPostProcessing=" + (d != null ? d.renderPostProcessing.ToString() : "-") + " allowHDR=" + sv.camera.allowHDR);
                }
                var st = sv.sceneViewState;
                if (st != null)
                {
                    foreach (var pr in st.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                    {
                        if (pr.PropertyType == typeof(bool) && pr.CanRead)
                        { try { L("sceneViewState." + pr.Name + "=" + pr.GetValue(st)); } catch { } }
                    }
                }
                L("sceneView cameraMode=" + sv.cameraMode + " drawGizmos=" + sv.drawGizmos);
            }
            var vols = UnityEngine.Object.FindObjectsOfType<Volume>(true);
            L("Volumes in scene=" + vols.Length);
            foreach (var v in vols) if (v != null) L("  vol " + v.name + " global=" + v.isGlobal + " prio=" + v.priority + " profile=" + (v.sharedProfile != null ? v.sharedProfile.name : "null"));
            L("Resources profile=" + (Resources.Load<VolumeProfile>("URP_LabPostProfile") != null));
        }
        catch (Exception e) { L("SCENEVIEW DIAG ERROR: " + e); }
        Flush();
    }

    /// <summary>把全局后处理 Volume 固化进场景（编辑器 Scene 视图与 Play 共用同一套 ACES/调色/Bloom/Vignette）。
    /// 之前 Volume 只在 Play 时由 LabPolish 运行时 new，所以 Scene 视图看起来没有调色、比运行态灰/平。</summary>
    [MenuItem("Tools/URP/BSL2/17 Add Global Post Volume To Scene (Editor=Play)")]
    public static void AddGlobalPostVolume()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != BSL2_SCENE) { EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single); scene = SceneManager.GetActiveScene(); }
            var prof = Resources.Load<VolumeProfile>("URP_LabPostProfile");
            if (prof == null) { L("missing Resources/URP_LabPostProfile"); Flush(); return; }
            var go = GameObject.Find("URP_LabPostVolume");
            if (go == null) go = new GameObject("URP_LabPostVolume");
            go.layer = 0;
            var vol = go.GetComponent<Volume>();
            if (vol == null) vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.weight = 1f;
            vol.sharedProfile = prof;
            vol.enabled = true;
            EditorUtility.SetDirty(vol);
            // 场景视图：确保后处理生效（诊断显示 imageEffectsEnabled/renderPostProcessing 已为 true）
            if (SceneView.lastActiveSceneView != null)
            {
                var svCam = SceneView.lastActiveSceneView.camera;
                if (svCam != null)
                {
                    var d = svCam.GetComponent<UniversalAdditionalCameraData>();
                    if (d != null) d.renderPostProcessing = true;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
            L("URP_LabPostVolume saved in scene, profile=" + prof.name + " components=" + prof.components.Count + " (non-null=" + prof.components.Count(c => c != null) + ")");
        }
        catch (Exception e) { L("ADD VOLUME ERROR: " + e); }
        Flush();
    }

    /// <summary>把单个 *_Baked 材质设成 URP/Lit 真透明玻璃：源 GLB 的 BLEND 玻璃材质是
    /// baseTex=glass_tint(RGBA, alpha 0.11~0.45) + emissiveTex=glass_sheen(细碎高光) + baseColorFactor(0.88,0.93,0.95) + emissive 0.18。
    /// URP 设 _Surface=1(Transparent)、_Blend=0(Alpha)、PreserveSpecular(预乘) → SrcBlend=One、DstBlend=OneMinusSrcAlpha、ZWrite=0、Cull=0。</summary>
    public static void ApplyTrueGlass(Material m, Color bf, Color ef, string texDir)
    {
        var tint = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "glass_tint.png");
        var sheen = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "glass_sheen.png");
        m.SetFloat("_Surface", 1f);                 // Transparent
        m.SetFloat("_Blend", 0f);                   // Alpha（保留高光：URP 用预乘方式）
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_AlphaToMask", 0f);
        m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.96f);

        // glass_tint / glass_sheen 两张源贴图本身都是“斜向条纹”图案（alpha 0.11~0.45 的亮条带）。
        // 用于小瓶子/试管时像玻璃高光；用在整块大平面玻璃（观察窗、BSC 前窗、冰箱玻璃门、房间门玻璃）上会被拉成大片斜纹/褶皱。
        // 所以 glass_clear_v2（平面玻璃）改为：纯色清透 tint、无贴图、alpha 0.16 + 探针高光(Smoothness 0.98)，干净无条纹。
        bool cleanFlatGlass = m.name.StartsWith("glass_clear_v2");
        if (cleanFlatGlass)
        {
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_MainTex", null);
            m.SetColor("_BaseColor", new Color(bf.r, bf.g, bf.b, 0.16f));
            m.SetTexture("_EmissionMap", null);
            m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_Smoothness", 0.98f);
        }
        else
        {
            m.SetTexture("_BaseMap", tint);
            m.SetColor("_BaseColor", new Color(bf.r, bf.g, bf.b, 1f));   // alpha 来自 glass_tint.a
            m.SetTexture("_EmissionMap", sheen);
            m.SetColor("_EmissionColor", ef.maxColorComponent > 0.0001f ? ef : Color.black);
            m.SetFloat("_Smoothness", 0.96f);
        }

        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHAMODULATE_ON");
        bool useEmis = !cleanFlatGlass && ef.maxColorComponent > 0.0001f;
        if (useEmis) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;   // 3000
        m.SetShaderPassEnabled("DepthOnly", false);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
    }

    /// <summary>把场景里 34 个玻璃/样品瓶材质(*_v2_Baked 且源 GLB alphaMode=BLEND)统一改成真透明玻璃（Alpha 混合 + 双面 + 不写深度）。</summary>
    /// <summary>只修复大面积平整玻璃 glass_clear_v2：去掉被拉伸成褶皱花纹的 glass_sheen 自发光，只留清透 tint + 探针高光。</summary>
    /// <summary>近看“脏/马赛克”：10 张光照贴图 LM_*.png 是 DXT1(4x4 块压缩)+Bilinear+aniso 1+最大 2048，
    /// 贴在整面墙/台面上近看会看到块状色斑与糊成一片的“脏印”。升级为 BC7 高质量压缩 + Trilinear + Aniso 16。
    /// 注意：10 张 2048² 从 DXT1(~28MB) 变 BC7(~53MB) 显存翻倍，WebGL 若吃紧可切回仅墙/台面几张。</summary>
    [MenuItem("Tools/URP/BSL2/23 Test: LM_R_Walls Uncompressed")]
    public static void TestWallUncompressed()
    {
        SB = new StringBuilder();
        const string path = "Assets/Scene/Test/Models/BSL2_Textures/LM_R_Walls.png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { L("no importer"); Flush(); return; }
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 16;
        ti.SaveAndReimport();
        L("LM_R_Walls uncompressed + trilinear aniso16");
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/24 Test: LM_R_Walls CompressedHQ")]
    public static void TestWallCompressed()
    {
        SB = new StringBuilder();
        const string path = "Assets/Scene/Test/Models/BSL2_Textures/LM_R_Walls.png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { L("no importer"); Flush(); return; }
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 16;
        ti.SaveAndReimport();
        L("LM_R_Walls CompressedHQ + trilinear aniso16");
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/22 Upgrade Lightmap Texture Quality (BC7 + Aniso16)")]
    public static void UpgradeLightmapQuality()
    {
        SB = new StringBuilder();
        try
        {
            const string dir = "Assets/Scene/Test/Models/BSL2_Textures";
            var guids = AssetDatabase.FindAssets("LM_ t:Texture2D", new[] { dir });
            int n = 0;
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (!Path.GetFileName(path).StartsWith("LM_")) continue;
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; // BC7 (桌面/WebGL2 常用)
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 16;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
                n++;
                L("upgraded " + Path.GetFileName(path));
            }
            L("LM textures upgraded=" + n);
        }
        catch (Exception e) { L("LM UPGRADE ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/21 Clean Flat Glass (Window & BSC Sash, No Sheen Pattern)")]
    public static void CleanFlatGlass()
    {
        SB = new StringBuilder();
        try
        {
            const string TEXDIR = "Assets/Scene/Test/Models/BSL2_Textures/";
            var scene = SceneManager.GetActiveScene();
            int changed = 0;
            var seen = new HashSet<int>();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.StartsWith("glass_clear_v2") || !seen.Add(m.GetInstanceID())) continue;
                        ApplyTrueGlass(m, new Color(0.86f, 0.93f, 0.95f, 1f), new Color(0.18f, 0.18f, 0.18f, 1f), TEXDIR);
                        changed++;
                    }
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m == null || !m.name.StartsWith("glass_clear_v2") || !seen.Add(m.GetInstanceID())) continue;
                ApplyTrueGlass(m, new Color(0.86f, 0.93f, 0.95f, 1f), new Color(0.18f, 0.18f, 0.18f, 1f), TEXDIR);
                changed++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("clean flat glass applied=" + changed + " saved");
        }
        catch (Exception e) { L("CLEAN GLASS ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/20 Restore True Transparent Glass (34 BLEND Mats)")]
    public static void RestoreTrueGlass()
    {
        SB = new StringBuilder();
        try
        {
            const string TSV = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_material_factors.tsv";
            const string TEXDIR = "Assets/Scene/Test/Models/BSL2_Textures/";
            var scene = SceneManager.GetActiveScene();
            if (scene.path != BSL2_SCENE) { EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single); scene = SceneManager.GetActiveScene(); }
            var glassRows = new Dictionary<string, string[]>();
            foreach (var line in File.ReadAllLines(TSV).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split('\t');
                if (parts.Length >= 13 && parts[12] == "BLEND") glassRows[parts[0]] = parts;
            }
            L("BLEND source rows=" + glassRows.Count);
            float F(string[] p, int i) { return float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture); }
            int changed = 0, notFound = 0;
            var seen = new HashSet<int>();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.EndsWith("_Baked")) continue;
                        if (!seen.Add(m.GetInstanceID())) continue;
                        string src = m.name.Substring(0, m.name.Length - "_Baked".Length);
                        string key = src;
                        if (!glassRows.ContainsKey(key))
                        {
                            int dot = key.LastIndexOf('.');
                            if (dot > 0) key = key.Substring(0, dot);
                        }
                        if (!glassRows.TryGetValue(key, out var p)) continue;
                        Color bf = new Color(F(p, 1), F(p, 2), F(p, 3), 1f);
                        Color ef = new Color(F(p, 5), F(p, 6), F(p, 7), 1f);
                        ApplyTrueGlass(m, bf, ef, TEXDIR);
                        changed++;
                    }
                }
            }
            // 场景材质资产里可能还有没被 Renderer 引用的（例如被禁用的隐藏变体），也连同改
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || !m.name.EndsWith("_Baked")) continue;
                string src = m.name.Substring(0, m.name.Length - "_Baked".Length);
                string key = src;
                if (!glassRows.ContainsKey(key)) { int dot = key.LastIndexOf('.'); if (dot > 0) key = key.Substring(0, dot); }
                if (!glassRows.TryGetValue(key, out var p)) continue;
                if (!seen.Add(m.GetInstanceID())) continue;
                ApplyTrueGlass(m, new Color(F(p, 1), F(p, 2), F(p, 3), 1f), new Color(F(p, 5), F(p, 6), F(p, 7), 1f), TEXDIR);
                changed++;
            }
            L("true glass applied=" + changed + " (rendererMatSet=" + seen.Count + ")");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("TRUE GLASS ERROR: " + e); }
        Flush();
    }

    /// <summary>颜色修复（根因：BSL2 烘焙材质把 BaseMap 丢了、底色统一成 0.25 灰，非光照贴图材质的颜色被统一成 0.5/0.05 灰）。
    /// 按源 GLB 导出的 bsl2_material_factors.tsv 还原：LM 烘焙材质 BaseMap/EmissionMap 都挂回对应 LM（彩色贴图）、
    /// 底色=源 baseColorFactor(0.18 等)、自发光=源 emissiveFactor(0.9 等)、Smoothness/Metallic 按源 roughness/metallic；
    /// 非 LM 纯色件（标识/屏幕/按钮/LED/打印件等）还原源底色与自发光(含 emissive_strength)；玻璃/样品瓶组（BLEND）还原亮白底色+自发光(不透明近似)。
    /// led_panel（已单独调好自发光）与 collider 保持不动。</summary>
    [MenuItem("Tools/URP/BSL2/19 Restore Source Material Colors & Textures")]
    public static void RestoreSourceMaterialColors()
    {
        SB = new StringBuilder();
        try
        {
            const string TSV = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_material_factors.tsv";
            const string TEXDIR = "Assets/Scene/Test/Models/BSL2_Textures/";
            if (!File.Exists(TSV)) { L("TSV missing: " + TSV); Flush(); return; }
            var scene = SceneManager.GetActiveScene();
            if (scene.path != BSL2_SCENE) { EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single); scene = SceneManager.GetActiveScene(); }
            var rows = new Dictionary<string, string[]>();
            foreach (var line in File.ReadAllLines(TSV).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split('\t');
                if (parts.Length >= 13) rows[parts[0]] = parts;
            }
            L("source material rows=" + rows.Count);
            float F(string[] p, int i) { return float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture); }

            int lmCnt = 0, colorCnt = 0, glassCnt = 0, skipped = 0, noRow = 0, noTex = 0;
            var seen = new HashSet<int>();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.EndsWith("_Baked")) continue;
                        if (!seen.Add(m.GetInstanceID())) continue;
                        string src = m.name.Substring(0, m.name.Length - "_Baked".Length);
                        if (src == "led_panel" || src == "collider") { skipped++; continue; }
                        if (!rows.TryGetValue(src, out var p))
                        {
                            // Unity 导入产生的重名副本（如 cap_blue__moving.001）回退到去掉 .001 后缀的源材质
                            int dot = src.LastIndexOf('.');
                            if (dot > 0 && rows.TryGetValue(src.Substring(0, dot), out var p2)) p = p2;
                            else { noRow++; L("  no source row: " + src); continue; }
                        }

                        Color bf = new Color(F(p, 1), F(p, 2), F(p, 3), 1f);
                        Color ef = new Color(F(p, 5), F(p, 6), F(p, 7), 1f);
                        string bimg = p[8], eimg = p[9];
                        float rough = F(p, 10), metal = F(p, 11);
                        string alpha = p[12];

                        m.SetColor("_BaseColor", bf);
                        m.SetFloat("_Smoothness", Mathf.Clamp01(1f - rough));
                        m.SetFloat("_Metallic", metal);
                        m.SetFloat("_Cull", 0f);
                        m.SetFloat("_Surface", 0f);

                        if (alpha == "OPAQUE" && eimg.StartsWith("LM_"))
                        {
                            var btex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXDIR + bimg + ".png");
                            var etex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXDIR + eimg + ".png");
                            if (btex == null || etex == null) { noTex++; L("  missing LM tex for " + src + " b=" + bimg + " e=" + eimg); }
                            m.SetTexture("_BaseMap", btex);
                            m.SetTexture("_EmissionMap", etex);
                            m.SetColor("_EmissionColor", ef);
                            if (ef.maxColorComponent > 0.0001f) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
                            lmCnt++;
                        }
                        else if (alpha == "OPAQUE")
                        {
                            // 非 LM 纯色件
                            m.SetTexture("_BaseMap", null);
                            m.SetTexture("_EmissionMap", null);
                            if (ef.maxColorComponent > 0.0001f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", ef); }
                            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
                            colorCnt++;
                        }
                        else
                        {
                            // 玻璃/样品瓶组（源 GLB alphaMode=BLEND）：真透明，见 ApplyTrueGlass
                            ApplyTrueGlass(m, bf, ef, TEXDIR);
                            glassCnt++;
                        }
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        EditorUtility.SetDirty(m);
                    }
                }
            }
            L("materials updated: LM-baked=" + lmCnt + " colorOnly=" + colorCnt + " glassApprox=" + glassCnt + " skipped(led_panel/collider)=" + skipped + " noRow=" + noRow + " missingTex=" + noTex);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("RESTORE COLOR ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/12 Trim MeshColliders (Keep >= 0.5m)")]
    public static void TrimMeshColliders()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != BSL2_SCENE) { EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single); scene = SceneManager.GetActiveScene(); }
            // 先备份当前场景
            string bakDir = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/backup_before_optimize_20261225";
            Directory.CreateDirectory(bakDir);
            File.Copy(scene.path, bakDir + "/Lab_BSL2_before_collider_trim.unity", true);

            const float MIN_KEEP = 0.5f;
            int kept = 0, removed = 0, skippedHidden = 0, total = 0;
            var removedSamples = new List<string>();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var mc in rootGo.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (mc == null) continue;
                    total++;
                    var mr = mc.GetComponent<MeshRenderer>();
                    bool visible = mr != null && mr.enabled && mr.gameObject.activeInHierarchy;
                    if (!visible) { skippedHidden++; continue; }   // Colliders 组等隐藏的不动
                    var b = mr.bounds;
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxDim >= MIN_KEEP) { kept++; continue; }
                    if (removedSamples.Count < 15) removedSamples.Add(mc.name + " " + maxDim.ToString("F2") + "m");
                    UnityEngine.Object.DestroyImmediate(mc);
                    removed++;
                }
            }
            L("meshColliders total=" + total + " kept(>=0.5m)=" + kept + " removed=" + removed + " skippedHidden=" + skippedHidden);
            foreach (var s in removedSamples) L("  removed e.g. " + s);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved (backup: " + bakDir + "/Lab_BSL2_before_collider_trim.unity)");
        }
        catch (Exception e) { L("TRIM ERROR: " + e); }
        Flush();
    }

    /// <summary>重建 URP 后处理 Profile 为规范子资产（旧资产 components 为空引用会丢配置）并加入“通透实验室”调色：
    /// ACES + 对比/饱和 + 冷白平衡 + 冷暗部/暖高光 + 轻泛光（灯盘）+ 轻晕影。</summary>
    [MenuItem("Tools/URP/BSL2/13 Rebuild Post Profile (Lab Look v2)")]
    public static void RebuildLabPostProfile()
    {
        SB = new StringBuilder();
        try
        {
            const string path = "Assets/Resources/URP_LabPostProfile.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            // 原地更新（保留 GUID，场景里 Volume.sharedProfile 引用才不会断）
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (prof == null)
            {
                prof = ScriptableObject.CreateInstance<VolumeProfile>();
                prof.name = "URP_LabPostProfile";
                AssetDatabase.CreateAsset(prof, path);
            }
            // 清掉旧组件（连同子资产）
            if (prof.components != null)
            {
                foreach (var c in prof.components.ToArray())
                    if (c != null) UnityEngine.Object.DestroyImmediate(c, true);
                prof.components.Clear();
            }
            System.Action<VolumeComponent> attach = c =>
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                prof.components.Add(c);
                AssetDatabase.AddObjectToAsset(c, prof);
            };

            var tone = ScriptableObject.CreateInstance<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            attach(tone);

            var ca = ScriptableObject.CreateInstance<ColorAdjustments>();
            ca.postExposure.Override(-0.50f);
            ca.contrast.Override(20f);
            ca.saturation.Override(15f);
            attach(ca);

            var wb = ScriptableObject.CreateInstance<WhiteBalance>();
            wb.temperature.Override(-1f);
            wb.tint.Override(0f);
            attach(wb);

            var smh = ScriptableObject.CreateInstance<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.98f, 0.995f, 1.02f, 0f));
            smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            smh.highlights.Override(new Vector4(1.02f, 1.012f, 0.995f, 0f));
            smh.shadowsStart.Override(0f);
            smh.shadowsEnd.Override(0.28f);
            smh.highlightsStart.Override(0.58f);
            smh.highlightsEnd.Override(1f);
            attach(smh);

            var bloom = ScriptableObject.CreateInstance<Bloom>();
            bloom.threshold.Override(0.90f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(false);
            bloom.maxIterations.Override(4);
            attach(bloom);

            var vig = ScriptableObject.CreateInstance<Vignette>();
            vig.intensity.Override(0.15f);
            vig.smoothness.Override(0.38f);
            vig.rounded.Override(false);
            attach(vig);

            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();

            // 重新把场景里的 Volume 指回该 profile（防止之前 GUID 变化导致引用丢失）
            var vol = GameObject.Find("URP_LabPostVolume");
            if (vol != null)
            {
                var v = vol.GetComponent<Volume>();
                if (v != null)
                {
                    v.sharedProfile = prof;
                    EditorUtility.SetDirty(v);
                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    L("volume 'URP_LabPostVolume' re-bound to profile");
                }
            }
            else L("(no URP_LabPostVolume in active scene; will bind when scene is open)");

            L("profile rebuilt in place path=" + path + " guidPreserved components=" + prof.components.Count);
            foreach (var c in prof.components) L("  comp " + (c == null ? "NULL" : c.GetType().Name));
        }
        catch (Exception e) { L("PROFILE ERROR: " + e); }
        Flush();
    }

    /// <summary>给 URP_Renderer 添加 SSAO RendererFeature（Half-res Downsample、Medium 质量、蓝噪声），
    /// 给墙面/台面/设备接触处补环境光遮蔽，解决白色空间发灰发平。</summary>
    [MenuItem("Tools/URP/BSL2/14 Add SSAO Renderer Feature")]
    public static void AddSsaoFeature()
    {
        SB = new StringBuilder();
        try
        {
            const string rdPath = "Assets/Settings/URP/URP_Renderer.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            if (rd == null) { L("URP_Renderer.asset not found"); Flush(); return; }
            var asm = typeof(UniversalRendererData).Assembly;
            var t = asm.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (t == null) { L("SSAO type not found"); Flush(); return; }

            // 先移除已有 SSAO（幂等）
            var rso = new SerializedObject(rd);
            var arr = rso.FindProperty("m_RendererFeatures");
            var map = rso.FindProperty("m_RendererFeatureMap");
            int removed = 0;
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                var f = arr.GetArrayElementAtIndex(i).objectReferenceValue;
                if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
                {
                    arr.DeleteArrayElementAtIndex(i);
                    if (i < map.arraySize) map.DeleteArrayElementAtIndex(i);
                    removed++;
                }
            }
            rso.ApplyModifiedPropertiesWithoutUndo();
            L("removed existing SSAO=" + removed);

            var feat = ScriptableObject.CreateInstance(t);
            feat.name = "ScreenSpaceAmbientOcclusion";
            var fso = new SerializedObject(feat);
            var s = fso.FindProperty("m_Settings");
            s.FindPropertyRelative("AOMethod").intValue = 0;          // BlueNoise
            s.FindPropertyRelative("Downsample").boolValue = true;     // Half-res（WebGL 省）
            s.FindPropertyRelative("AfterOpaque").boolValue = false;
            s.FindPropertyRelative("Source").intValue = 1;             // DepthNormals
            s.FindPropertyRelative("NormalSamples").intValue = 1;      // Medium
            s.FindPropertyRelative("Intensity").floatValue = 2.6f;
            s.FindPropertyRelative("DirectLightingStrength").floatValue = 0.85f;
            s.FindPropertyRelative("Radius").floatValue = 0.38f;
            s.FindPropertyRelative("Samples").intValue = 1;            // Medium (8)
            s.FindPropertyRelative("BlurQuality").intValue = 1;        // Medium (Gaussian)
            s.FindPropertyRelative("Falloff").floatValue = 0.2f;
            s.FindPropertyRelative("SampleCount").intValue = -1;
            fso.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.AddObjectToAsset(feat, rd);
            rso = new SerializedObject(rd);
            arr = rso.FindProperty("m_RendererFeatures");
            map = rso.FindProperty("m_RendererFeatureMap");
            arr.arraySize++;
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = feat;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string guid, out long localId);
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            rso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();

            // 调一次 Create()：触发编辑器态 Reload 着色器/蓝噪声纹理，序列化进资产（否则 WebGL 打包会缺引用）
            try { t.GetMethod("Create").Invoke(feat, null); } catch (Exception ex) { L("Create invoke warn: " + ex.Message); }
            EditorUtility.SetDirty(feat);
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();
            L("SSAO added: localId=" + localId + " features=" + rd.rendererFeatures.Count );
            foreach (var f in rd.rendererFeatures) L("  feature " + (f == null ? "NULL" : f.name + " (" + f.GetType().Name + ")"));
        }
        catch (Exception e) { L("SSAO ERROR: " + e); }
        Flush();
    }

    // ================= 高分辨率重烘焙（方案 A）=================
    static readonly float AlbedoGain = 1.28f;
    static readonly float AlbedoSat = 1.45f;

    /// <summary>把 181 个 LM 烘焙材质从“LM 当自发光”改为正常受光材质：去掉 LM BaseMap/EmissionMap/EMISSION，
    /// _BaseColor 用 bsl2_albedo_final.tsv 中按材质从源 LM 图采样的平均底色（线性空间，提亮 1.9x、饱和 1.35x）。
    /// 透明玻璃/led_panel/collider/非LM纯色件不动。</summary>
    [MenuItem("Tools/URP/BSL2/30 Convert LM Materials to Lit (Flat Albedo)")]
    public static void ConvertToLitAlbedo()
    {
        SB = new StringBuilder();
        try
        {
            const string TSV = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_albedo_final.tsv";
            if (!File.Exists(TSV)) { L("albedo TSV missing: " + TSV); Flush(); return; }
            var rows = new Dictionary<string, Color>();
            foreach (var line in File.ReadAllLines(TSV).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('\t');
                if (p.Length < 5) continue;
                float r = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                float g = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture);
                float b = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
                // 线性底色提亮 + 轻微加饱和（围绕亮度）
                float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                r = Mathf.Clamp01((lum + (r - lum) * AlbedoSat) * AlbedoGain);
                g = Mathf.Clamp01((lum + (g - lum) * AlbedoSat) * AlbedoGain);
                b = Mathf.Clamp01((lum + (b - lum) * AlbedoSat) * AlbedoGain);
                rows[p[0]] = new Color(r, g, b, 1f);
            }
            var scene = SceneManager.GetActiveScene();
            int lit = 0, skippedGlass = 0, skippedOther = 0, noRow = 0;
            var done = new HashSet<int>();
            void Apply(Material m)
            {
                if (m == null || !m.name.EndsWith("_Baked")) return;
                if (!done.Add(m.GetInstanceID())) return;
                string src = m.name.Substring(0, m.name.Length - "_Baked".Length);
                string key = src;
                if (!rows.ContainsKey(key)) { int d = key.LastIndexOf('.'); if (d > 0 && rows.ContainsKey(key.Substring(0, d))) key = key.Substring(0, d); }
                if (!rows.TryGetValue(key, out var col))
                {
                    if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) skippedGlass++;
                    else { skippedOther++; if (src != "led_panel" && src != "collider" && !src.StartsWith("glass")) L("  no albedo row: " + src); }
                    return;
                }
                if (src == "led_panel" || src == "collider") { skippedOther++; return; }
                if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) { skippedGlass++; return; }
                // 还原为不透明受光材质（保持 Cull Off 双面）
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetFloat("_Cull", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.SetFloat("_AlphaToMask", 0f);
                m.SetColor("_BaseColor", col);
                m.SetTexture("_BaseMap", null);
                m.SetTexture("_MainTex", null);
                m.SetTexture("_EmissionMap", null);
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHAMODULATE_ON");
                m.DisableKeyword("_EMISSION");
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = -1;
                m.SetShaderPassEnabled("DepthOnly", true);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(m);
                lit++;
            }
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) Apply(m);
            }
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
                Apply(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)));
            L("lit materials=" + lit + " skippedGlass=" + skippedGlass + " skippedOther=" + skippedOther + " gain=" + AlbedoGain + " sat=" + AlbedoSat);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("CONVERT LIT ERROR: " + e); }
        Flush();
    }

    static bool SetProp(object obj, string name, object val)
    {
        if (obj == null) return false;
        var t = obj.GetType();
        var p = t.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (p != null && p.CanWrite)
        {
            try
            {
                object cv = val;
                if (p.PropertyType.IsEnum) cv = Enum.Parse(p.PropertyType, val.ToString(), true);
                else if (p.PropertyType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
                else if (p.PropertyType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
                p.SetValue(obj, cv, null);
                return true;
            }
            catch (Exception ex) { L("  SetProp fail " + name + ": " + ex.Message); return false; }
        }
        var f = t.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (f != null)
        {
            try
            {
                object cv = val;
                if (f.FieldType.IsEnum) cv = Enum.Parse(f.FieldType, val.ToString(), true);
                else if (f.FieldType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
                else if (f.FieldType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
                f.SetValue(obj, cv);
                return true;
            }
            catch (Exception ex) { L("  SetField fail " + name + ": " + ex.Message); return false; }
        }
        return false;
    }

    public static readonly string LIGHTING_SETTINGS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";

    static LightingSettings EnsureLightingSettings()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
        if (ls == null)
        {
            ls = new LightingSettings();
            ls.name = "BSL2_LightingSettings";
            AssetDatabase.CreateAsset(ls, LIGHTING_SETTINGS_PATH);
        }
        L("--- LightingSettings available props ---");
        foreach (var p in typeof(LightingSettings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            L("  prop " + p.Name + " : " + p.PropertyType.Name + (p.CanWrite ? "" : " (ro)"));
        return ls;
    }

    /// <summary>重烘焙准备：环境光改 Flat、灯光改 Baked(软阴影)、清旧烘焙数据、写 LightingSettings（GPU 渐进、高分辨率、OIDN、关 AO）。</summary>
    [MenuItem("Tools/URP/BSL2/31 Setup High-Res Bake Settings")]
    public static void SetupHighResBake()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != BSL2_SCENE) { EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single); scene = SceneManager.GetActiveScene(); }
            var ls = EnsureLightingSettings();
            bool ok;
            ok = SetProp(ls, "lightmapper", "ProgressiveGPU"); L("set lightmapper GPU=" + ok);
            if (!ok) SetProp(ls, "lightmapper", "ProgressiveCPU");
            // 分辨率：默认 texels/unit；110px/m 是旧值 → 目标 260 px/m（线性约2.4倍、纹素约5.6倍）
            foreach (var kv in new (string, object)[] {
                ("lightmapResolution", 260f), ("lightmapMaxSize", 4096), ("lightmapPadding", 4),
                ("bakedGI", true), ("realtimeGI", false),
                ("directSampleCount", 32), ("indirectSampleCount", 192), ("environmentSampleCount", 32),
                ("maxBounces", 2), ("minBounces", 1), ("ao", false),
                ("filteringMode", "Auto"), ("denoiserTypeDirect", "OpenImage"), ("denoiserTypeIndirect", "OpenImage"), ("denoiserTypeAO", "OpenImage"),
                ("lightmapCompression", "None"), ("lightmapResolutionReduction", false),
            })
            {
                bool r = SetProp(ls, kv.Item1, kv.Item2);
                L("  ls." + kv.Item1 + " = " + kv.Item2 + " -> " + r);
            }
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();

            // 环境光：Flat 中性冷白，先给 0.55 线性左右，烘焙后按亮度调
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.545f, 0.58f, 1f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;

            // 灯光：全部改为 Baked，开软阴影（烘焙软阴影角度）
            int lights = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (!l.enabled) continue;
                    l.lightmapBakeType = LightmapBakeType.Baked;
                    l.shadows = LightShadows.Soft;
                    l.shadowAngle = 18f;       // Baked Shadow Angle
                    if (l.name.StartsWith("BSL2_PanelLight_")) { l.intensity = 2.0f; l.range = 7.5f; l.spotAngle = 118f; l.innerSpotAngle = 65f; }
                    if (l.type == LightType.Directional) { l.intensity = 0.45f; l.color = new Color(0.96f, 0.98f, 1f); }
                    lights++;
                }
            L("lights -> Baked/Soft: " + lights);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved setup");
        }
        catch (Exception e) { L("BAKE SETUP ERROR: " + e); }
        Flush();
    }

    /// <summary>标记静态(ContributeGI) + 透明玻璃保持动态(不参与光照贴图)，设置 receiveGI=Lightmaps。</summary>
    [MenuItem("Tools/URP/BSL2/32 Mark Static & Lightmap Receivers")]
    public static void MarkStaticForBake()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            var visual = GameObject.Find("Lab_BSL2_Model/Visual");
            if (visual == null) { L("no Visual root"); Flush(); return; }
            int stat = 0, dyn = 0, skipInactive = 0;
            foreach (var tr in visual.GetComponentsInChildren<Transform>(true))
            {
                var r = tr.GetComponent<MeshRenderer>();
                if (r == null) continue;
                if (!tr.gameObject.activeInHierarchy) { skipInactive++; continue; }
                bool transparent = false;
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) transparent = true;
                if (transparent)
                {
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, 0);
                    r.receiveGI = ReceiveGI.LightProbes;
                    r.scaleInLightmap = 0f;
                    dyn++;
                }
                else
                {
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.ContributeGI);
                    r.receiveGI = ReceiveGI.Lightmaps;
                    r.scaleInLightmap = 1f;
                    stat++;
                }
            }
            L("static=" + stat + " dynamicTransparent=" + dyn + " inactiveSkipped=" + skipInactive);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        catch (Exception e) { L("MARK STATIC ERROR: " + e); }
        Flush();
    }

    /// <summary>给 BSL2 FBX 打开 Generate Lightmap UVs 并强制重导（耗时几分钟）。</summary>
    [MenuItem("Tools/URP/BSL2/33 Generate Lightmap UVs (Reimport FBX)")]
    public static void GenerateLightmapUVs()
    {
        SB = new StringBuilder();
        try
        {
            const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
            var mi = AssetImporter.GetAtPath(FBX) as ModelImporter;
            if (mi == null) { L("no ModelImporter"); Flush(); return; }
            L("before: generateSecondaryUV=" + mi.generateSecondaryUV + " hardAngle=" + mi.secondaryUVHardAngle + " packMargin=" + mi.secondaryUVPackMargin);
            mi.generateSecondaryUV = true;
            mi.secondaryUVHardAngle = 88f;
            mi.secondaryUVAngleDistortion = 8f;
            mi.secondaryUVAreaDistortion = 15f;
            mi.secondaryUVPackMargin = 4f;
            mi.SaveAndReimport();
            L("reimport done; generateSecondaryUV=" + mi.generateSecondaryUV);
        }
        catch (Exception e) { L("UV GEN ERROR: " + e); }
        Flush();
    }

    /// <summary>启动高分辨率烘焙（异步，不阻塞编辑器）；进度看 Editor.log / 34 号菜单。</summary>
    [MenuItem("Tools/URP/BSL2/34 Start Bake Async")]
    public static void StartBakeAsync()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
            if (ls == null) { L("no lighting settings; run 31 first"); Flush(); return; }
            Lightmapping.lightingSettings = ls;
            // 校验是否有 uv2
            int noUv2 = 0, checkedN = 0;
            foreach (var tr in GameObject.Find("Lab_BSL2_Model/Visual").GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!tr.gameObject.activeInHierarchy) continue;
                var mf = tr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                checkedN++;
                if (mf.sharedMesh.uv2 == null || mf.sharedMesh.uv2.Length == 0) noUv2++;
            }
            L("uv2 check: renderers=" + checkedN + " missingUv2=" + noUv2);
            if (noUv2 > checkedN / 2) { L("ABORT: most meshes lack uv2; run 33 (Generate Lightmap UVs) first"); Flush(); return; }
            if (Lightmapping.isRunning) { L("bake already running"); Flush(); return; }
            Lightmapping.BakeAsync();
            L("BakeAsync started");
        }
        catch (Exception e) { L("BAKE START ERROR: " + e); }
        Flush();
    }

    static readonly float AmbientFillK = 0.31f;
    /// <summary>为受光烘焙材质加均匀"环境填充"自发光：Emission = BaseColor * AmbientFillK。
    /// 作用相当于把烘焙环境光补回（静态物体用 lightmap 时 URP 不再叠加 SH 环境光），让白实验室整体明亮干净，同时保留烘焙高分辨率阴影。</summary>
    /// <summary>按最新 albedo 表重设所有受光烘焙材质的 _BaseColor 并同步环境填充自发光（改表后重跑）。</summary>
    [MenuItem("Tools/URP/BSL2/38 Reapply Albedo Table + Ambient Fill")]
    public static void ReapplyAlbedoTable()
    {
        SB = new StringBuilder();
        try
        {
            const string TSV = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_albedo_final.tsv";
            var rows = new Dictionary<string, Color>();
            foreach (var line in File.ReadAllLines(TSV).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('\t');
                if (p.Length < 5) continue;
                float r = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                float g = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture);
                float b = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
                float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                r = Mathf.Clamp01((lum + (r - lum) * AlbedoSat) * AlbedoGain);
                g = Mathf.Clamp01((lum + (g - lum) * AlbedoSat) * AlbedoGain);
                b = Mathf.Clamp01((lum + (b - lum) * AlbedoSat) * AlbedoGain);
                rows[p[0]] = new Color(r, g, b, 1f);
            }
            var scene = SceneManager.GetActiveScene();
            int n = 0; var done = new HashSet<int>();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.EndsWith("_Baked") || !done.Add(m.GetInstanceID())) continue;
                        if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) continue; // 玻璃等带贴图材质不动
                        if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue;
                        if (m.name.StartsWith("led_panel")) continue;
                        string src = m.name.Substring(0, m.name.Length - "_Baked".Length);
                        string key = src;
                        if (!rows.ContainsKey(key)) { int d = key.LastIndexOf('.'); if (d > 0) key = key.Substring(0, d); }
                        if (!rows.TryGetValue(key, out var col)) continue;
                        m.SetColor("_BaseColor", col);
                        m.SetColor("_EmissionColor", new Color(col.r * AmbientFillK, col.g * AmbientFillK, col.b * AmbientFillK, 1f));
                        m.EnableKeyword("_EMISSION");
                        m.SetTexture("_EmissionMap", null);
                        EditorUtility.SetDirty(m);
                        n++;
                    }
            L("reapply albedo+fill n=" + n + " K=" + AmbientFillK);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("REAPPLY ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/37 Apply Ambient Fill (Emission = Albedo * K)")]
    public static void ApplyAmbientFill()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            int n = 0;
            var seen = new HashSet<int>();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.EndsWith("_Baked")) continue;
                        if (!seen.Add(m.GetInstanceID())) continue;
                        if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue; // 玻璃透明件不补
                        if (m.name.StartsWith("led_panel")) continue;
                        if (!m.HasProperty("_BaseColor")) continue;
                        Color bc = m.GetColor("_BaseColor");
                        Color e = new Color(bc.r * AmbientFillK, bc.g * AmbientFillK, bc.b * AmbientFillK, 1f);
                        m.SetColor("_EmissionColor", e);
                        m.EnableKeyword("_EMISSION");
                        m.SetTexture("_EmissionMap", null);
                        EditorUtility.SetDirty(m);
                        n++;
                    }
            L("ambient fill applied=" + n + " K=" + AmbientFillK);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("saved");
        }
        catch (Exception e) { L("AMBIENT FILL ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/36 Debug Lighting State")]
    public static void DebugLightingState()
    {
        SB = new StringBuilder();
        L("ambientMode=" + RenderSettings.ambientMode + " ambientLight=" + RenderSettings.ambientLight + " ambientIntensity=" + RenderSettings.ambientIntensity);
        L("skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "null") + " defaultReflectionMode=" + RenderSettings.defaultReflectionMode + " reflectionIntensity=" + RenderSettings.reflectionIntensity);
        L("LightmapSettings.lightmaps=" + (LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : 0));
        foreach (var lm in LightmapSettings.lightmaps ?? new LightmapData[0])
            L("  lm color=" + (lm.lightmapColor ? lm.lightmapColor.name + " " + lm.lightmapColor.width : "null") + " dir=" + (lm.lightmapDir ? lm.lightmapDir.name : "null"));
        L("lightmapping.lightingDataAsset=" + (Lightmapping.lightingDataAsset != null ? Lightmapping.lightingDataAsset.name : "null"));
        L("lightmapping.lightingSettings=" + (Lightmapping.lightingSettings != null ? Lightmapping.lightingSettings.name : "null"));
        var visual = GameObject.Find("Lab_BSL2_Model/Visual");
        int li = 0, noLm = 0, n = 0;
        foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            n++;
            if (r.lightmapIndex >= 0 && r.lightmapIndex < 65000) li++; else noLm++;
        }
        L("renderers=" + n + " lightmapped=" + li + " notLightmapped=" + noLm);
        foreach (var tr in new[] { "Shell/Shell_Walls", "Furniture/Furniture_Benches", "Shell/Shell_LightPanels" })
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/" + tr);
            if (go == null) continue;
            var r = go.GetComponent<MeshRenderer>();
            var mf = go.GetComponent<MeshFilter>();
            L(tr + " lightmapIndex=" + r.lightmapIndex + " scaleOffset=" + r.lightmapScaleOffset + " uv2len=" + (mf.sharedMesh.uv2 != null ? mf.sharedMesh.uv2.Length : 0) + " mats=" + r.sharedMaterials.Length);
            foreach (var m in r.sharedMaterials)
                L("   mat " + m.name + " base=" + m.GetColor("_BaseColor") + " _EMISSION kw=" + m.IsKeywordEnabled("_EMISSION") + " emisColor=" + m.GetColor("_EmissionColor"));
        }
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
        if (ls != null)
            L("LS: res=" + ls.lightmapResolution + " maxSize=" + ls.lightmapMaxSize + " comp=" + ls.lightmapCompression + " compress=" + ls.compressLightmaps + " dirMode=" + ls.directionalityMode + " bakedGI=" + ls.bakedGI + " lightmapper=" + ls.lightmapper);
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/35 Bake Status")]
    public static void BakeStatus()
    {
        SB = new StringBuilder();
        try
        {
            L("Lightmapping.isRunning=" + Lightmapping.isRunning);
            int lmCount = 0;
            foreach (var f in Directory.GetFiles("Assets/Scene/Test", "Lightmap-*_comp_light.exr", SearchOption.AllDirectories))
            {
                string fp = f.Replace('\\', '/');
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(fp);
                L("  lightmap " + fp + " " + (tex != null ? tex.width + "x" + tex.height + " fmt=" + tex.graphicsFormat : "not imported") + " " + new FileInfo(f).Length);
                lmCount++;
            }
            L("baked lightmaps=" + lmCount);
            L("lightingDataAsset=" + (Lightmapping.lightingDataAsset != null ? Lightmapping.lightingDataAsset.name : "null"));
            var visual = GameObject.Find("Lab_BSL2_Model/Visual");
            if (visual != null)
            {
                int noUv2 = 0, total = 0;
                foreach (var mf in visual.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.gameObject.activeInHierarchy || mf.sharedMesh == null) continue;
                    total++;
                    if (mf.sharedMesh.uv2 == null || mf.sharedMesh.uv2.Length == 0) noUv2++;
                }
                L("meshes total=" + total + " missingUv2=" + noUv2);
            }
            foreach (var f in Directory.GetFiles("Assets/Scene/Test", "Lightmap-*", SearchOption.AllDirectories))
                L("  file " + f + " " + new FileInfo(f).Length);
            int bakeStatic = 0;
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
                    if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) != 0) bakeStatic++;
            L("ContributeGI renderers=" + bakeStatic);
        }
        catch (Exception e) { L("BAKE STATUS ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/6 Hide Colliders & Hidden Variant Nodes")]
    public static void HideCollidersAndHiddenNodes()
    {
        SB = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        var model = GameObject.Find("Lab_BSL2_Model");
        if (model == null) { L("no Lab_BSL2_Model"); Flush(); return; }
        int changed = 0;
        var col = model.transform.Find("Colliders");
        if (col != null)
        {
            if (col.gameObject.activeSelf) { col.gameObject.SetActive(false); changed++; L("Colliders -> inactive"); }
            foreach (var r in col.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var mc in col.GetComponentsInChildren<MeshCollider>(true)) mc.enabled = false;
        }
        else L("no Colliders child");
        var set = new HashSet<string>(HiddenVariantNames);
        var found = new Dictionary<string, int>();
        foreach (var tr in model.GetComponentsInChildren<Transform>(true))
        {
            if (!set.Contains(tr.name)) continue;
            found[tr.name] = (found.TryGetValue(tr.name, out var c) ? c : 0) + 1;
            if (tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); changed++; }
        }
        L("hidden variant names matched=" + found.Count + "/" + HiddenVariantNames.Length + " objectsChanged=" + changed);
        foreach (var kv in found) L("  " + kv.Key + " x" + kv.Value);
        foreach (var nm in HiddenVariantNames) if (!found.ContainsKey(nm)) L("  (not found in hierarchy) " + nm);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        L("saved");
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/5 Fix DoubleSided Baked Materials (Cull Off)")]
    public static void FixDoubleSidedBaked()
    {
        SB = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        var seen = new HashSet<int>();
        int changed = 0, total = 0;
        foreach (var rootGo in scene.GetRootGameObjects())
        {
            foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.name.EndsWith("_Baked")) continue;
                    if (!seen.Add(m.GetInstanceID())) continue;
                    total++;
                    if (m.HasProperty("_Cull"))
                    {
                        if (Mathf.Abs(m.GetFloat("_Cull") - 0f) > 0.01f)
                        {
                            m.SetFloat("_Cull", 0f);
                            EditorUtility.SetDirty(m);
                        }
                        changed++;
                    }
                    else L("no _Cull property on " + m.name + " shader=" + m.shader.name);
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        L("doubleSided fix: bakedMats=" + total + " cullOffApplied=" + changed);
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/4 Diagnose Renderer Materials")]
    public static void DiagnoseMaterials()
    {
        SB = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        var model = GameObject.Find("Lab_BSL2_Model");
        if (model == null) { L("no Lab_BSL2_Model"); Flush(); return; }
        var rows = new List<string>();
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            string mesh = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "null";
            var sb = new StringBuilder();
            sb.Append(r.name).Append(" | mesh=").Append(mesh).Append(" | ");
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) { sb.Append("[null] "); continue; }
                var emiMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
                sb.Append("[").Append(m.name).Append(" emiMap=").Append(emiMap != null ? emiMap.name : "null")
                  .Append(" emi=").Append(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "-")
                  .Append("] ");
            }
            rows.Add(sb.ToString());
        }
        rows.Sort();
        foreach (var s in rows) L(s);
        L("total renderers=" + rows.Count);
        Flush();
    }

    [MenuItem("Tools/URP/BSL2/3 Log Scene Stats")]
    public static void LogSceneStats()
    {
        SB = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        long tris = 0; int meshes = 0, nullMesh = 0;
        var roots = scene.GetRootGameObjects();
        foreach (var rootGo in roots)
        {
            foreach (var mf in rootGo.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null) { nullMesh++; continue; }
                meshes++;
                int sc = m.subMeshCount;
                for (int s = 0; s < sc; s++) tris += (long)m.GetIndexCount(s) / 3;
            }
        }
        L("scene=" + scene.name + " meshFilters=" + meshes + " nullMesh=" + nullMesh + " totalTris(allSubmeshes)=" + tris);
        foreach (var rootGo in roots)
        {
            foreach (var rp in rootGo.GetComponentsInChildren<ReflectionProbe>(true))
                L("probe " + rp.name + " mode=" + rp.mode + " boxProj=" + rp.boxProjection + " bakedTex=" + (rp.bakedTexture != null ? rp.bakedTexture.name + " " + rp.bakedTexture.width : "null") + " enabled=" + rp.enabled);
            foreach (var l in rootGo.GetComponentsInChildren<Light>(true))
                L("light " + l.name + " type=" + l.type + " intensity=" + l.intensity + " range=" + l.range + " enabled=" + l.enabled);
        }
        Flush();
    }

    [MenuItem("Tools/URP/FFV/2 Log GLB Shaders")]
    public static void LogGlbShaders()
    {
        SB = new StringBuilder();
        foreach (var g in Directory.GetFiles(FFV_MODELS, "*.glb").OrderBy(x => x))
        {
            var rel = g.Replace("\\", "/");
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(rel))
            {
                if (sub == null) continue;
                if (sub is Material m)
                    L(Path.GetFileName(rel) + " :: MAT " + m.name + " -> " + (m.shader == null ? "null" : m.shader.name));
            }
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(rel))
                if (sub is Shader sh)
                    L(Path.GetFileName(rel) + " :: SHADER " + sh.name);
        }
        // 检查 glTFast URP shadergraph 是否存在
        foreach (var guidPath in AssetDatabase.FindAssets("glTF-pbrMetallicRoughness t:ShaderGraphAsset"))
        {
            var p = AssetDatabase.GUIDToAssetPath(guidPath);
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(p);
            L("graph asset " + p + " -> shader=" + (sh == null ? "null" : sh.name));
        }
        var f1 = Shader.Find("glTF/PbrMetallicRoughness");
        var f2 = Shader.Find("glTF/pbrMetallicRoughness");
        var f3 = Shader.Find("Universal Render Pipeline/Lit");
        L("Shader.Find: glTF/PbrMetallicRoughness=" + (f1 ? f1.name : "null") + " ; glTF/pbrMetallicRoughness=" + (f2 ? f2.name : "null") + " ; URP/Lit=" + (f3 ? f3.name : "null"));

        // 逐个 GLB 检查 prefab 的 MeshFilter / 材质引用是否有效
        foreach (var g in Directory.GetFiles(FFV_MODELS, "*.glb").OrderBy(x => x))
        {
            var rel = g.Replace("\\", "/");
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(rel);
            if (go == null) { L(Path.GetFileName(rel) + " :: mainGO null"); continue; }
            int rends = 0, nullMesh = 0, nullMat = 0;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                rends++;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) nullMesh++;
                foreach (var m in mr.sharedMaterials) if (m == null) nullMat++;
            }
            L(Path.GetFileName(rel) + " :: GO=" + go.name + " renderers=" + rends + " nullMesh=" + nullMesh + " nullMat=" + nullMat);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in mr.sharedMaterials)
                    if (m != null) { L("   " + mr.name + " mat=" + m.name + " shader=" + (m.shader == null ? "null" : m.shader.name) + " support=" + (m.shader != null && m.shader.isSupported)); break; }
        }
        Flush();
    }

    [MenuItem("Tools/URP/FFV/3 Reopen Lab_BSL2")]
    public static void ReopenBSL2()
    {
        SaveIfDirty();
        EditorSceneManager.OpenScene(BSL2_SCENE, OpenSceneMode.Single);
    }
}
#endif
