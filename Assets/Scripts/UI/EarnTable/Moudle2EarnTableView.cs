using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2EarnTableView : UIView
{
    public Button nextButton;
    public Transform table;
    private Action nextAction;
    public Describtion describtion;
    public GameObject describText;

    public GameObject item_salesAmount;
    public GameObject item_unitPrice;
    public GameObject item_totalSalesIncome;

    // 每月的总销售收入
    //double[] eachMonthTotalIncomeArr = new double[12];


    //ONLY for test, ONLY!!!
    void Start()
    {
        //Debug.Log("OnStart()");

        //// 模拟测试用
        //Main.MoudleControl.SetMoudle<Moudle2>();
        //Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        //Debug.Log("moudle: " + moudle);

        //moudle.data = new Moudle2Data();
        //Debug.Log("moudle.data: " + moudle.data);

        //// 模拟产品列表数据
        //moudle.data.productsList.Clear();
        //moudle.data.productsList.Add("1");
        //moudle.data.productsList.Add("2");
        //moudle.data.productsList.Add("3");
        //moudle.data.productsList.Add("4");
        //moudle.data.productsList.Add("5");
        //moudle.data.productsList.Add("6");

        //// 模拟产品各月销售数量数据
        //moudle.data.salesVolumeLi.Clear();
        //for (int productIdx = 0; productIdx < moudle.data.productsList.Count; productIdx++)
        //{
        //    List<float> eachMonthSalesLi = new List<float>();
        //    for (int i = 0; i < 12; i++)
        //    {
        //        eachMonthSalesLi.Add(1);
        //    }
        //    moudle.data.salesVolumeLi.Add(eachMonthSalesLi);
        //}

        //// 模拟各产品价格
        //moudle.data.productUnitPriceLi.Clear();
        //for (int i = 0; i < moudle.data.productsList.Count; i++)
        //{
        //    moudle.data.productUnitPriceLi.Add(100);
        //}

        //if (moudle)
        //{
        //    //double totalSalesIncome = 0;
        //    for (int productIdx = 0; productIdx < moudle.data.productsList.Count; productIdx++)
        //    {
        //        // 插入行：某产品的月销售量
        //        GameObject salesAmountGo = Instantiate(item_salesAmount);
        //        salesAmountGo.SetActive(true);
        //        salesAmountGo.transform.parent = table;
        //        salesAmountGo.transform.SetLocalPositionZ(0);
        //        salesAmountGo.transform.localScale = Vector3.one;

        //        salesAmountGo.transform.GetChild(0).GetComponent<Text>().text = "产品：" + (productIdx + 1) + "\n销售数量（件）";

        //        // 遍历行
        //        Transform salesAmountRow = salesAmountGo.transform.GetChild(1);
        //        for (int curMonth = 0; curMonth < salesAmountRow.childCount; curMonth++)
        //        {
        //            // 写入月销售量数据
        //            salesAmountRow.GetChild(curMonth).GetComponent<Text>().text =
        //                moudle.data.salesVolumeLi[productIdx][curMonth].ToString("F2");

        //            Debug.Log("salesAmount: " + moudle.data.salesVolumeLi[productIdx][curMonth]);
        //        }

        //        // 插入行：某产品的单价
        //        GameObject unitPriceGo = Instantiate(item_unitPrice);
        //        unitPriceGo.SetActive(true);
        //        unitPriceGo.transform.parent = table;
        //        unitPriceGo.transform.SetLocalPositionZ(0);
        //        unitPriceGo.transform.localScale = Vector3.one;

        //        unitPriceGo.transform.GetChild(0).GetComponent<Text>().text = "产品：" + (productIdx + 1) + "\n销售单价（元）";

        //        // 遍历行
        //        Transform unitPriceRow = unitPriceGo.transform.GetChild(1);
        //        for (int curMonth = 0; curMonth < unitPriceRow.childCount; curMonth++)
        //        {
        //            double curUnitPrice = moudle.data.productUnitPriceLi[productIdx];
        //            Debug.Log("curUnitPrice: " + curUnitPrice);

        //            // 写入单价数据
        //            unitPriceRow.GetChild(curMonth).GetComponent<Text>().text = curUnitPrice.ToString("F2");

        //            // 计算当月销售收入 = 当前产品单价 * 当前产品当月销量
        //            double curMonthSalesIncome = curUnitPrice * moudle.data.salesVolumeLi[productIdx][curMonth];
        //            Debug.Log("curMonthSalesIncome: " + curMonthSalesIncome);

        //            // 累计当月总销售收入
        //            eachMonthTotalIncomeArr[curMonth] += curMonthSalesIncome;
        //        }
        //    }

        //    // 最后插入 总销售收入
        //    GameObject totalSalesIncomeGo = Instantiate(item_totalSalesIncome);
        //    totalSalesIncomeGo.SetActive(true);
        //    totalSalesIncomeGo.transform.parent = table;
        //    totalSalesIncomeGo.transform.SetLocalPositionZ(0);
        //    totalSalesIncomeGo.transform.localScale = Vector3.one;

        //    // 遍历行
        //    Transform totalSalesIncomeRow = totalSalesIncomeGo.transform.GetChild(1);
        //    for (int curMonth = 0; curMonth < totalSalesIncomeRow.childCount; curMonth++)
        //    {
        //        totalSalesIncomeRow.GetChild(curMonth).GetComponent<Text>().text = eachMonthTotalIncomeArr[curMonth].ToString("F2");

        //        Debug.Log("totalSalesIncomeRow.GetChild(curMonth): " + eachMonthTotalIncomeArr[curMonth].ToString("F2"));
        //    }
        //}

        //// 动态高度
        //Vector2 size = table.parent.GetComponent<RectTransform>().sizeDelta;
        //size.y = 80 * table.childCount;
        //table.parent.GetComponent<RectTransform>().sizeDelta = size;

        //describText.gameObject.SetClick(SetDescribe);
    }

    // 本视图动态生成的行，重建时先清掉，避免和模板行/上一次的行混在一起
    private readonly List<GameObject> generatedRows = new List<GameObject>();

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }
        nextButton.onClick.AddListener(ButtonEvent);
        FillTable();
        describText.gameObject.SetClick(SetDescribe);
    }

    /// <summary>
    /// 用当前 data 重建整张表。OnInit 和 OnShow 都会调用：
    /// 前序步骤（定价/月销量）可能在 OnInit 之后又改过共享数据，再次显示时必须覆盖取用最新值。
    /// </summary>
    private void FillTable()
    {
        foreach (GameObject old in generatedRows)
        {
            if (old == null) continue;
            old.transform.SetParent(null, false);
            old.SetActive(false);
            Destroy(old);
        }
        generatedRows.Clear();

        Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        if (!moudle) return;
        var d = moudle.data;

        // 先清零再累加：模拟数据可能预填过 1400，不清零会与本次计算双算
        for (int m = 0; m < d.eachProductSalesIncomeMonthlyArr.Length; m++)
            d.eachProductSalesIncomeMonthlyArr[m] = 0;

        for (int productIdx = 0; productIdx < d.productsList.Count; productIdx++)
        {
            List<int> sales;
            if (!d.monthlySalesVolumeDic.TryGetValue(productIdx, out sales)) continue;
            double curUnitPrice = productIdx >= 0 && productIdx < d.productUnitPriceLi.Count
                ? d.productUnitPriceLi[productIdx] : 0d;

            // 插入行：某产品的月销售量
            GameObject salesAmountGo = Instantiate(item_salesAmount);
            generatedRows.Add(salesAmountGo);
            salesAmountGo.SetActive(true);
            salesAmountGo.transform.parent = table;
            salesAmountGo.transform.SetLocalPositionZ(0);
            salesAmountGo.transform.localScale = Vector3.one;

            salesAmountGo.transform.GetChild(0).GetComponent<Text>().text =
                "产品：" + (productIdx + 1) + "\n销售数量（件）";

            Transform salesAmountRow = salesAmountGo.transform.GetChild(1);
            for (int curMonth = 0; curMonth < salesAmountRow.childCount; curMonth++)
            {
                int curSales = curMonth < sales.Count ? sales[curMonth] : 0;
                salesAmountRow.GetChild(curMonth).GetComponent<Text>().text = curSales.ToString("F2");
            }

            // 插入行：某产品的单价
            GameObject unitPriceGo = Instantiate(item_unitPrice);
            generatedRows.Add(unitPriceGo);
            unitPriceGo.SetActive(true);
            unitPriceGo.transform.parent = table;
            unitPriceGo.transform.SetLocalPositionZ(0);
            unitPriceGo.transform.localScale = Vector3.one;

            unitPriceGo.transform.GetChild(0).GetComponent<Text>().text =
                "产品：" + (productIdx + 1) + "\n销售单价（元）";

            Transform unitPriceRow = unitPriceGo.transform.GetChild(1);
            for (int curMonth = 0; curMonth < unitPriceRow.childCount; curMonth++)
            {
                unitPriceRow.GetChild(curMonth).GetComponent<Text>().text = curUnitPrice.ToString("F2");

                if (curMonth >= sales.Count) continue;
                double curMonthSalesIncome = curUnitPrice * sales[curMonth];
                if (curMonth < d.eachProductSalesIncomeMonthlyArr.Length)
                    d.eachProductSalesIncomeMonthlyArr[curMonth] += curMonthSalesIncome;
            }
        }

        // 最后插入 （各产品）总销售收入/月
        GameObject totalSalesIncomeGo = Instantiate(item_totalSalesIncome);
        generatedRows.Add(totalSalesIncomeGo);
        totalSalesIncomeGo.SetActive(true);
        totalSalesIncomeGo.transform.parent = table;
        totalSalesIncomeGo.transform.SetLocalPositionZ(0);
        totalSalesIncomeGo.transform.localScale = Vector3.one;

        Transform totalSalesIncomeRow = totalSalesIncomeGo.transform.GetChild(1);
        for (int curMonth = 0; curMonth < totalSalesIncomeRow.childCount; curMonth++)
        {
            double curIncome = curMonth < d.eachProductSalesIncomeMonthlyArr.Length
                ? d.eachProductSalesIncomeMonthlyArr[curMonth] : 0d;
            totalSalesIncomeRow.GetChild(curMonth).GetComponent<Text>().text = curIncome.ToString("F2");
        }

        // 动态高度
        Vector2 size = table.parent.GetComponent<RectTransform>().sizeDelta;
        size.y = 80 * table.childCount;
        table.parent.GetComponent<RectTransform>().sizeDelta = size;
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        // 前序步骤可能在 OnInit 之后又更新过定价/销量，这里用最新 data 覆盖重建
        FillTable();
    }

    void SetDescribe(GameObject obj)
    {
        describtion.SetText("汇总所有产品的数量*各自单价");
        describtion.SetItem(obj);
    }

    //void SetEarn(int j)
    //{
    //    string num = table.GetChild(0).GetChild(j).GetComponent<InputField>().text;
    //    string price = table.GetChild(1).GetChild(j).GetComponent<InputField>().text;
    //    if (string.IsNullOrEmpty(num) && string.IsNullOrEmpty(price))
    //    {
    //        table.GetChild(2).GetChild(j).GetComponent<Text>().text = (float.Parse(num) * float.Parse(price)).ToString();
    //    }
    //    else
    //    {
    //        table.GetChild(2).GetChild(j).GetComponent<Text>().text = "";
    //    }
    //}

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
