using SK.Framework.UI;
using System;
using UnityEngine.UI;

/// <summary>01-01 游戏主菜单。Resources/UI/FruitFly01MainMenuView.prefab。</summary>
public class FruitFly01MainMenuView : FruitFly01ViewBase
{
    public Button btnCognitive;
    public Button btnSimulation;
    public Button btnSettings;
    public Button btnExit;
    public Button btnFullscreen;

    /// <summary>业务入口：认知学习（留接口，由实验模块接入）。</summary>
    public Action CognitiveAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (btnCognitive != null) btnCognitive.onClick.AddListener(() =>
        {
            CognitiveAction?.Invoke();
            Go<FruitFly01CognitiveView>(ViewLevel.COMMON);
        });
        if (btnSimulation != null) btnSimulation.onClick.AddListener(() =>
        {
            Go<FruitFly01LoadingView>(ViewLevel.COMMON, new FruitFly01LoadingData { progress = 0f });
        });
        // 设置是纯模态弹层（只有 Mask+Panel）：主菜单保持在下层（位置/文案与 01 完全一致），
        // 弹层 OnShow 关闭背景射线，OnHide 还原；不再隐藏主菜单、也不再用错位的复制背景。
        if (btnSettings != null) btnSettings.onClick.AddListener(() => ShowPopup<FruitFly01SettingsView>(ViewLevel.POP));
        if (btnExit != null) btnExit.onClick.AddListener(ExitGame);
        if (btnFullscreen != null) btnFullscreen.onClick.AddListener(ToggleFullscreen);
    }
}
