using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2View1 : UIView
{
    public Button button;
    public Text contentText;
    public Transform toggleParent;
    protected List<string> contentList;
    protected Action nextAction;
    Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        // 企业类型
        contentList = new List<string>
        {
            "\u3000\u3000贸易企业是专门从事商品交换的国民经济部门，是商品流转的主要渠道，所以其销售量(额)占社会全部商品销售量(额)较大份额。贸易企业，是主要从事商品流通活动的企业，包括各种个体或私营商业企业、合伙制商业企业和公司制企业，是贸易或商业活动的主体。",
            "\u3000\u3000服务企业，是指从事现行营业税“服务业”科目规定的经营活动的企业。服务型企业的经营理念是一切以顾客的需求为中心。其工作重心是以产品为载体，为顾客提供完整的服务，其利润总额中，提供服务所创造的利润占据重要比例。",
            "\u3000\u3000农林牧渔企业是指从事农业、林业、畜牧业和渔业生产活动的企业，是农业的统称，是指通过种植、养殖、采集、渔猎等生产经营而取得产品的盈利性经济组织。有广义与狭义之分。前者包括从事农作物栽培业、林业、畜牧业、渔业和副业等生产经营活动的企业；后者仅指种植业，或指从事作物栽培的企业。",
            "\u3000\u3000制造业企业是指以制造业行业业务为主营业务，固定资产投入使用当年的主营业务收入占企业收入总额50%（不含）以上的企业。在具体判断时，可以通过企业的主营业务收入来判断其是否为制造业企业。如果一个企业的主营业务收入中，制造业的收入占据了企业收入总额的50%（不含）以上，那么该企业可以被认定为制造业企业。同时，制造业企业的特征也包括了以盈利为目的、从事工业生产经营活动、自主经营、自负盈亏、独立核算以及具有法人资格等‌。"
        };

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(StartLab);
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            toggleParent.GetChild(i).gameObject.SetClick(LoadContent);
        }
        if (contentText)
            contentText.text = contentList[0];
        else
        {
            Debug.LogError($"contentText为空");
        }
    }

    protected virtual void LoadContent(GameObject obj)
    {
        int idx = int.Parse(obj.name);


        contentText.text = contentList[idx];

        contentText.LateFramePunctuationFormat();
    }

    protected virtual void LoadContentView2(GameObject obj)
    {
        int idx = int.Parse(obj.name);
        contentText.text = contentList[idx];

        // 260620 只允许为个体工商户
        if (idx == 0)
        {
            button.gameObject.SetActive(true);
        }
        else
        {
            button.gameObject.SetActive(false);
        }

        contentText.LateFramePunctuationFormat();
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
        // 设定企业类型
        moudle.data.enterpriseType = moudle.Action2List[GetChooseNum()];
        Debug.Log("moudle.data.enterpriseType: " + moudle.data.enterpriseType);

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
