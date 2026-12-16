using SK.Framework.UI;
using System;
using UnityEngine.UI;

public class Moudle2EarnTableView3 : UIView
{
    public Button nextButton;
    public Text contentText;
    private Action nextAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }

        nextButton.onClick.AddListener(ButtonEvent);
        contentText.text = "\u3000\u30001.大家开办企业如果申请贷款，制定销售成本计划表、现金流量计划表时还需将贷款本金与贷款利息考虑进去，其中销售与成本计划表仅需在成本中考虑贷款利息，不考虑贷款本金，但是现金流量计划表中均需考虑贷款利息与贷款本金，贷款本金包含在现金流入的明细中，贷款本息包含在现金流出明细中。\n\u3000\u30002.折旧与摊销金额仅包含在销售与成本计划中，制定现金流量计划时不考虑折旧与摊销费用，因为不是现金支出。\n\u3000\u3000具体如下：";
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
