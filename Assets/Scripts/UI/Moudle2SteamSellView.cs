using SK.Framework;
using SK.Framework.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SteamSellView : Moudle2View1
{
    List<float> costList = new List<float> { 20000, 140000, 10000, 400000 };
    List<string> costStrList = new List<string> { "广告 ", "人员推销 ", "营业推广 ", "公共关系 " };
    public TextMeshProUGUI TMPContent;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        contentList = new List<string>
        {
            "<b>广告：</b>向你的顾客提供产品或服务信息，让他们有兴趣购买你的产品或服务。你可以通过报纸、杂志、广播电视等做广告。招贴画、小册子、铭牌、价格表和名片以及APP、论坛、微信、QQ等网络媒体也是你为企业及产品或服务做广告的途径。（2万一年）",
            "<b>人员推销：</b>你的企业派出销售人员与一个或一个以上可能成为购买你的产品或服务的人交谈，做口头陈述，说服顾客购买你的产品或服务，以达到促进和扩大销售的目的。（销售人员工资以及技术支持费用 13万-15万一年）",
            "<b>营业推广：</b>当顾客来到你的企业或以其他方式与你接触时，你要想方设法让他们购买你的产品或服务。营业推广的手段很多，例如，你可以用醒目的陈列、展示、竞赛活动吸引顾客，也可以用买一赠一等方式来刺激顾客的购买欲望。（1万以下）",
            "<b>公共关系：</b>企业为改善与社会公众的关系，加深公众对企业的认识、理解及支持，树立良好的企业形象，促进商品销售而进行一系列的促销活动。企业的公关活动主要有宣传类活动、交际类活动、赞助类活动、服务类活动、科普类活动、公关特别节目等。促销很费钱。为了降低费用，你要向美工、印刷商和其他专业人员询价。（30万-50万一年）",
        };
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(StartLab);
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            toggleParent.GetChild(i).gameObject.SetClick(LoadContent);
        }
        TMPContent.text = contentList[0];
    }

    protected override void LoadContent(GameObject obj)
    {
        // 取消其他选中
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            if (toggleParent.GetChild(i).gameObject != obj)
            {
                toggleParent.GetChild(i).GetComponent<Toggle>().isOn = false;
            }
        }
        TMPContent.text = contentList[int.Parse(obj.name)];

        //contentText.LateFramePunctuationFormat();
    }

    protected override void StartLab()
    {
        Moudle2 moudle2 = (Moudle2)Main.MoudleControl.moudle;
        if (moudle2)
        {
            for (int i = 0; i < toggleParent.childCount; i++)
            {
                if (toggleParent.GetChild(i).GetComponent<Toggle>().isOn)
                {
                    // 促销方式文字照常记录
                    moudle2.data.promotionWay += costStrList[i];

                    // 老师需求：人员推销的费用已包含在"招聘页"自动添加的销售员工资里（固定14万），
                    // 保险费也按这笔工资一起算。促销费里不能再重复收这 14 万，
                    // 否则"销售与成本计划表""现金流量表"会把同一笔钱算两遍（工资 + 促销费）。
                    // 因此选"人员推销"时只记文字，不往促销费加钱。
                    if (!costStrList[i].Contains("人员推销"))
                    {
                        moudle2.data.promotionFeeYearly += costList[i];
                    }
                }
            }
        }

        nextAction?.Invoke();
        Hide();
    }
}
