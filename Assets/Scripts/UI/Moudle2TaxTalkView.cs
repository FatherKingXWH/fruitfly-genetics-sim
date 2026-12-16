using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class Moudle2TaxTalkView : UIView
{
    public Button button;
    private Action nextAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
    }

    public void SetAction(Action action)
    {
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        nextAction = null;
        Hide();
    }
}
