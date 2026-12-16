using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class Moudle2Talk2View : UIView
{
    public Text content;
    public Button button;
    private Action nextAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    public void SetAction(string buttonStr, Action action = null)
    {
        button.transform.GetChild(0).GetComponent<Text>().text = buttonStr;
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        nextAction = null;
        Hide();
    }

}
