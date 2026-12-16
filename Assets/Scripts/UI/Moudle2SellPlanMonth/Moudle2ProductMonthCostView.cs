using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2ProductMonthCostView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public GameObject sellPlan;

    Moudle2CostTableView1 ctv1;
    int curProduxtIdx;

    // 未舍入的真实单位成本（total/sales）。界面显示 F2=0.33 只是展示值，
    // 重算总成本/Confirm 写回都必须用这个真实值，否则 30*0.33=9.90 而不是 10.00。
    private double cachedMonthlyPerCost;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        ctv1 = Main.UI.GetView("Moudle2CostTableView1").RectTransform.transform.GetComponent<Moudle2CostTableView1>();
        nextButton.onClick.AddListener(ButtonEvent);

        // 月销售量表头：两行提示 + 橙色（总成本/单位成本列在 prefab 里已是纯 Text，只有本列可编辑）
        Text salesHeader = table_MonthlySalesVolume.parent.Find("ItemName").GetComponent<Text>();
        salesHeader.text = "月销售量\n（修改本列）";
        salesHeader.color = new Color(1f, 0.647f, 0f, 1f);
    }

    /// <summary>总成本列是纯 Text（照抄单位成本列），直接取 Text 显示/读取。</summary>
    private Text GetTotalCostText(int idx)
    {
        return table_MonthlyTotalCost.GetChild(idx).GetComponentInChildren<Text>(true);
    }

    protected virtual void ButtonEvent()
    {
        //bool hasEmpty = false;
        //foreach (var input in table.GetComponentsInChildren<InputField>())
        //{
        //    Vector3 temp = input.transform.position;
        //    if (string.IsNullOrEmpty(input.text))
        //    {
        //        hasEmpty = true;
        //        nextButton.enabled = false;
        //        input.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
        //        {
        //            input.transform.position = temp;
        //            nextButton.enabled = true;
        //        });
        //    }
        //}
        //// 无空数据
        //if (!hasEmpty)
        //{
        //    Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        //    //if (moudle)
        //    //{
        //    //    List<List<int>> mainTemp = new List<List<int>>();
        //    //    for (int i = 1; i < table.transform.childCount; i++)
        //    //    {
        //    //        Debug.LogError($"mainTemp:添加第几个子物体入销售量表 {i}");
        //    //        List<int> temp = new List<int>();
        //    //        for (int j = 0; j < table.transform.GetChild(i).GetChild(1).childCount; j++)
        //    //        {
        //    //            int num =
        //    //                int.Parse(table.transform.GetChild(i).GetChild(1).GetChild(j).GetComponentInChildren<InputField>().text);
        //    //            Debug.Log("Moudle2SellMonthPlanView() num: " + num);
        //    //            temp.Add(num);
        //    //        }
        //    //        mainTemp.Add(temp);
        //    //    }
        //    //    moudle.data.monthlySalesVolumeDic = mainTemp;
        //    //}

        //    // 对应的输入框改为【已调整】
        //    ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().text = "已调整";
        //    ctv1.table_MonthlyCost.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().text = "已调整";

        //    // 且禁止输入
        //    ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().enabled = false;
        //    ctv1.table_MonthlyCost.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().enabled = false;

        //    //nextAction?.Invoke();
        //    Hide();
        //}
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

    public Text text_ProductName;
    public Transform table_MonthlySalesVolume;
    public Transform table_MonthlyTotalCost;
    public Transform table_MonthlyPerCost;

    /// <summary>
    /// 设置产品数据
    /// </summary>
    /// <param name="_idx">产品序列</param>
    /// <param name="_name">产品名</param>
    /// <param name="monthlySalesVolume">月销售量</param>
    /// <param name="monthlyTotalCost">月总成本</param>
    public void SetProductData(int _idx, string _name, int monthlySalesVolume, double monthlyTotalCost)
    {
        curProduxtIdx = _idx;
        text_ProductName.text = _name;

        // 缓存未舍入真实单价，供重算/写回使用（界面只显示 F2）
        cachedMonthlyPerCost = monthlySalesVolume != 0 ? monthlyTotalCost / monthlySalesVolume : 0;
        double monthlyPerCost = cachedMonthlyPerCost;

        for (int i = 0; i < 12; i++)
        {
            table_MonthlySalesVolume.GetChild(i).GetComponentInChildren<InputField>().text = monthlySalesVolume.ToString();
            GetTotalCostText(i).text = monthlyTotalCost.ToString("F2");
            table_MonthlyPerCost.GetChild(i).GetComponentInChildren<Text>().text = monthlyPerCost.ToString("F2");
        }
    }

    // 输入【月购买原材料与商品 月销售量】
    // 新规则：改销量时单位成本不变，总成本 = 销量 × 单位成本（原来反过来动单位成本）。
    public void OnInputFileldEditDone_MonthlySalesVolume(int idx)
    {
        InputField salesInput = table_MonthlySalesVolume.GetChild(idx).GetComponentInChildren<InputField>();
        Text perCostText = table_MonthlyPerCost.GetChild(idx).GetComponentInChildren<Text>();
        Text totalCostText = GetTotalCostText(idx);

        if (string.IsNullOrEmpty(salesInput.text) == false && cachedMonthlyPerCost != 0)
        {
            // 单位成本固定为 SetProductData 时缓存的未舍入真实单价（界面 F2 显示 0.33 只是展示值），
            // 总成本随销量重算：30 * 0.3333... = 10.00，而不是 30 * 0.33 = 9.90。
            double curMonthlySalesVolume = int.Parse(salesInput.text);
            double curMonthlyTotalCost = curMonthlySalesVolume * cachedMonthlyPerCost;

            totalCostText.text = curMonthlyTotalCost.ToString("F2");
            // 单位成本列不动：perCostText.text 保持原值
        }
        else
        {
            totalCostText.text = "0.00";
        }
    }

    // 总成本列现在只读，该方法保留兼容 prefab 上的旧事件；单位成本不再随总成本变化。
    public void OnInputFileldEditDone_MonthlyCost(int idx)
    {
        // 只读列不会触发编辑回调，保留空实现避免 prefab 事件绑定报错。
    }

    public void OnBtnClick_Confirm()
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
        // 无空数据
        if (!hasEmpty)
        {
            //todo 存储产品相关数据
            Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
            if (moudle)
            {
                if (ctv1 == null)
                {
                    ctv1 = Main.UI.GetView("Moudle2CostTableView1").RectTransform.transform.GetComponent<Moudle2CostTableView1>();
                }

                // 月销量列表
                List<int> tempMonthlySalesVolumeLi = new List<int>();
                // 月总成本列表
                List<double> tempMonthlyTotalCostLi = new List<double>();
                // 月单位成本列表
                List<double> tempMonthlyUnitCostLi = new List<double>();

                for (int monthIdx = 0; monthIdx < 12; monthIdx++)
                {
                    // 月销量
                    int curMonthlySalesVolume = int.Parse(table_MonthlySalesVolume.GetChild(monthIdx).GetComponentInChildren<InputField>().text);
                    // 月总成本（只读文本）
                    Text totalCostText = GetTotalCostText(monthIdx);
                    double curMonthlyTotalCost = double.Parse(totalCostText.text);
                    // 月单位成本：写回缓存的未舍入真实单价，不能用 F2 显示值或总成本/销量反推
                    double curMonthlyUnitCost = cachedMonthlyPerCost;

                    tempMonthlySalesVolumeLi.Add(curMonthlySalesVolume);
                    tempMonthlyTotalCostLi.Add(curMonthlyTotalCost);
                    tempMonthlyUnitCostLi.Add(cachedMonthlyPerCost);
                }

                // key不存在
                if (moudle.data.monthlySalesVolumeDic.ContainsKey(curProduxtIdx) == false)
                {
                    // 新增
                    moudle.data.monthlySalesVolumeDic.Add(curProduxtIdx, tempMonthlySalesVolumeLi);
                    moudle.data.monthlyTotalCostDic.Add(curProduxtIdx, tempMonthlyTotalCostLi);
                    moudle.data.monthlyUnitCostDic.Add(curProduxtIdx, tempMonthlyUnitCostLi);
                }
                // key存在
                else
                {
                    // 更新
                    moudle.data.monthlySalesVolumeDic[curProduxtIdx] = tempMonthlySalesVolumeLi;
                    moudle.data.monthlyTotalCostDic[curProduxtIdx] = tempMonthlyTotalCostLi;
                    moudle.data.monthlyUnitCostDic[curProduxtIdx] = tempMonthlyUnitCostLi;
                }
            }

            // 对应的输入框改为【已调整】
            if (ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().text.Contains("已调整") == false){
                ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().contentType = InputField.ContentType.Standard;
                ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().text += "\n(已调整)";

                ctv1.table_MonthlyCost.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().contentType = InputField.ContentType.Standard;
                ctv1.table_MonthlyCost.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().text += "\n(已调整)";

                // 且禁止输入
                ctv1.table_MonthlySalesVolume.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().interactable = false;
                ctv1.table_MonthlyCost.GetChild(curProduxtIdx).GetComponentInChildren<InputField>().interactable = false;
            }


            // 产品对应的 购买并储存原材料和商品的费用(月)表 全部填好了
            if (ctv1.pmcvDic.Count >= moudle.data.productsList.Count)
            {
                // 显示 addDataButton
                ctv1.addDataButton.SetActive(true);
            }
            else
            {
                // 隐藏 addDataButton
                ctv1.addDataButton.SetActive(false);
            }

            gameObject.SetActive(false);
        }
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
