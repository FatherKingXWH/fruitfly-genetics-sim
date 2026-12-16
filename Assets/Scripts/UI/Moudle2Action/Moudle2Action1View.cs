using SK.Framework.UI;
using System;
using UnityEngine.UI;
using UnityEngine;

public class Moudle2Action1View : UIView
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
        Debug.Log("Moudle2Action1View ButtonEvent()");
        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }


    public void DoNextAction()
    {
        Debug.Log("Moudle2Action1View DoNextAction()");
        //nextAction?.Invoke();
        //Hide();

        // 需要加延迟，不然下一个view显示不出来
        Invoke("ButtonEvent", 0.02f);
    }
}
