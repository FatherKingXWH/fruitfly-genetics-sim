using SK.Framework.UI;
using System;
using UnityEngine.UI;

/// <summary>
/// 01-05 认知学习选择（Figma #2818:502）。
/// Resources/UI/FruitFly01CognitiveView.prefab，由 SKFramework Main.UI 按类型名加载。
/// </summary>
public class FruitFly01CognitiveView : FruitFly01ViewBase
{
    public Button btnBack;
    public Button btnLifecycle;
    public Button btnDevice;
    public Button btnChromosome;

    /// <summary>业务入口：三个学习内容，留给实验模块接入；UI 只负责点击出口。</summary>
    public Action LifecycleAction;
    public Action DeviceAction;
    public Action ChromosomeAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (btnBack != null) btnBack.onClick.AddListener(() => Go<FruitFly01MainMenuView>());
        if (btnLifecycle != null) btnLifecycle.onClick.AddListener(() => LifecycleAction?.Invoke());
        if (btnDevice != null) btnDevice.onClick.AddListener(() => DeviceAction?.Invoke());
        if (btnChromosome != null) btnChromosome.onClick.AddListener(() => ChromosomeAction?.Invoke());
    }
}
