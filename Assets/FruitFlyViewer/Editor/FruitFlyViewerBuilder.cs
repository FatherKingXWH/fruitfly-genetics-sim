using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 生成「高精度果蝇模型预览」场景：FruitFly_closeup_anim.fbx（带 Idle/Walk/Wingbeat 骨骼动画）
/// + 环绕/缩放/平移相机 + 动画切换 UGUI 控件。
/// 菜单：FruitFlyViewer/Rebuild Viewer Scene；FruitFlyViewer/Capture Preview。
/// </summary>
public static class FruitFlyViewerBuilder
{
    const string FBX = "Assets/FruitFlyViewer/Art/FruitFly_closeup_anim.fbx";
    const string CTRL = "Assets/FruitFlyViewer/FruitFlyViewer.controller";
    const string SCENE = "Assets/FruitFlyViewer/Scenes/FruitFlyViewer.unity";
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/viewer_build_log.txt";
    const string PREVIEW = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/viewer_preview.png";
    const string FONT = "Assets/ScriptLibrary/Font_simhei/simhei SDF.asset";
    const string ROUND = "Assets/FruitFly01/Art/Previews/rounded_8.png";

    static TMP_FontAsset FONT_ASSET;
    static Sprite ROUND_SPRITE;
    static StringBuilder LOG_BUF = new StringBuilder();

    static readonly Color INK = new Color32(0xF2, 0xF5, 0xFA, 255);
    static readonly Color SUB = new Color32(0x9A, 0xA6, 0xB8, 255);
    static readonly Color LINE = new Color32(0x3A, 0x46, 0x58, 255);
    static readonly Color BG = new Color32(0x1B, 0x20, 0x28, 255);
    static readonly Color BTN_BG = new Color32(0x2A, 0x33, 0x41, 255);
    static readonly Color BTN_TXT = new Color32(0xE6, 0xEC, 0xF5, 255);
    const string MAT_DIR = "Assets/FruitFlyViewer/Art/Materials";
    const string MODELS_DIR = "Assets/FruitFlyViewer/Models";

    // 10 个高精度性状模型（6 个原始 + 4 个由二进制贴图补丁合成）
    static readonly string[] MODEL_FILES = {
        "野生型灰身红眼长翅雌", "野生型灰身红眼长翅雄",
        "红眼残翅雌", "红眼残翅雄",
        "白眼长翅雌", "白眼长翅雄",
        "白眼残翅雌", "白眼残翅雄",
        "黑檀体红眼长翅雌", "黑檀体红眼长翅雄",
    };
    static readonly string[] MODEL_LABELS = {
        "野生型灰身红眼长翅 · 雌", "野生型灰身红眼长翅 · 雄",
        "红眼残翅 · 雌", "红眼残翅 · 雄",
        "白眼长翅 · 雌", "白眼长翅 · 雄",
        "白眼残翅 · 雌", "白眼残翅 · 雄",
        "黑檀体红眼长翅 · 雌", "黑檀体红眼长翅 · 雄",
    };

