using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using UnityEngine;
using UnityEngine.UI;

public class Moudle1FinishView : UIView
{
    public Text content;
    public Button button;
    public Button closeButton;
    private Action nextAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
        closeButton.onClick.AddListener(HideAction);
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    void HideAction()
    {
        Hide();

        Debug.Log("Moudle1FinishView HideAction()");
        // 恢复舞台动作
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        moudle.isCanMove = true;
    }

    public InputField inputField;
    private void ButtonEvent()
    {
        if (inputField.text.Length < 50)
        {
            // 不足 50 字：抖一下输入框 + 弹窗提示，不提交、不关闭本视图。
            Vector3 temp = inputField.transform.position;
            inputField.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
            {
                inputField.transform.position = temp;
                button.enabled = true;
            });

            // Moudle1FinishView 挂在 TOP(4) 层，弹窗必须同层且置顶才能盖住它。
            // 若 MessageBoxView 之前被别处以低层级加载过，先移到同一层。
            MessageBoxView box = Main.UI.ShowOrLoadView<MessageBoxView>(ViewLevel.TOP);
            if (box.transform.parent != transform.parent)
                box.transform.SetParent(transform.parent, false);
            box.transform.SetAsLastSibling();
            // 用 SetResult 而非 SetContent+SetAction：它会 SetActive(true) 恢复按钮，
            // 避免报告 loading 把按钮隐藏后这里弹窗关不掉。
            box.SetResult("请至少输入50个字，再提交", null, "确 定");
            return;
        }

        button.enabled = false;
        nextAction?.Invoke();
        Hide();
    }
}
