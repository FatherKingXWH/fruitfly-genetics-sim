using SK.Framework.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2CostSourceView : UIView
{
    public Button button;
    public TextMeshProUGUI contentText;
    public Text titleText;
    public Transform toggleParent;
    public Text TopText;
    protected List<string> contentList;
    protected List<string> titleList;
    protected Action nextAction;

    public GameObject panel_Policy;


    // 倒计时相关
    public GameObject text_Countdown;
    public Text text_Countdown_Num;
    // 是否某条款已完成倒计时
    bool[] isOptionCountdownDone = { false, false, false, false, false, false };

    int countdown;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);

        // 初始化
        isOptionCountdownDone = new bool[] { false, false, false, false, false, false };
        contentList = new List<string>
        {
            "\u3000\u3000从朋友或亲戚处借钱是筹集启动资金最常见的做法。但是，一旦你的企业经营失败，亲戚朋友会因收不回自己的钱而责怪你。因此，从一开始，你就要向他们说明借钱给你具有一定的风险。为帮助他们了解你的企业，你要给他们一份你的创业计划书副本，并定期向他们报告创业进展情况。",
            "\u3000\u3000制造企业通常可以从供应商那里赊一部分账。不过，这也不容易，因为大多数供应商只有在弄清楚你的企业确实能够运转良好之后，才会允许你赊账。",
            "\u3000\u3000银行或其他金融机构是正规的金融部门，它们发放贷款时有严格的审批条件和审查程序。\n\u3000\u3000首先，它们会要求你填写一张借款申请表，并在表后附上你的创业计划书。\n\u3000\u3000其次，银行或其他金融机构般会要求你有贷款抵押品或质押品，如私人房产、银行存单、有价证券等。如以私人房产作抵押，你还要办理房产价值评估以及公证等手续。而且，银行或其他金融机构为了降低风险，一般不会按抵押品的实际价值向你发放贷款。它们通常要确保抵押资产的价值高于你的贷款额和未付利息额。如果你的企业经营失败，你将失去这些个人资产。可见，向正规金融部门贷款是不易的，即使你有抵押品，它们还是会提出不同的利率和贷款条件。",
            "\u3000\u3000天使投资属于个人投资行为，手续简便，是由自由投资者或非正式风险投资机构对原创项目构思或小型初创企业进行的一次性前期投资，主要面向初创期和种子期的企业。天使投资人一般不参与管理，投资金额较小，对创业项目的审查不太严格且不涉足投资人不熟悉的行业，大都基于投资人的主观判断或喜好而做出投资决定。\n\u3000\u3000很多天使投资是通过朋友、亲戚或社交圈介绍达成的。如果你想让天使投资人投资你的企业项目，你就不能忽视对自身信用资质、良好口碑的培养，而且还要为此准备好企业运营和财务方面的信息和数据。",
            "\u3000\u3000风险投资简称VC(Venture Capital)，其投资对象一般是具有高科技、高成长潜力的企业。风险投资一般金额较大，不需要抵押，也不需要偿还，投资期限至少3年，5<voffset=-0.4em>~</voffset>7年比较常见，投资方式通常是以投资换股权，投资的目的不是控股，而是追求超额回报。当被投资企业增值后，风险投资人会通过上市、收购兼并或其他股权转让方式撤出资本，实现增值。风险投资人选择投资对象时非常看重创业团队、项目的市场规模和赢利模式。",
            "\u3000\u3000目前，为鼓励创业，国家已经制定出台多种相关法规和优惠政策，创造了较为宽松的创业环境。其中，人力资源社会保障部门专门制定政策，为创业人员提供创业担保贷款；科技部门为高校科技人员和学生科技创业提供专项资金；农业部门为农业创业项目提供农业扶持资金等。所以，你在寻找资金时，也可以寻求相关政府部门的帮助。"
        };
        titleList = new List<string>
        {
            "从朋友或亲戚处借钱",
            "从供应商处赊购",
            "从银行或其他金融机构贷款",
            "天使投资",
            "风险投资",
            "从政府部门获取资金支持"
        };
        button.onClick.AddListener(StartLab);
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            //toggleParent.GetChild(i).GetComponent<Toggle>().onValueChanged.AddListener(LoadContent);
            toggleParent.GetChild(i).gameObject.SetClick(LoadContent);
        }


        // 默认开始第一条条款的倒计时
        StartCoroutine(Countdown(0));

        titleText.text = titleList[0];
        contentText.text = contentList[0];
    }

    public GameObject text_Countdown_Policy;
    public Text text_Countdown_Num_Policy;

    public GameObject btn_ClosePanel_Policy;
    public void OnBtnClick_ShowPolicyPanel()
    {
        StartCoroutine(Countdown_Policy());
        panel_Policy.SetActive(true);
    }

    // 政策文件
    IEnumerator Countdown_Policy()
    {
        text_Countdown_Policy.SetActive(true);
        btn_ClosePanel_Policy.gameObject.SetActive(false);

        int countdown;
#if UNITY_EDITOR
        // 本地测试减少等待时长
        countdown = 3;
#else
        countdown = 10;
#endif
        text_Countdown_Num_Policy.text = countdown.ToString();

        while (countdown > 0)
        {
            yield return new WaitForSeconds(1);
            countdown--;
            text_Countdown_Num_Policy.text = countdown.ToString();
        }

        text_Countdown_Policy.SetActive(false);
        btn_ClosePanel_Policy.gameObject.SetActive(true);
        yield return null;
    }

    bool isCanSelectOtherOne = false;

    // 贷款种类
    IEnumerator Countdown(int idx)
    {
        text_Countdown.SetActive(true);
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            // 倒计时期间，所有选项按钮不可交互
            toggleParent.GetChild(i).GetComponent<Toggle>().interactable = false;
        }
        isCanSelectOtherOne = false;

        // 倒计时期间，【继续】按钮隐藏
        button.gameObject.SetActive(false);

