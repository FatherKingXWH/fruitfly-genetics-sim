using SK.Framework;
using SK.Framework.UI;
using UnityEngine.UI;

public class HelpView : UIView
{
    public Button button;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(StartLab);
    }

    void StartLab()
    {
        Hide();
    }
}
