using SK.Framework.UI;
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 按 Figma「01 主界面与系统设置」#2603:228 生成 SKFramework UIView 预制体。
/// 落地形式遵循工程与官方约定：
///   - 4 个 UIView 子类脚本 + 4 个同名预制体放 Resources/UI/，由 Main.UI 按类型名加载；
///   - 根节点无 Canvas（由 UIComponent 挂到对应 ViewLevel 层级）；
///   - TMP（TextMeshProUGUI + simhei SDF），颜色字号统一从 FruitFly01Theme 资产取；
///   - 顶层元素用锚点适配（1280x720 下与 Figma 像素一致，其他宽高比不挤在左上角）；
///   - 复用 MainView.prefab 的 UIView 动画/音效事件配置（官方 AnimationEvent 钩子）。
/// 坐标系：Figma 左上原点、y 向下，参考画布 1280x720。
/// </summary>
public static class FruitFly01Builder
{
    const string ROOT = "Assets/FruitFly01";
    const string ICON_DIR = ROOT + "/Art/Icons";
    const string PREVIEW_DIR = ROOT + "/Art/Previews";
    const string RES_UI = "Assets/Resources/UI";
    const string RES_THEME_DIR = "Assets/Resources/FruitFly01";
    const string THEME_PATH = RES_THEME_DIR + "/FruitFly01Theme.asset";
    const string TEMPLATE_VIEW = RES_UI + "/MainView.prefab";
    const string FONT_SDF = "Assets/ScriptLibrary/Font_simhei/simhei SDF.asset";
    const string LOG_PATH = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/fruitfly01_build_log.txt";

    static readonly string[] VIEW_NAMES =
    {
        "FruitFly01MainMenuView", "FruitFly01SettingsView", "FruitFly01LoadingView", "FruitFly01LoadFailedView",
        "FruitFly01CognitiveView"
    };

    static FruitFly01Theme THEME;
    static GameObject BUILD_CANVAS;
    static TMP_FontAsset F_REG, F_MED;
    static Sprite S_EXIT, S_FULL, S_SET, S_KNOB;
    static Sprite S_CARD, S_PRE_LIFE, S_PRE_DEV, S_PRE_CHR;

    enum Anchor { TopLeft, TopRight, Center, TopCenter }
    // 生成基准必须与运行时框架 CanvasScaler 一致：SKFramework.prefab = 1920x1080 / MatchWidth(0)。
    // Figma 设计稿是 1280x720；所有设计坐标/尺寸/字号在 R()/RA()/T() 入口统一乘 SCALE 换算到框架基准。
    // 这样 16:9 系列分辨率（逻辑画布恒 1920x1080）下位置与字号精确对齐设计稿。
    const float SCALE = 1.5f;                    // 1920/1280 = 1080/720
    const float REF_W = 1920f, REF_H = 1080f;    // = 1280*SCALE, 720*SCALE

    class Refs
    {
        public Button cognitive, simulation, exit, fullscreen, settings;
        public Button settingsBack, newSave;
        public Toggle togMusic, togSfx, togVoice;
        public Slider sldMusic, sldSfx, sldVoice, sldLoading;
        public TMP_Text pctMusic, pctSfx, pctVoice;
        public Button retry, failBack, loadingBack;
        public TMP_Text failReason;
    }

    [MenuItem("FruitFly01/Clean Scene Objects")]
    public static void CleanScene()
    {
        int n = 0;
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>())
        {
            bool match = go.name.StartsWith("FruitFly01_UIRoot") || go.name == "FruitFly01_UIRoot_Preview"
                      || go.name == "FruitFly01_PreviewCanvas" || Array.IndexOf(VIEW_NAMES, go.name) >= 0;
            if (!match) continue;
            UnityEngine.Object.DestroyImmediate(go);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[FruitFly01] cleaned " + n + " scene object(s)");
    }

    [MenuItem("FruitFly01/Build 01 UI")]
    public static void Build()
    {
        var log = new StringBuilder();
        try
        {
            EnsureAssets();
            log.AppendLine("assets: theme/TMP font/sprites loaded");
            BUILD_CANVAS = NewBuildCanvas();

            var menus = BuildMenu(false);
            var settings = BuildMenu(true);
            var loading = BuildLoading();
            var failed = BuildLoadFailed();
            var cognitive = BuildCognitive();
            var views = new RectTransform[] { menus, settings, loading, failed, cognitive };
            log.AppendLine("5 views built (TMP)");

            ValidateAll(views, log);
            ValidateInteraction(settings, log);
            NegativeSelfTest(log);

            SaveView(menus, "FruitFly01MainMenuView");
            SaveView(settings, "FruitFly01SettingsView");
            SaveView(loading, "FruitFly01LoadingView");
            SaveView(failed, "FruitFly01LoadFailedView");
            SaveView(cognitive, "FruitFly01CognitiveView");
            log.AppendLine("prefabs saved to " + RES_UI);

            if (BUILD_CANVAS != null) UnityEngine.Object.DestroyImmediate(BUILD_CANVAS);
            BUILD_CANVAS = null;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[FruitFly01] BUILD OK (temp views destroyed)");
        }
        catch (Exception e)
        {
            log.AppendLine("BUILD ERROR: " + e);
            Debug.LogError("[FruitFly01] " + e);
        }
        WriteLog(log.ToString());
    }

