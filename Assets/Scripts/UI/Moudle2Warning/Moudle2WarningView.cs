using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class Moudle2WarningView : UIView
{
    public Button button;
    private Action nextAction;
    public Text content;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }
}