    [MenuItem("FruitFlyViewer/Rebuild Viewer Scene")]
    public static void Build()
    {
        LOG_BUF = new StringBuilder();
        try
        {
            FONT_ASSET = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT);
            ROUND_SPRITE = AssetDatabase.LoadAssetAtPath<Sprite>(ROUND);
            if (FONT_ASSET == null) Log("WARN font missing: " + FONT);
            if (ROUND_SPRITE == null) Log("WARN rounded sprite missing: " + ROUND);

            ConfigureModelImporter();
            var controller = BuildAnimatorController();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLighting();
            var view = BuildUI(null);
            var modelRoot = BuildModel(controller, view);
            var cam = BuildCamera(modelRoot.transform);
            ApplyUrpSetup(cam);
            view.orbit = cam.GetComponent<FruitFlyOrbitCamera>();
            view.modelHost = modelRoot.transform;
            EditorUtility.SetDirty(view);

            Directory.CreateDirectory(Path.GetDirectoryName(SCENE));
            EditorSceneManager.SaveScene(scene, SCENE);
            AddSceneToBuildSettings(SCENE);

            // 预览渲染（编辑态灯光/相机已布置好，orbit 参数手动套到相机上）
            ApplyOrbitToCamera(cam.gameObject);
            CaptureCamera(cam, 1280, 720, PREVIEW);
            // 清除 Editor 预览实例，避免保存进场景后与 Play 实例叠加
            while (modelRoot.transform.childCount > 0)
                UnityEngine.Object.DestroyImmediate(modelRoot.transform.GetChild(0).gameObject);
            Log("cleaned preview instances, childCount=" + modelRoot.transform.childCount);
            view.modelHost = modelRoot.transform;
            EditorUtility.SetDirty(view);

            AssetDatabase.SaveAssets();
            Log("BUILD OK scene=" + SCENE);
            Debug.Log("[FruitFlyViewer] BUILD OK");
        }
        catch (Exception e)
        {
            Log("BUILD ERROR: " + e);
            Debug.LogError("[FruitFlyViewer] " + e);
        }
        WriteLog();
    }

    [MenuItem("FruitFlyViewer/Diagnose Open Scenes")]
    public static void DiagnoseScenes()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var sc = SceneManager.GetSceneAt(i);
            sb.AppendLine("[FFV] scene[" + i + "] path=" + sc.path + " name=" + sc.name + " loaded=" + sc.isLoaded + " dirty=" + sc.isDirty + " roots=" + sc.rootCount);
        }
        sb.AppendLine("[FFV] active=" + SceneManager.GetActiveScene().path);
        Debug.Log(sb.ToString());
    }

    [MenuItem("FruitFlyViewer/Environment/Keep Only Viewer Scene")]
    public static void KeepOnlyViewerScene()
    {
        // 仅关闭额外叠加加载的场景，不保存/不删除任何文件；若有未保存修改则跳过并提示
        var active = SceneManager.GetActiveScene();
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var sc = SceneManager.GetSceneAt(i);
            if (sc.path == active.path) continue;
            if (sc.isDirty)
            {
                Debug.LogWarning("[FFV] skip closing dirty scene: " + sc.path);
                continue;
            }
            if (sc.isLoaded) EditorSceneManager.CloseScene(sc, true);
            Debug.Log("[FFV] closed extra scene: " + sc.path);
        }
    }

    [MenuItem("FruitFlyViewer/Environment/Open Viewer Scene (Single)")]
    public static void OpenViewerSceneSingle()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
    }

    [MenuItem("FruitFlyViewer/Capture Preview")]
    public static void CapturePreview()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogWarning("[FruitFlyViewer] no Main Camera in active scene"); return; }
        // 编辑态：把当前场景相机按 orbit 初始参数摆好再渲染
        var orbit = cam.GetComponent<FruitFlyOrbitCamera>();
        if (orbit != null)
        {
            orbit.yaw = 35f; orbit.pitch = 16f; orbit.distance = 4.0f;
        }
        ApplyOrbitToCamera(cam.gameObject);
        CaptureCamera(cam, 1280, 720, PREVIEW);
        Debug.Log("[FruitFlyViewer] preview saved: " + PREVIEW);
    }

    // ---------------- 导入设置 ----------------
    static void ConfigureModelImporter()
    {
        AssetDatabase.ImportAsset(FBX, ImportAssetOptions.ForceUpdate);
        var mi = AssetImporter.GetAtPath(FBX) as ModelImporter;
        if (mi == null) throw new Exception("ModelImporter not found: " + FBX);

        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = true;
        mi.importBlendShapes = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.optimizeGameObjects = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.SaveAndReimport();

        // 第一遍导入后取默认 take 列表 -> 全部设循环并重命名保持一致
        mi = AssetImporter.GetAtPath(FBX) as ModelImporter;
        var clips = mi.defaultClipAnimations;
        if (clips != null && clips.Length > 0)
        {
            foreach (var c in clips)
            {
                int bar = c.name.LastIndexOf('|');
                if (bar >= 0) c.name = c.name.Substring(bar + 1);
                c.loopTime = true;
                c.loopPose = true;
                c.lockRootRotation = false;
                c.lockRootHeightY = false;
                c.lockRootPositionXZ = false;
                c.keepOriginalPositionY = true;
                c.keepOriginalOrientation = true;
            }
            mi.clipAnimations = clips;
            mi.SaveAndReimport();
            foreach (var c in clips) Log("clip: " + c.name + " [" + c.firstFrame + ".." + c.lastFrame + "] loop=" + c.loopTime);
        }
        else Log("WARN no default clip animations found in FBX");
    }

    static AnimatorController BuildAnimatorController()
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToList();
        Log("clips loaded: " + string.Join(", ", all.Select(c => c.name + "(" + c.length.ToString("F2") + "s)")));

        if (File.Exists(CTRL)) AssetDatabase.DeleteAsset(CTRL);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CTRL);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = null;
        foreach (var clip in all)
        {
            var st = sm.AddState(clip.name);
            st.motion = clip;
            // writeDefaults=true：clip 未覆盖的骨骼（如 Walk 时的翅膀）回到默认姿态，
            // 否则会残留上一个 clip（Wingbeat）的最后一帧姿态。
            st.writeDefaultValues = true;
            if (clip.name == "Idle") idleState = st;
        }
        if (idleState != null) sm.defaultState = idleState;
        else if (sm.states.Length > 0) sm.defaultState = sm.states[0].state;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ---------------- 场景搭建 ----------------
    static void BuildLighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.sun = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.34f, 0.39f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.20f, 0.23f, 0.28f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.10f, 0.11f);
        RenderSettings.fog = false;

        var key = NewLight("Key Light", new Vector3(48f, -35f, 0f), new Color(1f, 0.96f, 0.9f), 1.35f, true);
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.6f;
        key.shadowBias = 0.03f;
        key.shadowNormalBias = 0.25f;

        var fill = NewLight("Fill Light", new Vector3(22f, 140f, 0f), new Color(0.80f, 0.89f, 1f), 0.55f, false);
        var rim = NewLight("Rim Light", new Vector3(18f, 205f, 0f), new Color(0.92f, 0.96f, 1f), 0.9f, false);
    }

    static Light NewLight(string name, Vector3 euler, Color color, float intensity, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.rotation = Quaternion.Euler(euler);
        var l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = color;
        l.intensity = intensity;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    static GameObject BuildModel(AnimatorController controller, FruitFlyViewerView view)
    {
        var root = new GameObject("FruitFlyModel");
        root.transform.position = Vector3.zero;
        // 朝向：让头朝画面左前方（横轴为体长），绕 Y 摆一点更好看
        root.transform.rotation = Quaternion.Euler(0f, -20f, 0f);

        var prefabs = new List<GameObject>();
        var labels = new List<string>();
        for (int i = 0; i < MODEL_FILES.Length; i++)
        {
            string path = MODELS_DIR + "/" + MODEL_FILES[i] + ".glb";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                go = AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
            if (go == null)
            {
                Log("WARN model prefab missing: " + path);
                continue;
            }
            prefabs.Add(go);
            labels.Add(MODEL_LABELS[i]);
            Log("model[" + prefabs.Count + "] " + MODEL_FILES[i] + " -> " + go.name);
        }
        if (prefabs.Count == 0) throw new Exception("no GLB model prefabs found in " + MODELS_DIR);

        view.modelPrefabs = prefabs.ToArray();
        view.modelLabels = labels.ToArray();
        view.modelHost = root.transform;
        view.ShowModel(0);
        Log("view models bound: " + prefabs.Count);
        return root;
    }

    // ---------------- 材质调校（高精度源材质是 Standard 无光泽；翅膜需双面 + 提亮） ----------------
    static void ApplyViewerMaterials(GameObject model)
    {
        if (!AssetDatabase.IsValidFolder(MAT_DIR))
        {
            if (!AssetDatabase.IsValidFolder("Assets/FruitFlyViewer/Art")) AssetDatabase.CreateFolder("Assets/FruitFlyViewer", "Art");
            AssetDatabase.CreateFolder("Assets/FruitFlyViewer/Art", "Materials");
        }
        var wingShader = Shader.Find("FruitFly/Wing");
        if (wingShader == null) wingShader = Shader.Find("Standard");
        var cache = new Dictionary<Material, Material>();
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var m = src[i];
                if (m == null) continue;
                if (!cache.TryGetValue(m, out var outMat))
                {
                    outMat = CreateOrUpdateMaterial(m.name, wingShader);
                    cache[m] = outMat;
                }
                dst[i] = outMat;
            }
            r.sharedMaterials = dst;
        }
        Log("materials applied: " + cache.Count + " -> " + string.Join(", ", cache.Keys.Select(k => k.name)));
    }

    static Material CreateOrUpdateMaterial(string srcName, Shader wingShader)
    {
        string path = MAT_DIR + "/FFV_" + srcName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Standard");
        Color col = new Color(0.8f, 0.8f, 0.8f, 1f);
        float smooth = 0.28f; float metal = 0f; Color emission = Color.black;
        switch (srcName)
        {
            case "body": col = new Color(0.82f, 0.63f, 0.38f); smooth = 0.32f; break;
            case "lower": col = new Color(0.75f, 0.55f, 0.31f); smooth = 0.30f; break;
            case "base": col = new Color(0.70f, 0.50f, 0.27f); smooth = 0.30f; break;
            case "red": col = new Color(0.84f, 0.06f, 0.04f); smooth = 0.72f; emission = new Color(0.06f, 0.004f, 0.002f); break;
            case "brown": col = new Color(0.24f, 0.11f, 0.05f); smooth = 0.35f; break;
            case "bristle-brown": col = new Color(0.09f, 0.05f, 0.02f); smooth = 0.25f; break;
            case "black":
            case "Fly_Black": col = new Color(0.05f, 0.045f, 0.04f); smooth = 0.30f; break;
            case "ocelli": col = new Color(0.20f, 0.08f, 0.03f); smooth = 0.45f; break;
            case "membrane":
                shader = wingShader;
                col = new Color(0.76f, 0.85f, 0.95f);
                emission = new Color(0.05f, 0.08f, 0.12f);
                smooth = 0.55f;
                break;
        }
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        if (mat.shader != shader) mat.shader = shader;
        mat.color = col;
        if (shader.name == "Standard")
        {
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_EmissionColor"))
            {
                if (emission.maxColorComponent > 0.0001f) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission); }
                else { mat.DisableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); }
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
        }
        else
        {
            if (mat.HasProperty("_Emission")) mat.SetColor("_Emission", emission);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Camera BuildCamera(Transform target)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BG;
        cam.fieldOfView = 32f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100f;
        cam.allowHDR = false;
        cam.allowMSAA = true;
        // 不加 AudioListener：运行期 SKFramework 预制体自带一个（UI Camera 上），
        // 再加会报 "There are 2 audio listeners in the scene"。

        var orbit = go.AddComponent<FruitFlyOrbitCamera>();
        orbit.target = target;
        orbit.yaw = 35f;
        orbit.pitch = 16f;
        orbit.distance = 4.0f;
        orbit.minDistance = 1.6f;
        orbit.maxDistance = 10f;
        orbit.autoRotate = true;
        orbit.autoRotateSpeed = 10f;
        orbit.autoRotateResumeDelay = 3f;

        ApplyOrbitToCamera(go);
        return cam;
    }

    /// <summary>URP 生效时：相机后处理数据 + ACES 全局 Volume + 背景预补偿 + 启动守卫（重建场景后保持 URP 正常显示）。</summary>
    static void ApplyUrpSetup(Camera cam)
    {
        if (GraphicsSettings.currentRenderPipeline == null) return;
        var data = cam.GetUniversalAdditionalCameraData();
        if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderShadows = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        // ACES 压暗暗部：背景色预补偿，最终输出仍为原设计 #1B2028
        cam.backgroundColor = new Color(0.233f, 0.260f, 0.290f, 1f);
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/URP/FFV_PostProfile.asset");
        if (prof != null)
        {
            var vgo = new GameObject("FFV_PostVolume");
            var v = vgo.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 10f; v.weight = 1f; v.sharedProfile = prof;
        }
        if (GameObject.Find("FFV_StartupGuard") == null)
            new GameObject("FFV_StartupGuard").AddComponent<FruitFlyStartupGuard>();
    }

    static void ApplyOrbitToCamera(GameObject camGo)
    {
        var orbit = camGo.GetComponent<FruitFlyOrbitCamera>();
        if (orbit == null) return;
        Vector3 pivot = orbit.target != null ? orbit.target.position : Vector3.zero;
        Quaternion rot = Quaternion.Euler(orbit.pitch, orbit.yaw, 0f);
        camGo.transform.rotation = rot;
        camGo.transform.position = pivot - rot * Vector3.forward * orbit.distance;
    }

    // ---------------- UGUI ----------------
    static FruitFlyViewerView BuildUI(FruitFlyOrbitCamera orbit)
    {
        // 不新建 EventSystem：运行期 SKFramework 预制体自带 EventSystem（Main.Init 自动实例化），
        // 场景里再放一个会报 "There are 2 event systems in the scene"。

        // Canvas
        var canvasGo = new GameObject("ViewerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var view = canvasGo.AddComponent<FruitFlyViewerView>();

        // 标题（左上）
        Txt(canvasGo.transform, "Title", "高精度果蝇性状模型", 48, 36, 620, 56, 42, INK, TextAlignmentOptions.MidlineLeft);
        Txt(canvasGo.transform, "Hint",
            "左键拖拽旋转  ·  右键拖拽平移  ·  滚轮缩放  ·  ← / → 或 Q / E 切换性状  ·  A 自动旋转  ·  R 重置视角",
            48, 98, 1350, 32, 21, SUB, TextAlignmentOptions.MidlineLeft);

        // 当前模型名（移到顶部右上，与标题同一行区间，互不重叠）
        var nameGo = new GameObject("ModelName", typeof(RectTransform));
        nameGo.transform.SetParent(canvasGo.transform, false);
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(1, 1); nameRt.anchorMax = new Vector2(1, 1);
        nameRt.pivot = new Vector2(1, 1);
        nameRt.anchoredPosition = new Vector2(-48, -36);
        nameRt.sizeDelta = new Vector2(820, 56);
        var nameTmp = nameGo.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) nameTmp.font = FONT_ASSET;
        nameTmp.fontSize = 28; nameTmp.color = INK;
        nameTmp.text = "野生型灰身红眼长翅 · 雌   (1/10)";
        nameTmp.alignment = TextAlignmentOptions.MidlineRight;
        nameTmp.raycastTarget = false; nameTmp.enableWordWrapping = false;
        view.labelModelName = nameTmp;

        // 自动旋转按钮（移到右上第二行，避免与提示文字和模型名重叠）
        var rotGo = new GameObject("Btn_AutoRotate", typeof(RectTransform), typeof(Image));
        rotGo.transform.SetParent(canvasGo.transform, false);
        var rotRt = rotGo.GetComponent<RectTransform>();
        rotRt.anchorMin = new Vector2(1, 1); rotRt.anchorMax = new Vector2(1, 1);
        rotRt.pivot = new Vector2(1, 1);
        rotRt.anchoredPosition = new Vector2(-48, -108);
        rotRt.sizeDelta = new Vector2(228, 44);
        var rotImg = rotGo.GetComponent<Image>();
        rotImg.color = BTN_BG; rotImg.raycastTarget = true;
        if (ROUND_SPRITE != null) { rotImg.sprite = ROUND_SPRITE; rotImg.type = Image.Type.Sliced; }
        AddOutline(rotGo, LINE, 1f);
        view.btnAutoRotate = rotGo.AddComponent<Button>();
        view.btnAutoRotate.targetGraphic = rotImg;
        var rotLbl = new GameObject("Label", typeof(RectTransform));
        rotLbl.transform.SetParent(rotGo.transform, false);
        var rotLrt = rotLbl.GetComponent<RectTransform>();
        rotLrt.anchorMin = Vector2.zero; rotLrt.anchorMax = Vector2.one;
        rotLrt.offsetMin = Vector2.zero; rotLrt.offsetMax = Vector2.zero;
        var rotTmp = rotLbl.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) rotTmp.font = FONT_ASSET;
        rotTmp.fontSize = 22; rotTmp.color = BTN_TXT; rotTmp.text = "自动旋转：开";
        rotTmp.alignment = TextAlignmentOptions.Midline;
        rotTmp.raycastTarget = false; rotTmp.enableWordWrapping = false;
        view.labelAutoRotate = rotTmp;

        // 左右切换按钮（画面两侧中部）
        view.btnPrevModel = MakeSideButton(canvasGo.transform, "Btn_PrevModel", "上一个", 0, 56, 96, 96, out _);
        view.btnNextModel = MakeSideButton(canvasGo.transform, "Btn_NextModel", "下一个", 1, 56, 96, 96, out _);

        // 底部性状表：5 行 × 2 列（雌/雄），项目所需全部 10 种组合，点击即切换
        BuildTraitTable(canvasGo.transform, view);

        view.orbit = orbit;
        return view;
    }

    static void BuildTraitTable(Transform canvas, FruitFlyViewerView view)
    {
        // 一行放两个性状组合，总高约原来的 1/3，贴底不挡模型
        const float panelW = 1000f, panelH = 94f, bottomY = 10f;
        var panel = new GameObject("TraitTable", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0f); prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0, bottomY);
        prt.sizeDelta = new Vector2(panelW, panelH);
        var pimg = panel.GetComponent<Image>();
        pimg.color = new Color(0.106f, 0.133f, 0.176f, 0.94f);
        pimg.raycastTarget = false;
        if (ROUND_SPRITE != null) { pimg.sprite = ROUND_SPRITE; pimg.type = Image.Type.Sliced; }
        AddOutline(panel, LINE, 1f);

        string[] combos = {
            "野生型灰身红眼长翅", "灰身红眼残翅", "灰身白眼长翅", "灰身白眼残翅", "黑檀体红眼长翅"
        };
        var btns = new Button[10];
        for (int r = 0; r < 3; r++)
        {
            float rowTop = 8 + r * 28;
            for (int c = 0; c < 2; c++)
            {
                int comboIdx = r * 2 + c;
                if (comboIdx >= combos.Length) continue;
                float gx = 14 + c * 492;
                TxtOn(panel.transform, "RowLabel_" + comboIdx, combos[comboIdx], gx, rowTop, 296, 24, 16, INK, TextAlignmentOptions.MidlineLeft);
                for (int s = 0; s < 2; s++)
                {
                    int modelIdx = comboIdx * 2 + s;
                    btns[modelIdx] = MakeTableCell(panel.transform, "Trait_" + modelIdx, s == 0 ? "雌" : "雄",
                        gx + 300 + s * 94, rowTop, 88, 24, modelIdx, view);
                }
            }
        }
        view.traitButtons = btns;
    }

    static Button MakeTableCell(Transform panel, string name, string label, float x, float rowTop, float w, float h,
        int modelIdx, FruitFlyViewerView view)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(panel, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -rowTop);
        rt.sizeDelta = new Vector2(w, h);
        var img = go.GetComponent<Image>();
        img.color = BTN_BG; img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var lg = new GameObject("Label", typeof(RectTransform));
        lg.transform.SetParent(go.transform, false);
        var lrt = lg.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lg.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = 20; t.color = BTN_TXT; t.text = label;
        t.alignment = TextAlignmentOptions.Midline;
        t.raycastTarget = false; t.enableWordWrapping = false;
        return btn;
    }

    static TextMeshProUGUI TxtOn(Transform parent, string name, string text, float x, float top, float w, float h,
        float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -top);
        rt.sizeDelta = new Vector2(w, h);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = size; t.color = color; t.text = text;
        t.alignment = align; t.raycastTarget = false; t.enableWordWrapping = false;
        return t;
    }

    static Button MakeSideButton(Transform canvas, string name, string label, int side, float margin, float w, float h,
        out TMP_Text labelOut)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(side, 0.5f);
        rt.anchorMax = new Vector2(side, 0.5f);
        rt.pivot = new Vector2(side == 0 ? 0f : 1f, 0.5f);
        rt.anchoredPosition = new Vector2(side == 0 ? margin : -margin, 0f);
        rt.sizeDelta = new Vector2(w, h);
        var img = go.GetComponent<Image>();
        img.color = BTN_BG;
        img.raycastTarget = true;
        if (ROUND_SPRITE != null) { img.sprite = ROUND_SPRITE; img.type = Image.Type.Sliced; }
        AddOutline(go, LINE, 1f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var lg = new GameObject("Label", typeof(RectTransform));
        lg.transform.SetParent(go.transform, false);
        var lrt = lg.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lg.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = 22;
        t.color = BTN_TXT;
        t.text = label;
        t.alignment = TextAlignmentOptions.Midline;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        labelOut = t;
        return btn;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, float x, float y, float w, float h,
        float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = size;
        t.color = color;
        t.text = text;
        t.alignment = align;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        return t;
    }

    static TextMeshProUGUI TxtBottom(Transform parent, string name, string text, float y, float w, float h,
        float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, y);
        rt.sizeDelta = new Vector2(w, h);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = size;
        t.color = color;
        t.text = text;
        t.alignment = TextAlignmentOptions.Midline;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        return t;
    }

    static void AddOutline(GameObject go, Color color, float dist)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(dist, -dist);
        o.useGraphicAlpha = true;
    }

    static Button MakeButton(RectTransform bar, string name, string label, float x, float y, float w, float h,
        out TMP_Text labelOut)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(bar, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);

        var img = go.GetComponent<Image>();
        img.color = BTN_BG;
        img.raycastTarget = true;
        if (ROUND_SPRITE != null) { img.sprite = ROUND_SPRITE; img.type = Image.Type.Sliced; }
        AddOutline(go, LINE, 1f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.22f, 1.26f, 1.32f, 1f);
        cb.pressedColor = new Color(0.82f, 0.86f, 0.92f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        // 文字铺满按钮并垂直/水平居中
        var lg = new GameObject("Label", typeof(RectTransform));
        lg.transform.SetParent(go.transform, false);
        var lrt = lg.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var t = lg.AddComponent<TextMeshProUGUI>();
        if (FONT_ASSET != null) t.font = FONT_ASSET;
        t.fontSize = 22;
        t.color = BTN_TXT;
        t.text = label;
        t.alignment = TextAlignmentOptions.Midline;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        labelOut = t;
        return btn;
    }

    static void AddSceneToBuildSettings(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Any(s => s.path == scenePath))
        {
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Log("added to build settings: " + scenePath);
        }
    }

    static void CaptureCamera(Camera cam, int w, int h, string file)
    {
        var rt = new RenderTexture(w, h, 24);
        rt.antiAliasing = 4;
        var prevTarget = cam.targetTexture;
        var prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        Log("preview saved: " + file);
    }

    static void Log(string s) { LOG_BUF.AppendLine(s); Debug.Log("[FruitFlyViewer] " + s); }

    static void WriteLog()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LOG));
            File.WriteAllText(LOG, LOG_BUF.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e) { Debug.LogError("[FruitFlyViewer] log write failed: " + e.Message); }
    }
}
