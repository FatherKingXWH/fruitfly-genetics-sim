using SK.Framework.UI;
using UnityEngine.UI;

/// <summary>01-03 内容加载。Resources/UI/FruitFly01LoadingView.prefab。</summary>
public class FruitFly01LoadingView : FruitFly01ViewBase
{
    public Slider sliderLoading;
    public Button btnBack;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (btnBack != null) btnBack.onClick.AddListener(() => Go<FruitFly01MainMenuView>());
        Apply(data as FruitFly01LoadingData);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        Apply(data as FruitFly01LoadingData);
    }

    void Apply(FruitFly01LoadingData d)
    {
        if (sliderLoading == null) return;
        sliderLoading.value = d == null ? 0f : UnityEngine.Mathf.Clamp01(d.progress);
    }

    public void SetProgress(float value)
    {
        if (sliderLoading != null) sliderLoading.value = UnityEngine.Mathf.Clamp01(value);
    }

    /// <summary>真实加载完成时调用：成功进实验模块（留接口），失败走错误页。</summary>
    public void Finish(bool success, string reason = null)
    {
        if (success)
        {
            UnityEngine.Debug.Log("[FruitFly01] 加载成功 → 待进入实验模块");
            return;
        }
        Go<FruitFly01LoadFailedView>(ViewLevel.TOP, new FruitFly01LoadFailedData { reason = reason });
    }
}
