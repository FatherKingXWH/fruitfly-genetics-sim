using SK.Framework;
using SK.Framework.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WisdomTree.Xuxiaohao.Function;

/// <summary>
/// 果蝇 01 各视图公共基类：继承工程 SKFramework 的 UIView，
/// 走 Main.UI 的视图栈/层级/动画/音效钩子，不自建 SetActive 切屏。
/// </summary>
public abstract class FruitFly01ViewBase : UIView
{
    protected FruitFly01Theme Theme { get { return FruitFly01Theme.Load(); } }

    /// <summary>百分比文字与滑块/开关联动；文字用 TMP，初始值以滑块为准。</summary>
    protected void BindVolume(Slider slider, TMP_Text percent, Toggle toggle)
    {
        if (slider != null && percent != null)
        {
            slider.onValueChanged.AddListener(v => percent.text = Mathf.RoundToInt(v * 100f) + "%");
            percent.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        }
        if (slider != null && toggle != null)
        {
            toggle.onValueChanged.AddListener(on => slider.interactable = on);
            slider.interactable = toggle.isOn;
        }
    }

    /// <summary>
    /// 统一视图切换入口：先隐藏自己，再经 UI 管理器按类型名（fruitfly01 预制体同名约定）
    /// 显示/加载目标视图并传入 IViewData。用 LoadView+ShowView 而不是 ShowOrLoadView，
    /// 因为后者在当前 SKFramework 1.1.1 里没有 data 重载。
    /// </summary>
    protected void Go<T>(ViewLevel level = ViewLevel.COMMON, IViewData data = null) where T : UIView
    {
        Hide();
        ShowPopup<T>(level, data);
    }

    /// <summary>
    /// 覆盖式弹层入口（不隐藏调用方）：设置等模态弹窗盖在背景之上，背景保持可见但不可交互。
    /// </summary>
    protected void ShowPopup<T>(ViewLevel level = ViewLevel.POP, IViewData data = null) where T : UIView
    {
        if (Main.UI.GetView<T>() == null) Main.UI.LoadView<T>(level, data);
        Main.UI.ShowView<T>(data);
    }

    // ---- 模态射线隔离 ----
    // SKFramework 的 UIView.Show/Hide 只切 CanvasGroup.interactable / alpha，
    // 背景 View 的 blocksRaycasts 始终为 true、Graphic.raycastTarget 也不变，
    // 于是遮罩下的按钮仍会收到 PointerEnter(变红) 和点击(穿透)。
    // 弹层打开期间关掉其它 View 的射线，关闭时还原，才是真正的模态。
    private CanvasGroup[] _bgGroups;
    private bool[] _bgBlocks;

    protected void SuppressBackgroundRaycasts()
    {
        var ui = Main.UI;
        if (ui == null || ui.Canvas == null) return;
        var views = ui.Canvas.GetComponentsInChildren<UIView>(true);
        var groups = new System.Collections.Generic.List<CanvasGroup>();
        var blocks = new System.Collections.Generic.List<bool>();
        foreach (var v in views)
        {
            if (v == this) continue;
            var cg = v.GetComponent<CanvasGroup>();
            if (cg == null) continue;
            groups.Add(cg);
            blocks.Add(cg.blocksRaycasts);
            cg.blocksRaycasts = false;
        }
        _bgGroups = groups.ToArray();
        _bgBlocks = blocks.ToArray();
    }

    protected void RestoreBackgroundRaycasts()
    {
        if (_bgGroups == null) return;
        for (int i = 0; i < _bgGroups.Length; i++)
            if (_bgGroups[i] != null) _bgGroups[i].blocksRaycasts = _bgBlocks[i];
        _bgGroups = null;
        _bgBlocks = null;
    }

    /// <summary>退出：WebGL 下不能退出页面，按工程既有约定交由外部处理；编辑器只打日志。</summary>
    protected void ExitGame()
    {
#if UNITY_EDITOR
        Debug.Log("[FruitFly01] 退出（编辑器骨架，WebGL 由外层容器处理）");
#else
        Application.Quit();
#endif
    }

    /// <summary>全屏：复用工程 ScriptLibrary/FullScreen_WebGL 的既有实现。</summary>
    protected void ToggleFullscreen()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLFullScreen.Toggle();
#else
        Debug.Log("[FruitFly01] 全屏切换（仅 WebGL 生效，复用 WebGLFullScreen.Toggle）");
#endif
    }
}
