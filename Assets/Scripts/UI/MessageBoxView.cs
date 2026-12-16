using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class MessageBoxView : UIView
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

    /// <summary>
    /// 加载态：显示带遮罩的弹窗但完全隐藏按钮，防止上传完成前被点掉。
    /// 只改按钮 active 状态，不动 prefab 的任何尺寸/坐标。
    /// </summary>
    public void SetLoading(string loadingText)
    {
        content.text = loadingText;
        nextAction = null;
        button.gameObject.SetActive(false);
    }

    /// <summary>
    /// 从加载态切回可点击的结果提示。
    /// </summary>
    public void SetResult(string resultText, Action action, string buttonStr)
    {
        content.text = resultText;
        button.gameObject.SetActive(true);
        button.interactable = true;
        SetAction(action, buttonStr);
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }
}
