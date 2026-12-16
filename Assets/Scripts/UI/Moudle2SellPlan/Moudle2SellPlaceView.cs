using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SellPlaceView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform toggles;
    private int num1;
    private int num2;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        nextButton.onClick.AddListener(ButtonEvent);
        for (int i = 0; i < toggles.childCount; i++)
        {
            int numNow_ = i;
            toggles.GetChild(i).GetComponent<Toggle>().onValueChanged.AddListener(RefreshTable);
            Transform temp = toggles.GetChild(i).GetChild(2);
            for (int j = 0; j < 2; j++)
            {
                temp.GetChild(j).GetComponent<Toggle>().onValueChanged.AddListener(delegate
                {
                    int numNow = j;

                    num1 = numNow_;
                    num2 = numNow;
                });
            }
        }
    }

    List<List<int>> rentList = new List<List<int>>
    {
        new List<int>{100000,150000,200000},
        new List<int>{120000,150000,180000},
        new List<int>{150000,200000,250000},
        new List<int>{50000,100000,150000}
    };

    List<List<string>> areaList = new List<List<string>>
    {
        new List<string>{ "50平以下", "100平以下", "100~200平"},
        new List<string>{ "50平以下", "100平以下", "100~200平"},
        new List<string>{ "50平以下", "100平以下", "100~200平"},
        new List<string>{ "50平以下", "100平以下", "100~200平"}
    };

    List<string> addressList = new List<string>
    {
        "小区、居民楼、政府机关",
        "地铁站、公交站、火车站附近",
        "写字楼、大型购物商场、市中心、商业中心",
        "郊区、工厂、机场附近"
    };

    protected virtual void ButtonEvent()
    {
        Moudle2 moudle2 = (Moudle2)Main.MoudleControl.moudle;
        Debug.LogWarning($"num1:{num1} num2:{num2}");

        moudle2.data.companyAddress = addressList[num1];
        moudle2.data.companyArea = areaList[num1][num2];
        moudle2.data.companyRent = rentList[num1][num2];

        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    void RefreshTable(bool doIsOn)
    {
        for (int i = 0; i < toggles.childCount; i++)
        {
            //bool isOn = toggles.GetChild(i).GetComponent<Toggle>().isOn;
            //if (isOn)
            //{
            //    num1 = i;
            //}
            toggles.GetChild(i).Find("Cost").gameObject.SetActive(toggles.GetChild(i).GetComponent<Toggle>().isOn);
        }
    }

    public void GetTable()
    {

    }
}
