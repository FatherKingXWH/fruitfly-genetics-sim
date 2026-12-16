using SK.Framework.UI;
using System;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2StartView : UIView
{
    private Action nextAction;
    public Text content;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        gameObject.SetClick(StartLab);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        gameObject.SetClick(StartLab);
    }

    public void SetAction(Action action)
    {
        nextAction = action;
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    void StartLab(GameObject obj)
    {
        nextAction?.Invoke();
        gameObject.SetClick(null);
        Hide();
    }
}
