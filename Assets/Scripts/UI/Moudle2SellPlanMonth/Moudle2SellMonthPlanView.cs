using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SellMonthPlanView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public GameObject sellPlan;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        nextButton.onClick.AddListener(ButtonEvent);
    }

    protected virtual void ButtonEvent()
    {
        bool hasEmpty = false;
        foreach (var input in table.GetComponentsInChildren<InputField>())
        {
            Vector3 temp = input.transform.position;
            if (string.IsNullOrEmpty(input.text))
            {
                hasEmpty = true;
                nextButton.enabled = false;
                input.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
                {
                    input.transform.position = temp;
                    nextButton.enabled = true;
                });
            }
        }

        if (!hasEmpty)
        {
            //Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
            //if (moudle)
            //{
            //    List<List<int>> mainTemp = new List<List<int>>();
            //    for (int i = 1; i < table.transform.childCount; i++)
            //    {
            //        Debug.LogError($"mainTemp:添加第几个子物体入销售量表 {i}");
            //        List<int> temp = new List<int>();
            //        for (int j = 0; j < table.transform.GetChild(i).GetChild(1).childCount; j++)
            //        {
            //            int num =
            //                int.Parse(table.transform.GetChild(i).GetChild(1).GetChild(j).GetComponentInChildren<InputField>().text);
            //            Debug.Log("Moudle2SellMonthPlanView() num: " + num);
            //            temp.Add(num);
            //        }
            //        mainTemp.Add(temp);
            //    }
            //    moudle.data.monthlySalesVolumeDic = mainTemp;
            //}

            nextAction?.Invoke();
            Hide();
        }
    }

    void AddSellPlan(string name)
    {
        GameObject plan = Instantiate(sellPlan);
        plan.transform.GetChild(0).GetComponent<Text>().text = name;
        plan.SetActive(true);
        plan.transform.SetParent(table);
        plan.transform.SetLocalPositionZ(0);
        plan.transform.localScale = Vector3.one;
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    public void SetTable(List<string> sellList)
    {
        if (table.childCount > 1)
        {
            for (int i = 1; i < table.childCount; i++)
            {
                Destroy(table.GetChild(i).gameObject);
            }
        }

        Vector2 size = table.parent.GetComponent<RectTransform>().sizeDelta;
        size.x = 180 + 500 * sellList.Count;
        table.parent.GetComponent<RectTransform>().sizeDelta = size;

        for (int i = 0; i < sellList.Count; i++)
        {
            AddSellPlan(sellList[i]);
        }
    }
}
