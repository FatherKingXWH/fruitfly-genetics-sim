using SK.Framework;
using SK.Framework.UI;
using UnityEngine.UI;

public class MainView : UIView
{
    public Button button;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(StartLab);
        Main.UI.ShowOrLoadView<TopButtonView>(ViewLevel.TOP);
        Main.UI.GetView<TopButtonView>().SetButtonShow(false);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        Main.UI.ShowOrLoadView<TopButtonView>(ViewLevel.TOP);
        Main.UI.GetView<TopButtonView>().SetButtonShow(false);

    }

    protected override void OnHide()
    {
        base.OnHide();
        Main.UI.ShowOrLoadView<TopButtonView>(ViewLevel.TOP);
        Main.UI.GetView<TopButtonView>().SetButtonShow(true);
    }

    void StartLab()
    {
        Hide();
        Main.UI.ShowOrLoadView<MenuView>();
        Main.AudioControl.PlayAudio("Audio_260619/MenuView");
    }
}
