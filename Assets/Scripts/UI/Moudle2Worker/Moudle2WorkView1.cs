using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class Moudle2WorkView1 : UIView
{
    public Button nextButton;
    private Action nextAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }

        nextButton.onClick.AddListener(ButtonEvent);
    }

    protected virtual void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }
}
