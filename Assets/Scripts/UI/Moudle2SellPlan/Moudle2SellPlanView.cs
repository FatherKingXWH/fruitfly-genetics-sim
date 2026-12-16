using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SellPlanView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Button addButton;
    public GameObject sellPlan;

    // 仅测试用 tets only
    void Start()
    {
        //addButton.onClick.AddListener(AddSellPlan);
    }

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        nextButton.onClick.AddListener(ButtonEvent);
        addButton.onClick.AddListener(AddSellPlan);
        RefreshTable();
    }

    protected virtual void ButtonEvent()
    {
        if (table.childCount < 1)
        {
            return;
        }

        bool hasEmpty = false;
        foreach (var input in table.GetComponentsInChildren<InputField>())
        {
            Vector3 temp = input.transform.position;
            // input值为空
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
            // input值不为空
            else
            {
                // 特征描述(InputField2) < 10字符
                if (input.name.Contains("2") && input.text.Length < 10)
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
        }

        if (hasEmpty == false)
        {
            nextAction?.Invoke();
            Hide();
        }
    }

    void AddSellPlan()
    {
        GameObject plan = Instantiate(sellPlan);
        plan.GetComponentInChildren<Button>().onClick.AddListener(delegate
        {
            DestroyImmediate(plan);
            RefreshTable();
        });
        plan.SetActive(true);
        plan.transform.SetParent(table);
        plan.transform.SetLocalPositionZ(0);
        plan.transform.localScale = Vector3.one;
        RefreshTable();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    void RefreshTable()
    {
        table.GetComponent<VerticalLayoutGroup>().enabled = false;
        if (table.childCount > 0)
        {
            // 序号
            for (int i = 0; i < table.childCount; i++)
            {
                table.GetChild(i).GetChild(0).GetChild(0).GetComponent<Text>().text = (i + 1).ToString();
            }
        }
        table.GetComponent<VerticalLayoutGroup>().enabled = true;

        Vector2 sizeDelta = table.parent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 62 * (table.childCount + 1);
        table.parent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        table.parent.parent.parent.Find("Slider").gameObject.SetActive(
            table.parent.GetComponent<RectTransform>().sizeDelta.y > table.parent.parent.parent.GetComponent<RectTransform>().sizeDelta.y);

        // 限制产品数量，最多6个
        if (table.childCount >= 6)
        {
            addButton.interactable = false;
            addButton.GetComponentInChildren<Text>().color = Color.grey;
        }
        else
        {
            addButton.interactable = true;
            addButton.GetComponentInChildren<Text>().color = Color.white;
        }
    }

    public List<string> GetTable()
    {
        List<string> list = new List<string>();
        for (int i = 0; i < table.childCount; i++)
        {
            list.Add(table.GetChild(i).GetChild(0).Find("InputField1").GetComponent<InputField>().text);
        }
        return list;
    }

#if UNITY_EDITOR
    // 跳步调试用：给产品列表塞 N 行模拟数据（产品名 + 特征描述）
    public void MockFillRows(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject plan = Instantiate(sellPlan);
            plan.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                DestroyImmediate(plan);
                RefreshTable();
            });
            plan.SetActive(true);
            plan.transform.SetParent(table);
            plan.transform.SetLocalPositionZ(0);
            plan.transform.localScale = Vector3.one;

            plan.transform.GetChild(0).Find("InputField1").GetComponent<InputField>().text = "测试商品_" + (i + 1);
            // 特征描述需 ≥10 字符
            plan.transform.GetChild(0).Find("InputField2").GetComponent<InputField>().text = "这是测试商品" + (i + 1) + "的特征描述";
        }
        RefreshTable();

        // 模拟数据也要写回共享 data，否则后续表读到的是默认的 测试商品_0/1/2
        Moudle2 m = (Moudle2)Main.MoudleControl.moudle;
        if (m != null && m.data != null)
            m.data.productsList = GetTable();
    }
#endif
}