    // ---------------- 资源 ----------------
    static void EnsureAssets()
    {
        if (!AssetDatabase.IsValidFolder(RES_THEME_DIR))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.CreateFolder("Assets/Resources", "FruitFly01");
        }
        THEME = AssetDatabase.LoadAssetAtPath<FruitFly01Theme>(THEME_PATH);
        if (THEME == null)
        {
            THEME = ScriptableObject.CreateInstance<FruitFly01Theme>();
            AssetDatabase.CreateAsset(THEME, THEME_PATH);
            logThemeCreated = true;
        }
        F_REG = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_SDF);
        F_MED = F_REG;
        THEME.fontRegular = F_REG;
        THEME.fontMedium = F_MED;
        // 用户 2026-12-16 定版：遮罩更不透明（0.16 + 0.20 = 0.36），射线由 Mask 自身拦截。
        THEME.mask = new Color(0f, 0f, 0f, 0.36f);
        if (F_REG == null) Debug.LogError("[FruitFly01] TMP SDF font missing: " + FONT_SDF);
        EditorUtility.SetDirty(THEME);

        S_EXIT = Icon("icon_exit");
        S_FULL = Icon("icon_fullscreen");
        S_SET = Icon("icon_settings");
        S_KNOB = Icon("handle_dot");
        S_CARD = PreviewSprite("rounded_8", true);
        S_PRE_LIFE = PreviewSprite("preview_lifecycle");
        S_PRE_DEV = PreviewSprite("preview_device");
        S_PRE_CHR = PreviewSprite("preview_chromosome");
        AssetDatabase.SaveAssets();
    }
    static bool logThemeCreated;

    static Sprite Icon(string name)
    {
        string p = ICON_DIR + "/" + name + ".png";
        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti != null && ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    static Sprite PreviewSprite(string name, bool sliced = false)
    {
        string p = PREVIEW_DIR + "/" + name + ".png";
        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti != null)
        {
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                dirty = true;
            }
            if (sliced && ti.spriteBorder != new Vector4(8, 8, 8, 8))
            {
                ti.spriteBorder = new Vector4(8, 8, 8, 8);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    // ---------------- 基础构件 ----------------
    static RectTransform R(string name, Transform parent, float x, float y, float w, float h, Anchor anchor = Anchor.TopLeft)
    {
        // 入参是 Figma 1280x720 设计坐标，统一换算到框架 1920x1080 基准
        x *= SCALE; y *= SCALE; w *= SCALE; h *= SCALE;
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        Vector2 a, pivot, pos;
        switch (anchor)
        {
            case Anchor.TopRight:
                a = pivot = new Vector2(1f, 1f);
                pos = new Vector2(x + w - REF_W, -y);
                break;
            case Anchor.Center:
                a = pivot = new Vector2(0.5f, 0.5f);
                pos = new Vector2(x + w / 2f - REF_W / 2f, REF_H / 2f - (y + h / 2f));
                break;
            case Anchor.TopCenter:
                a = pivot = new Vector2(0.5f, 1f);
                pos = new Vector2(x + w / 2f - REF_W / 2f, -y);
                break;
            default:
                a = new Vector2(0f, 1f);
                pivot = new Vector2(0f, 1f);
                pos = new Vector2(x, -y);
                break;
        }
        rt.anchorMin = rt.anchorMax = a;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static RectTransform RStretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Img(RectTransform rt, Color c, Sprite s = null, Image.Type type = Image.Type.Simple)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        if (s != null) { img.sprite = s; img.type = type; }
        img.raycastTarget = false;
        return img;
    }

    static void Stroke(RectTransform rt, Color c)
    {
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = c;
        o.effectDistance = new Vector2(SCALE, -SCALE);
        o.useGraphicAlpha = true;
    }

    static TextAlignmentOptions MapAlign(TextAlignmentOptions a) { return a; }

    static TMP_Text T(RectTransform rt, string text, int size, Color color, TextAlignmentOptions align, bool medium = false)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.font = THEME.Font(medium);
        t.fontSize = size * SCALE;   // 字号同步换算到 1920x1080 基准
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;               // 放不下就溢出，由回归检查醒目提醒，不为塞进去改尺寸
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = false;
        t.raycastTarget = false;
        t.margin = Vector4.zero;
        return t;
    }

    static Button Btn(RectTransform rt, Color bg, Color stroke, string label, int size, bool medium, Color textColor)
    {
        var img = Img(rt, bg);
        img.raycastTarget = true;
        if (stroke.a > 0) Stroke(rt, stroke);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        // SKFramework UIView.Show/Hide 会把 CanvasGroup.interactable 先置 false 再还原，
        // Unity Selectable 收到 OnCanvasGroupChanged 会瞬时切到 disabledColor（默认 0.78 灰 + alpha 0.5），
        // 于是每次切页按钮都闪一下灰。disabled 外观置为同 normal，视觉不再闪。
        cb.disabledColor = Color.white;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (!string.IsNullOrEmpty(label))
        {
            // 用 stretch 铺满按钮：rt.sizeDelta 已换算过，不能再走 R() 二次 ×SCALE
            var lr = RStretch("Label", rt);
            T(lr, label, size, textColor, TextAlignmentOptions.Midline, medium);
        }
        return b;
    }

    static void ApplyViewEvents(UIView template, UIView target)
    {
        if (template == null) return;
        var from = new SerializedObject(template);
        var to = new SerializedObject(target);
        to.FindProperty("panelShowType").intValue = (int)PanelShowType.DoNothing;
        to.FindProperty("DoStringPunctuation").boolValue = false;
        // 该 Unity 版本的 SerializedProperty 没有 CopyFrom，直接反射复制字段引用
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        foreach (var name in new[] { "onVisible", "onInvisible" })
        {
            var f = typeof(UIView).GetField(name, flags);
            if (f != null) f.SetValue(target, f.GetValue(template));
        }
        to.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject NewBuildCanvas()
    {
        var go = new GameObject("FruitFly01_BuildCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REF_W, REF_H);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return go;
    }

    static RectTransform NewViewRoot(string name, bool withBackdrop = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.layer = LayerMask.NameToLayer("UI");
        if (BUILD_CANVAS != null) go.transform.SetParent(BUILD_CANVAS.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        // 纯弹层（设置/加载/失败）不铺自己的白底，避免盖住背后的真实界面
        if (withBackdrop) Img(RStretch("BG", rt), THEME.white);   // Figma 每帧纯白底，盖住旧创业场景
        return rt;
    }

    static T NewView<T>(string name) where T : FruitFly01ViewBase
    {
        var rt = NewViewRoot(name);
        var view = rt.gameObject.AddComponent<T>();
        ApplyViewEvents(templateView(), view);
        return view;
    }

    // ---------------- 界面 ----------------
    static RectTransform BuildMenu(bool isSettings)
    {
        // 01-02 设置是纯模态弹层：只有 Mask + SettingsPanel，背景直接用真实主菜单。
        // 用户 00:44 报障「弹窗后按钮位置/文案和主菜单不一样」：之前设置页另建了一套
        // 全屏背景（816/328、"实战演练"），与主菜单（843/394、"模拟实验"）错位重影。
        // 不再复制背景，弹层盖在真实主菜单上，位置天然一致。
        if (isSettings)
        {
            var root = NewViewRoot("FruitFly01SettingsView", false);
            var sv = root.gameObject.AddComponent<FruitFly01SettingsView>();
            ApplyViewEvents(templateView(), sv);
            BuildSettingsPanel(root, new Refs(), sv);
            return root;
        }

        var view = NewView<FruitFly01MainMenuView>("FruitFly01MainMenuView");
        var screen = view.RectTransform;
        var r = new Refs();

        var title = R("TopTitle", screen, 168, 116, 900, 64);
        T(title, "果蝇综合虚拟仿真实验", THEME.titleSize, THEME.ink, TextAlignmentOptions.MidlineLeft, false);

        r.cognitive = Btn(R("Btn_Cognitive", screen, 843, 394, 336, 68, Anchor.TopRight),
            THEME.white, THEME.line, "认知学习", THEME.buttonSize, false, THEME.ink);
        r.simulation = Btn(R("Btn_Simulation", screen, 843, 514, 336, 68, Anchor.TopRight),
            THEME.white, THEME.line, "模拟实验", THEME.buttonSize, false, THEME.ink);

        IconBtn(screen, "Btn_Exit", 80, S_EXIT, out r.exit);
        IconBtn(screen, "Btn_Fullscreen", 144, S_FULL, out r.fullscreen);
        IconBtn(screen, "Btn_Settings", 208, S_SET, out r.settings);

        view.btnCognitive = r.cognitive;
        view.btnSimulation = r.simulation;
        view.btnSettings = r.settings;
        view.btnExit = r.exit;
        view.btnFullscreen = r.fullscreen;
        return screen;
    }

    // ---------------- 01-05 认知学习选择（Figma #2818:502） ----------------
    static RectTransform BuildCognitive()
    {
        var view = NewView<FruitFly01CognitiveView>("FruitFly01CognitiveView");
        var root = view.RectTransform;

        var back = Btn(R("Btn_BackToMain", root, 32, 27, 120, 44),
            THEME.white, THEME.line, "返回主菜单", THEME.smallButtonSize, false, THEME.ink);
        T(R("TopTitle", root, 186, 26, 112, 40), "认知学习", THEME.cardTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);
        Img(R("TopSep", root, 32, 92, 1216, 1), THEME.cardBorder);
        T(R("SectionTitle", root, 40, 130, 400, 52), "选择学习内容", THEME.sectionTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);

        var c1 = CognitiveCard(root, "Card_Lifecycle", 40, S_PRE_LIFE,
            "果蝇生活史动画演示", "观察卵、幼虫、蛹和成虫的形态变化。", "观看演示");
        var c2 = CognitiveCard(root, "Card_Device", 448, S_PRE_DEV,
            "模型观察学习", "观察实验设备，观看设备运行演示。", "观察设备");
        var c3 = CognitiveCard(root, "Card_Chromosome", 856, S_PRE_CHR,
            "染色体交换", "对照单交换与双交换，找出变化的位点。", "开始学习");

        view.btnBack = back;
        view.btnLifecycle = c1;
        view.btnDevice = c2;
        view.btnChromosome = c3;
        return root;
    }

    static Button CognitiveCard(RectTransform parent, string name, float x, Sprite preview,
        string title, string desc, string actionLabel)
    {
        var card = R(name, parent, x, 222, 384, 404);
        Img(card, THEME.card, S_CARD, Image.Type.Sliced);
        Stroke(card, THEME.cardBorder);
        Img(R("Preview", card, 24, 24, 336, 160), THEME.white, preview);
        T(R("Title", card, 24, 206, 336, 40), title, THEME.cardTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);
        T(R("Desc", card, 24, 257, 336, 26), desc, THEME.cardBodySize, THEME.body,
            TextAlignmentOptions.MidlineLeft, false);
        return Btn(R("Btn_Action", card, 24, 330, 136, 44),
            THEME.white, THEME.line, actionLabel, THEME.smallButtonSize, false, THEME.ink);
    }

    static UIView templateView()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TEMPLATE_VIEW);
        return prefab != null ? prefab.GetComponent<UIView>() : null;
    }

    static void IconBtn(RectTransform parent, string name, float x, Sprite icon, out Button b)
    {
        var rt = R(name, parent, x, 632, 44, 44);
        var img = Img(rt, Color.clear);
        img.raycastTarget = true;
        b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.disabledColor = Color.white;   // 切页时不被 CanvasGroup.interactable 闪灰
        b.colors = cb;
        Img(R("Icon", rt, 6, 6, 32, 32), THEME.ink, icon);
    }

    static void BuildSettingsPanel(RectTransform screen, Refs r, FruitFly01SettingsView sv)
    {
        var mask = Img(RStretch("Mask", screen), THEME.mask);
        mask.raycastTarget = true; // 弹层模态：遮罩必须吃掉下方按钮的射线
        var panel = R("SettingsPanel", screen, 330, 162, 620, 396, Anchor.Center);
        Img(panel, THEME.white);
        Stroke(panel, THEME.panelBorder);
        float cx = 32f, cy = 32f, cw = 556f;

        var hrow = R("Header", panel, cx, cy, cw, 44);
        T(R("Title", hrow, 0, 0, 200, 44), "设置", THEME.panelTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);
        r.settingsBack = Btn(R("Btn_BackToMain", hrow, cw - 132, 0, 132, 44),
            THEME.white, THEME.line, "返回主界面", THEME.smallButtonSize, false, THEME.ink);

        Img(R("Sep1", panel, cx, cy + 68, cw, 1), THEME.line);

        string[] labels = { "音乐", "音效", "语音讲解" };
        float gy = cy + 93;
        for (int i = 0; i < 3; i++)
        {
            var row = R("Row_" + labels[i], panel, cx, gy + i * 54, cw, 38);
            T(R("Label", row, 0, 0, 72, 38), labels[i], THEME.labelSize, THEME.ink,
                TextAlignmentOptions.MidlineLeft, false);

            var togRt = R("Toggle", row, 88, 3, 72, 32);
            var tbg = Img(togRt, THEME.fill);
            tbg.raycastTarget = true;
            var tog = togRt.gameObject.AddComponent<Toggle>();
            tog.targetGraphic = tbg;
            var tcb = tog.colors;
            tcb.disabledColor = Color.white;   // 切页时不被 CanvasGroup.interactable 闪灰
            tog.colors = tcb;
            tog.isOn = true;
            var tl = togRt.gameObject.AddComponent<FruitFly01ToggleLabel>();
            tl.label = T(R("Label", togRt, 0, 0, 72, 32), "开启", THEME.labelSize, THEME.ink2,
                TextAlignmentOptions.Midline, false);
            if (i == 0) r.togMusic = tog; else if (i == 1) r.togSfx = tog; else r.togVoice = tog;

            var slider = MakeSlider(row, 176, 7, 280, 24, 0.5f, true);
            var pct = T(R("Percent", row, 472, 0, 48, 38), "50%", THEME.percentSize, THEME.ink,
                TextAlignmentOptions.MidlineLeft, false);
            if (i == 0) { r.sldMusic = slider; r.pctMusic = pct; }
            else if (i == 1) { r.sldSfx = slider; r.pctSfx = pct; }
            else { r.sldVoice = slider; r.pctVoice = pct; }
        }

        Img(R("Sep2", panel, cx, gy + 3 * 54 - 8, cw, 1), THEME.line);
        r.newSave = Btn(R("Btn_NewSave", panel, cx, gy + 3 * 54 + 17, 160, 44),
            THEME.ink2, new Color(0, 0, 0, 0), "开始新存档", THEME.smallButtonSize, false, THEME.white);

        sv.btnBack = r.settingsBack;
        sv.btnNewSave = r.newSave;
        sv.toggleMusic = r.togMusic;
        sv.toggleSfx = r.togSfx;
        sv.toggleVoice = r.togVoice;
        sv.sliderMusic = r.sldMusic;
        sv.sliderSfx = r.sldSfx;
        sv.sliderVoice = r.sldVoice;
        sv.pctMusic = r.pctMusic;
        sv.pctSfx = r.pctSfx;
        sv.pctVoice = r.pctVoice;
    }

    static RectTransform RA(string name, Transform parent, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 size, Vector2 anchoredPos)
    {
        size *= SCALE; anchoredPos *= SCALE;   // RA 的尺寸也来自 Figma 设计值
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = amin; rt.anchorMax = amax; rt.pivot = pivot;
        rt.sizeDelta = size; rt.anchoredPosition = anchoredPos;
        return rt;
    }

    static Slider MakeSlider(RectTransform parent, float x, float y, float w, float h, float value, bool showHandle)
    {
        var root = R("Slider", parent, x, y, w, h);
        var bg = RA("Background", root, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), Vector2.zero);
        var bgImg = Img(bg, THEME.line);
        bgImg.raycastTarget = true; // 轨道可点击定位/拖动
        var fillArea = RA("FillArea", root, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        // 用户指出「未满」：取消左右 8px 内缩，填充从轨道左端开始，末端与手柄严格重合
        fillArea.offsetMin = new Vector2(0, -2) * SCALE;
        fillArea.offsetMax = new Vector2(0, 2) * SCALE;
        var fill = RA("Fill", fillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var fillImg = Img(fill, THEME.ink2);
        // Slider 会把 handle 的 Y anchor 改成 0→1，用零高度父线承载 → 高度=0+14=14=宽 → 正圆
        var handleLine = RA("HandleLine", root, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), Vector2.zero);
        var handle = RA("Handle", handleLine, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14, 14), Vector2.zero);
        var handleImg = Img(handle, THEME.ink2, S_KNOB);
        handleImg.raycastTarget = true; // 用户指出「拖拽失效」：Slider.targetGraphic 必须吃射线

        var s = root.gameObject.AddComponent<Slider>();
        s.minValue = 0f; s.maxValue = 1f;
        s.targetGraphic = handleImg;
        var scb = s.colors;
        scb.disabledColor = Color.white;   // 切页时不被 CanvasGroup.interactable 闪灰
        s.colors = scb;
        s.fillRect = fill;
        s.handleRect = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.interactable = showHandle;
        s.value = value;
        if (!showHandle)
        {
            handleImg.enabled = false;
            fillImg.enabled = false;
            s.interactable = false;
        }
        return s;
    }

    static RectTransform BuildLoading()
    {
        var view = NewView<FruitFly01LoadingView>("FruitFly01LoadingView");
        var panel = R("LoadingPanel", view.RectTransform, 360, 270, 560, 168, Anchor.Center);
        Img(panel, THEME.white);
        Stroke(panel, THEME.line);
        T(R("Title", panel, 32, 32, 496, 36), "正在加载…", THEME.panelTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);
        view.sliderLoading = MakeSlider(panel, 32, 84, 496, 4, 0f, false);
        view.btnBack = Btn(R("Btn_Back", panel, 32, 112, 120, 44), THEME.white, THEME.line,
            "返回", THEME.smallButtonSize, false, THEME.ink);
        return view.RectTransform;
    }

    static RectTransform BuildLoadFailed()
    {
        var view = NewView<FruitFly01LoadFailedView>("FruitFly01LoadFailedView");
        var panel = R("FailPanel", view.RectTransform, 360, 200, 560, 260, Anchor.Center);
        Img(panel, THEME.white);
        Stroke(panel, THEME.line);
        T(R("Title", panel, 32, 32, 496, 36), "内容加载失败", THEME.panelTitleSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, true);
        T(R("Desc", panel, 32, 84, 496, 24), "请重试，或返回主界面。", THEME.labelSize, THEME.ink,
            TextAlignmentOptions.MidlineLeft, false);
        view.btnRetry = Btn(R("Btn_Retry", panel, 32, 124, 144, 44), THEME.ink2, new Color(0, 0, 0, 0),
            "重试", THEME.smallButtonSize, false, THEME.white);
        view.btnBack = Btn(R("Btn_Back", panel, 32, 184, 120, 44), THEME.white, THEME.line,
            "返回", THEME.smallButtonSize, false, THEME.ink);
        return view.RectTransform;
    }

    static void SaveView(RectTransform rt, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(rt.gameObject, RES_UI + "/" + name + ".prefab");
    }

    // ---------------- 自动回归（UI 铁律：文字/线条不重叠 + 垂直居中 + 负例自检） ----------------
    class Box { public string name; public Rect rect; public GameObject go; public bool isLine; }

    // 按 RectTransform 的 anchor/pivot/sizeDelta 在设计参考系（1280x720，layer 中心为原点）
    // 里还原矩形。不能用 world corners：CanvasScaler 会按 Game 视图缩放，坐标被污染；
    // 也不能直接累加 anchoredPosition：锚点/轴心改变后是错的（负例漏报就是这么来的）。
    static Rect RelRect(RectTransform rt, Transform layer)
    {
        var chain = new List<RectTransform>();
        RectTransform cur = rt;
        while (cur != null && cur != layer)
        {
            chain.Add(cur);
            cur = cur.parent as RectTransform;
        }
        chain.Reverse();
        Vector2 center = Vector2.zero;
        Vector2 parentSize = new Vector2(REF_W, REF_H); // layer 的设计尺寸
        Vector2 size = parentSize;
        foreach (var node in chain)
        {
            Vector2 aMin = node.anchorMin, aMax = node.anchorMax;
            Vector2 anchorRef = new Vector2(
                (aMin.x + aMax.x) * 0.5f * parentSize.x - parentSize.x * 0.5f,
                (aMin.y + aMax.y) * 0.5f * parentSize.y - parentSize.y * 0.5f);
            size = node.sizeDelta + new Vector2((aMax.x - aMin.x) * parentSize.x,
                                                (aMax.y - aMin.y) * parentSize.y);
            Vector2 pivotPos = anchorRef + node.anchoredPosition;
            Vector2 nodeCenter = pivotPos + new Vector2((0.5f - node.pivot.x) * size.x,
                                                        (0.5f - node.pivot.y) * size.y);
            center += nodeCenter;
            parentSize = size;
        }
        // y 取负 → Figma 向下坐标系；center 是矩形中心，转成左上原点
        return new Rect(center.x - size.x * 0.5f, -(center.y + size.y * 0.5f), size.x, size.y);
    }

    static bool UnderPanel(Transform t)
    {
        var cur = t;
        while (cur != null)
        {
            if (cur.name == "SettingsPanel" || cur.name == "LoadingPanel" || cur.name == "FailPanel" ||
                cur.name.StartsWith("Card_")) return true;
            cur = cur.parent;
        }
        return false;
    }

    static List<Box> CollectLayer(Transform layer, bool panelLayer)
    {
        var boxes = new List<Box>();
        foreach (var t in layer.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!panelLayer && UnderPanel(t.transform)) continue;
            boxes.Add(new Box { name = "T:" + t.gameObject.name + ":" + t.text,
                rect = RelRect(t.rectTransform, layer), go = t.gameObject });
        }
        foreach (var img in layer.GetComponentsInChildren<Image>(true))
        {
            if (!panelLayer && UnderPanel(img.transform)) continue;
            if (img.GetComponent<TMP_Text>() != null) continue;
            if (img.gameObject.name == "BG" || img.gameObject.name == "Mask") continue;
            var rt = img.rectTransform;
            if (rt.sizeDelta.x <= 2.5f || rt.sizeDelta.y <= 2.5f)   // 1px 分隔线 ×SCALE(1.5)=1.5
                boxes.Add(new Box { name = "L:" + img.gameObject.name,
                    rect = RelRect(rt, layer), go = img.gameObject, isLine = true });
        }
        return boxes;
    }

    static bool Intersect(Rect a, Rect b)
    {
        float l = Mathf.Max(a.xMin, b.xMin), rr = Mathf.Min(a.xMax, b.xMax);
        float t = Mathf.Max(a.yMin, b.yMin), bb = Mathf.Min(a.yMax, b.yMax);
        return rr - l > 0.5f && bb - t > 0.5f;
    }

    static int CheckLayer(Transform layer, bool panelLayer, StringBuilder log, bool quiet)
    {
        var boxes = CollectLayer(layer, panelLayer);
        int fail = 0;
        for (int i = 0; i < boxes.Count; i++)
        for (int j = i + 1; j < boxes.Count; j++)
        {
            if (boxes[i].isLine && boxes[j].isLine) continue;
            if (boxes[i].go.transform.IsChildOf(boxes[j].go.transform) ||
                boxes[j].go.transform.IsChildOf(boxes[i].go.transform)) continue;
            if (Intersect(boxes[i].rect, boxes[j].rect))
            {
                fail++;
                if (!quiet && log != null)
                    log.AppendLine("FAIL overlap @" + layer.name + ": [" + boxes[i].name + "] x [" +
                                   boxes[j].name + "] " + boxes[i].rect + " / " + boxes[j].rect);
            }
        }
        return fail;
    }

    static void ValidateAll(RectTransform[] views, StringBuilder log)
    {
        log.AppendLine("=== VALIDATE (layer-aware, TMP) ===");
        int fail = 0;
        foreach (var screen in views)
        {
            if (screen == null) continue;
            fail += CheckLayer(screen, false, log, false);
            foreach (string pn in new[] { "SettingsPanel", "LoadingPanel", "FailPanel",
                                          "Card_Lifecycle", "Card_Device", "Card_Chromosome" })
            {
                var p = screen.Find(pn);
                if (p != null) fail += CheckLayer(p, true, log, false);
            }
        }
        int notMiddle = 0;
        int flashSelectables = 0;
        foreach (var screen in views)
        {
            if (screen == null) continue;
            // 防「切页按钮闪一下」回归：Selectable.disabledColor 必须等于 normal（白色），
            // 否则 SKFramework 切换 CanvasGroup.interactable 时会瞬时闪出 disabled 灰/半透明。
            foreach (var sel in screen.GetComponentsInChildren<Selectable>(true))
            {
                if (sel.colors.disabledColor != Color.white)
                {
                    flashSelectables++;
                    log.AppendLine("FAIL disabledColor flash risk @" + screen.name + "/" +
                                   sel.name + " = " + sel.colors.disabledColor);
                }
            }
            foreach (var t in screen.GetComponentsInChildren<TMP_Text>(true))
            {
                bool middle = t.alignment == TextAlignmentOptions.MidlineLeft ||
                              t.alignment == TextAlignmentOptions.Midline ||
                              t.alignment == TextAlignmentOptions.MidlineRight;
                if (!middle)
                {
                    notMiddle++;
                    log.AppendLine("FAIL vertical-align " + t.gameObject.name + ": " + t.alignment);
                }
            }
        }
        fail += notMiddle + flashSelectables;
        log.AppendLine(fail == 0
            ? "VALIDATE PASS (no text/text, no text/line overlap; all TMP middle-aligned; Selectable disabledColor=normal no flash)"
            : "VALIDATE FAIL count=" + fail);
        Debug.Log("[FruitFly01] VALIDATE " + (fail == 0 ? "PASS" : "FAIL " + fail));
    }

    /// <summary>用户 2026-12-16 报障回归：遮罩射线阻挡 + 滑块可拖拽 + 遮罩透明度定版。</summary>
    static int ValidateInteraction(RectTransform settings, StringBuilder log, bool quiet = false)
    {
        if (!quiet) log.AppendLine("=== INTERACTION CHECK ===");
        int fail = 0;
        var mask = settings != null ? settings.Find("Mask") : null;
        var maskImg = mask != null ? mask.GetComponent<Image>() : null;
        if (maskImg == null || !maskImg.raycastTarget)
        {
            fail++; if (!quiet) log.AppendLine("FAIL mask raycastTarget=false（弹层射线会穿透）");
        }
        if (!Mathf.Approximately(THEME.mask.a, 0.36f))
        {
            fail++; if (!quiet) log.AppendLine("FAIL mask alpha=" + THEME.mask.a + " expected 0.36");
        }
        // 用户 23:20 报障「弹窗还能变后面的按钮」根因：SKFramework 只切 interactable，
        // 背景 View 的 blocksRaycasts 仍为 true。防护：设置弹层必须在 OnShow/OnHide
        // 调用射线隔离，否则重新生成/改脚本时容易漏掉。
        const string settingsScript = ROOT + "/Scripts/FruitFly01SettingsView.cs";
        if (System.IO.File.Exists(settingsScript))
        {
            string src = System.IO.File.ReadAllText(settingsScript);
            if (!src.Contains("SuppressBackgroundRaycasts()") || !src.Contains("RestoreBackgroundRaycasts()"))
            {
                fail++; if (!quiet) log.AppendLine("FAIL settings view missing modal raycast isolation (OnShow/OnHide)");
            }
        }
        foreach (var label in new[] { "音乐", "音效", "语音讲解" })
        {
            var t = settings != null ? settings.Find("SettingsPanel/Row_" + label + "/Slider") : null;
            var s = t != null ? t.GetComponent<Slider>() : null;
            if (s == null) { fail++; if (!quiet) log.AppendLine("FAIL slider missing: " + label); continue; }
            var handleImg = s.handleRect != null ? s.handleRect.GetComponent<Image>() : null;
            if (handleImg == null || !handleImg.raycastTarget)
            {
                fail++; if (!quiet) log.AppendLine("FAIL slider handle raycastTarget=false: " + label);
            }
            var bgImg = s.transform.Find("Background") != null
                ? s.transform.Find("Background").GetComponent<Image>() : null;
            if (bgImg == null || !bgImg.raycastTarget)
            {
                fail++; if (!quiet) log.AppendLine("FAIL slider background raycastTarget=false: " + label);
            }
        }
        if (!quiet)
        {
            log.AppendLine(fail == 0
                ? "INTERACTION PASS (mask blocks raycast, alpha=0.36, sliders draggable, modal raycast isolation present)"
                : "INTERACTION FAIL count=" + fail);
            Debug.Log("[FruitFly01] INTERACTION " + (fail == 0 ? "PASS" : "FAIL " + fail));
        }
        return fail;
    }

    static void NegativeSelfTest(StringBuilder log)
    {
        log.AppendLine("=== NEGATIVE SELF TEST ===");
        var main = GameObject.Find("FruitFly01MainMenuView");
        int tt = 0, tl = 0;
        if (main != null)
        {
            var title = main.transform.Find("TopTitle") as RectTransform;
            if (title != null)
            {
                var old = title.anchoredPosition;
                title.anchoredPosition = new Vector2(843 * SCALE, -410 * SCALE);
                tt = CheckLayer(main.transform, false, null, true);
                title.anchoredPosition = old;
            }
        }
        log.AppendLine("neg-overlap(text/text): " + (tt > 0 ? "PASS detected " + tt : "FAIL silent"));
        var load = GameObject.Find("FruitFly01LoadingView");
        var panel = load != null ? load.transform.Find("LoadingPanel") : null;
        var lt = panel != null ? panel.Find("Title") as RectTransform : null;
        if (lt != null)
        {
            var old = lt.anchoredPosition;
            lt.anchoredPosition = new Vector2(32 * SCALE, -84 * SCALE);
            tl = CheckLayer(panel, true, null, true);
            lt.anchoredPosition = old;
        }
        log.AppendLine("neg-overlap(text/line): " + (tl > 0 ? "PASS detected " + tl : "FAIL silent"));

        // 交互负例：人为关掉遮罩射线 + 滑块手柄射线，确认检查器真的会报 FAIL
        int ni = 0;
        var settingsGo = GameObject.Find("FruitFly01SettingsView");
        var settings = settingsGo != null ? settingsGo.GetComponent<RectTransform>() : null;
        var maskImg = settings != null && settings.Find("Mask") != null
            ? settings.Find("Mask").GetComponent<Image>() : null;
        var handleRt = settings != null
            ? settings.Find("SettingsPanel/Row_音乐/Slider/HandleLine/Handle") : null;
        var handleImg = handleRt != null ? handleRt.GetComponent<Image>() : null;
        bool oldMask = maskImg != null && maskImg.raycastTarget;
        bool oldHandle = handleImg != null && handleImg.raycastTarget;
        if (maskImg != null) maskImg.raycastTarget = false;
        if (handleImg != null) handleImg.raycastTarget = false;
        ni = ValidateInteraction(settings, null, true);
        if (maskImg != null) maskImg.raycastTarget = oldMask;
        if (handleImg != null) handleImg.raycastTarget = oldHandle;
        log.AppendLine("neg-interaction(raycast): " + (ni > 0 ? "PASS detected " + ni : "FAIL silent"));

        bool ok = tt > 0 && tl > 0 && ni > 0;
        log.AppendLine(ok ? "NEGATIVE PASS: injections detected" : "NEGATIVE FAIL: detector silent");
        Debug.Log("[FruitFly01] NEGATIVE " + (ok ? "PASS" : "FAIL"));
    }

    static void WriteLog(string s)
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(LOG_PATH);
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(LOG_PATH, s, new UTF8Encoding(false));
        }
        catch (Exception e) { Debug.LogError("[FruitFly01] log write failed: " + e.Message); }
    }
}
