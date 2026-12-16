using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>编辑器预览：建临时 Canvas（1280x720），加载 4 个 UIView 预制体，逐屏切换供截图验证。</summary>
public static class FruitFly01Preview
{
    const string CANVAS = "FruitFly01_PreviewCanvas";
    static readonly string[] NAMES =
    {
        "FruitFly01MainMenuView", "FruitFly01SettingsView", "FruitFly01LoadingView", "FruitFly01LoadFailedView",
        "FruitFly01CognitiveView"
    };
    static int current;

    [MenuItem("FruitFly01/Preview/Instantiate in Scene")]
    public static void Instantiate()
    {
        var old = GameObject.Find(CANVAS);
        if (old != null) Object.DestroyImmediate(old);

        var canvasGo = new GameObject(CANVAS, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // 必须与运行时 SKFramework 的 CanvasScaler 一致，否则预览位置与真实 run 不符
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;   // Match Width，与框架一致

        for (int i = 0; i < NAMES.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/" + NAMES[i] + ".prefab");
            if (prefab == null) { Debug.LogError("[FruitFly01] missing prefab: " + NAMES[i]); continue; }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(canvasGo.transform, false);
            instance.name = NAMES[i];
            instance.SetActive(i == 0);
        }
        current = 0;
        Debug.Log("[FruitFly01] preview instantiated (4 UIView prefabs under temp canvas)");
    }

    public static void Show(int index)
    {
        var canvas = GameObject.Find(CANVAS);
        if (canvas == null) { Instantiate(); canvas = GameObject.Find(CANVAS); }
        if (canvas == null) return;
        current = Mathf.Clamp(index, 0, NAMES.Length - 1);
        for (int i = 0; i < NAMES.Length; i++)
        {
            var child = canvas.transform.Find(NAMES[i]);
            if (child != null) child.gameObject.SetActive(i == current);
        }
        Debug.Log("[FruitFly01] preview screen = " + NAMES[current]);
    }

    /// <summary>运行时验证入口：进 Play 后走 SKFramework 的 Main.UI 加载 01 主菜单。</summary>
    [MenuItem("FruitFly01/Runtime/Enter 01 MainMenu")]
    public static void EnterRuntime()
    {
        if (!Application.isPlaying) { Debug.LogError("[FruitFly01] 请先进入 Play 模式"); return; }
        SK.Framework.Main.UI.ShowOrLoadView<FruitFly01MainMenuView>();
        Debug.Log("[FruitFly01] runtime MainMenu loaded via Main.UI");
    }

    [MenuItem("FruitFly01/Preview/0 MainMenu")] public static void S0() { Show(0); }
    [MenuItem("FruitFly01/Preview/1 Settings")] public static void S1() { Show(1); }
    [MenuItem("FruitFly01/Preview/2 Loading")] public static void S2() { Show(2); }
    [MenuItem("FruitFly01/Preview/3 LoadFailed")] public static void S3() { Show(3); }
    [MenuItem("FruitFly01/Preview/4 Cognitive")] public static void S4() { Show(4); }
}
