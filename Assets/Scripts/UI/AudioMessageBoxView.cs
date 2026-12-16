using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class AudioMessageBoxView : UIView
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

    public void SetAction(Action action = null, string buttonStr = "确 定")
    {
        button.transform.GetChild(0).GetComponent<Text>().text = buttonStr;
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }
}
