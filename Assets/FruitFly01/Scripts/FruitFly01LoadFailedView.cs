using SK.Framework.UI;
using TMPro;
using UnityEngine.UI;

/// <summary>01-04 内容加载失败。Resources/UI/FruitFly01LoadFailedView.prefab。</summary>
public class FruitFly01LoadFailedView : FruitFly01ViewBase
{
    public Button btnRetry;
    public Button btnBack;
    public TMP_Text reason;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (btnRetry != null) btnRetry.onClick.AddListener(() =>
            Go<FruitFly01LoadingView>(ViewLevel.COMMON, new FruitFly01LoadingData { progress = 0f }));
        if (btnBack != null) btnBack.onClick.AddListener(() => Go<FruitFly01MainMenuView>());
        Apply(data as FruitFly01LoadFailedData);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        Apply(data as FruitFly01LoadFailedData);
    }

    void Apply(FruitFly01LoadFailedData d)
    {
        if (reason == null || d == null || string.IsNullOrEmpty(d.reason)) return;
        reason.text = d.reason;
    }
}