#if UNITY_EDITOR
        // 本地测试减少等待时长
        countdown = 3;
#else
        countdown = 10;
#endif
        text_Countdown_Num.text = countdown.ToString();

        while (countdown > 0)
        {
            yield return new WaitForSeconds(1);
            countdown--;
            text_Countdown_Num.text = countdown.ToString();
        }

        // 倒计时结束
        isOptionCountdownDone[idx] = true;

        text_Countdown.SetActive(false);
        button.gameObject.SetActive(true);

        // 倒计时结束，所有选项按钮可交互
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            toggleParent.GetChild(i).GetComponent<Toggle>().interactable = true;
        }

        isCanSelectOtherOne = true;

        yield return null;
    }

    public void SetTopCost(double num)
    {
        TopText.text = $"启动资金总额=汇总投资+流动资金总额={num}元\n启动资金金额来源及注意事项:<color=#2CF19FFF>（此处默认启动资金总金额来源都是学生自己的存款）</color>";
    }

    protected void LoadContent(GameObject obj)
    {
        // 不能选择其他选项
        if (isCanSelectOtherOne == false)
        {
            return;
        }
        int curIdx = int.Parse(obj.name);
        titleText.text = titleList[curIdx];
        contentText.text = contentList[curIdx];

        // 如果某条款倒计时没完成过，就开始倒计时
        if (isOptionCountdownDone[curIdx] == false)
        {
            StartCoroutine(Countdown(curIdx));
        }
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        toggleParent.GetChild(0).GetComponent<Toggle>().isOn = true;
        contentText.text = contentList[0];
    }

    public void SetAction(Action action)
    {
        nextAction = action;
    }

    protected virtual void StartLab()
    {
        nextAction?.Invoke();
        Hide();
    }

    public int GetChooseNum()
    {
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            if (toggleParent.GetChild(i).GetComponent<Toggle>().isOn)
            {
                return i;
            }
        }
        return 0;
    }
}
