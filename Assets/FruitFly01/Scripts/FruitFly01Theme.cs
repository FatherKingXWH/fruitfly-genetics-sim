using TMPro;
using UnityEngine;

/// <summary>
/// 果蝇 01 界面统一视觉样式资产（对应工程既有的 Resources 加载惯例）。
/// 字体/色值/字号只在这里维护，Builder 与运行时脚本都从这里取，避免硬编码散落。
/// 字体使用工程现成的思源黑体 SDF（DialogView 等既有 UIView 也是同一套 TMP 配置）。
/// </summary>
[CreateAssetMenu(menuName = "FruitFly01/Theme", fileName = "FruitFly01Theme")]
public class FruitFly01Theme : ScriptableObject
{
    public const string RESOURCE_PATH = "FruitFly01/FruitFly01Theme";

    [Header("字体（TMP SDF，中文必须走 SDF 字体）")]
    public TMP_FontAsset fontRegular;
    public TMP_FontAsset fontMedium;

    [Header("色值（Figma 01 章节）")]
    public Color white = new Color32(255, 255, 255, 255);
    public Color ink = new Color32(31, 31, 31, 255);        // #1F1F1F
    public Color ink2 = new Color32(51, 51, 51, 255);       // #333333
    public Color line = new Color32(213, 213, 213, 255);    // #D5D5D5
    public Color fill = new Color32(238, 238, 238, 255);    // #EEEEEE
    public Color card = new Color32(250, 250, 250, 255);    // #FAFAFA（01-05 卡片）
    public Color cardBorder = new Color32(226, 228, 229, 255); // #E2E4E5
    public Color body = new Color32(103, 110, 115, 255);    // #676E73
    public Color panelBorder = new Color32(128, 128, 128, 255);
    // 用户 2026-12-16 定版：遮罩透明度再降 20%（由 alpha .16 → .36，更不透明），且必须吃射线。
    public Color mask = new Color(0f, 0f, 0f, 0.36f);

    [Header("字号")]
    public int titleSize = 42;
    public int panelTitleSize = 24;
    public int buttonSize = 28;
    public int smallButtonSize = 16;
    public int labelSize = 16;
    public int percentSize = 14;
    public int sectionTitleSize = 36; // 01-05「选择学习内容」
    public int cardTitleSize = 28;    // 01-05 卡片标题
    public int cardBodySize = 18;     // 01-05 卡片说明

    static FruitFly01Theme cached;

    public static FruitFly01Theme Load()
    {
        if (cached == null) cached = Resources.Load<FruitFly01Theme>(RESOURCE_PATH);
        return cached;
    }

    public TMP_FontAsset Font(bool medium)
    {
        return medium && fontMedium != null ? fontMedium : fontRegular;
    }
}

/// <summary>
/// WebGL 中文输入说明（严格遵守工程既有方案，勿改成 TMP_InputField）：
/// 工程 Assets/ScriptLibrary/InputField_WebGL/InputField_WebGL.cs 上有
/// [RequireComponent(typeof(UnityEngine.UI.InputField))]，且通过
/// inputField.textComponent（UnityEngine.UI.Text）取字体/矩形，因此：
///   1) 需要输入的地方必须用旧版 UnityEngine.UI.InputField + 旧版 Text 显示层；
///   2) 再挂 WisdomTree.Common.Function.InputField_WebGL，由 InputWebGLManage 统一
///      与 ChineseInputWebGL.jslib 桥接中文输入；
///   3) TMP_InputField / TMP_Text 不能替代这条链路（WebGL 下中文会失效）。
/// 01 章节（主菜单/设置/加载/失败）没有任何输入框，因此本目录只使用
/// TextMeshProUGUI 做只读文本；后续存档命名等输入界面请按上述方式接。
/// </summary>
public static class FruitFly01WebGLInputNote
{
    public const string GUIDE =
        "WebGL 中文输入：旧版 InputField + InputField_WebGL + InputWebGLManage，禁止用 TMP_InputField 替代。";
}
