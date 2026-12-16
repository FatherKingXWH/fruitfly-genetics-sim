using SK.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>高精度果蝇预览场景控制器：动画切换 / 暂停 / 自动旋转，并支持键盘快捷键。</summary>
public class FruitFlyViewerView : MonoBehaviour
{
    public Animator animator;
    public FruitFlyOrbitCamera orbit;

    public Button btnIdle;
    public Button btnWalk;
    public Button btnWingbeat;
    public Button btnPause;
    public Button btnAutoRotate;

    public TMP_Text labelIdle;
    public TMP_Text labelWalk;
    public TMP_Text labelWingbeat;
    public TMP_Text labelPause;
    public TMP_Text labelAutoRotate;
    public TMP_Text statusText;

    public string[] stateNames = { "Idle", "Walk", "Wingbeat" };
    public string[] stateLabels = { "待机", "行走", "振翅" };

    static readonly Color BtnNormal = new Color32(0x2A, 0x33, 0x41, 255);
    static readonly Color BtnActive = new Color32(0x3D, 0x8B, 0xFF, 255);
    static readonly Color TextNormal = new Color32(0xE6, 0xEC, 0xF5, 255);
    static readonly Color TextActive = Color.white;

    int current = 0;
    bool paused = false;

    void Start()
    {
        HideLegacyStartupUI();
        if (btnIdle != null) btnIdle.onClick.AddListener(() => PlayState(0));
        if (btnWalk != null) btnWalk.onClick.AddListener(() => PlayState(1));
        if (btnWingbeat != null) btnWingbeat.onClick.AddListener(() => PlayState(2));
        if (btnPause != null) btnPause.onClick.AddListener(TogglePause);
        if (btnAutoRotate != null) btnAutoRotate.onClick.AddListener(ToggleAutoRotate);
        PlayState(0);
        RefreshAutoRotateLabel();
    }

    /// <summary>
    /// 工程 SKFramework 的 Main.Init() 是 [RuntimeInitializeOnLoadMethod]，在任意场景都会自动
    /// 实例化并显示旧版入口 MainView（"大学生创新创业 · 开始实验"）。预览场景不需要它，
    /// 进入时立刻隐藏并卸载，否则旧全屏 UI 会盖住 3D 模型画面。
    /// </summary>
    static void HideLegacyStartupUI()
    {
        var ui = Main.UI;
        if (ui == null) return;
        var main = ui.GetView<MainView>();
        if (main != null) main.gameObject.SetActive(false);
        ui.UnloadView<MainView>(true);
        var top = ui.GetView<TopButtonView>();
        if (top != null) top.gameObject.SetActive(false);
        ui.UnloadView<TopButtonView>(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) PlayState(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) PlayState(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) PlayState(2);
        if (Input.GetKeyDown(KeyCode.Space)) TogglePause();
        if (Input.GetKeyDown(KeyCode.A)) ToggleAutoRotate();
        if (Input.GetKeyDown(KeyCode.R) && orbit != null) orbit.ResetView();
    }

    public void PlayState(int index)
    {
        if (index < 0 || index >= stateNames.Length) return;
        current = index;
        paused = false;
        if (animator != null)
        {
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(stateNames[index], 0.15f, 0, 0f);
        }
        RefreshButtonStyles();
        RefreshLabels();
    }

    public void TogglePause()
    {
        paused = !paused;
        if (animator != null) animator.speed = paused ? 0f : 1f;
        RefreshLabels();
    }

    public void ToggleAutoRotate()
    {
        if (orbit != null) orbit.ToggleAutoRotate();
        RefreshAutoRotateLabel();
    }

    void RefreshButtonStyles()
    {
        Style(btnIdle, labelIdle, current == 0);
        Style(btnWalk, labelWalk, current == 1);
        Style(btnWingbeat, labelWingbeat, current == 2);
    }

    static void Style(Button b, TMP_Text label, bool active)
    {
        if (b != null)
        {
            var img = b.targetGraphic as Image;
            if (img != null) img.color = active ? BtnActive : BtnNormal;
        }
        if (label != null) label.color = active ? TextActive : TextNormal;
    }

    void RefreshLabels()
    {
        if (labelPause != null) labelPause.text = paused ? "继续" : "暂停";
        RefreshStatus();
    }

    void RefreshAutoRotateLabel()
    {
        if (labelAutoRotate != null)
        {
            bool on = orbit != null && orbit.autoRotate;
            labelAutoRotate.text = on ? "自动旋转：开" : "自动旋转：关";
        }
        RefreshStatus();
    }

    void RefreshStatus()
    {
        if (statusText == null) return;
        string name = (current >= 0 && current < stateLabels.Length) ? stateLabels[current] : "";
        string play = paused ? "已暂停" : "播放中";
        bool auto = orbit != null && orbit.autoRotate;
        statusText.text = "当前动画：" + name + " · " + play + (auto ? " · 自动旋转" : "");
    }
}
