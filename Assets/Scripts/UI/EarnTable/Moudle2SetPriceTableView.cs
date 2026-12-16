using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SetPriceTableView : UIView
{
    Moudle2 moudle;

    public Button nextButton;
    public Transform table;
    public GameObject mainItem;
    private Action nextAction;
    //public Button button1;
    //public Button button2;
    //public GameObject calculateCostPricePanel;
    public GameObject panel2;
    public Button closeButton1;
    public Button closeButton2;
    public GameObject item1;
    public GameObject item2;
    public Describtion describtion;

    // 成本加成定价法-成本利润率
    //public Text costProfitRatioText;
    //List<InputField> costProfitRatioInputFieldLi = new List<InputField>();

    // 竞争参照定价法-成本利润率 todo:动态绑定
    //public Text profitRatioText;

    // 产品单价链表
    //public double[] unitPriceArr = null;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }

        moudle = (Moudle2)Main.MoudleControl.moudle;
        if (moudle)
        {
            for (int i = 0; i < table.childCount; i++)
            {
                float num = moudle.data.monthlySalesVolumeDic[i].Sum() / 12;
                float price = 0;
                table.GetChild(0).GetChild(i).GetComponent<Text>().text = num.ToString();
                table.GetChild(1).GetChild(i).GetComponent<Text>().text = price.ToString();
                table.GetChild(2).GetChild(i).GetComponent<Text>().text = (num * price).ToString();
            }
        }

        // 继续
        nextButton.onClick.AddListener(ButtonEvent);

        //button1.onClick.AddListener(delegate { ShowPanel1(true); });
        //button2.onClick.AddListener(delegate { ShowPanel2(true); });

        closeButton1.onClick.AddListener(delegate
        {
            // 修复（反馈第38条）：没填完竞争对手价格与最终价格不能关闭详情面板
            if (curProductIdx >= 0 && curProductIdx < competitorUnitPriceArr_0.Length)
            {
                bool lackCompetitor0 = competitorUnitPriceArr_0[curProductIdx] <= 0;
                bool lackCompetitor1 = competitorUnitPriceArr_1[curProductIdx] <= 0;
                bool lackFinal = finalPriceArr[curProductIdx] <= 0;
                if (lackCompetitor0 || lackCompetitor1 || lackFinal)
                {
                    // 未填完，弹出提示，不关闭
                    Main.UI.ShowOrLoadView<MessageBoxView>().SetContent("请先填写竞争对手价格与最终价格，再进入下一步");
                    Main.UI.ShowOrLoadView<MessageBoxView>().SetAction(null, "确定");
                    return;
                }
            }
            calculateCostPricePanel.SetActive(false);
        });
        closeButton2.onClick.AddListener(delegate
        {
            ShowPanel2(false);
        });

        // 初始化
        //costProfitRatioInputFieldLi.Clear();
        //unitPriceArr = new double[moudle.data.productsList.Count];
        //Debug.Log("unitPriceArr length: " + unitPriceArr.Length);

        // 初始化需要保存的数据数组
        int arrSize = moudle.data.productsList.Count;
        textArr_CostPrice = new Text[arrSize];
        textArr_FinalPrice = new Text[arrSize];
        costProfitRatioArr = new double[arrSize];
        productSellPriceArr = new double[arrSize];
        competitorUnitPriceArr_0 = new double[arrSize];
        competitorUnitPriceArr_1 = new double[arrSize];
        finalPriceArr = new double[arrSize];

        for (int productIdx = 0; productIdx < moudle.data.productsList.Count; productIdx++)
        {
            GameObject go = Instantiate(mainItem);
            go.transform.SetParent(table);
            go.transform.SetLocalPositionZ(0);
            go.transform.localScale = Vector3.one;
            Transform numT = go.transform.GetChild(0);
            // 序号
            numT.GetChild(0).GetComponent<Text>().text = (productIdx + 1).ToString();
            // 产品名
            numT.GetChild(1).GetComponent<Text>().text = moudle.data.productsList[productIdx];
            // 加入到textArr_CostPrice数组
            textArr_CostPrice[productIdx] = numT.GetChild(2).GetComponent<Text>();
            // 【开始定价】按钮事件监听
            int selectIdx = productIdx;
            numT.GetComponentInChildren<Button>().onClick.AddListener(()=> {
                OnBtnClick_ShowSelectMonthPanel(selectIdx);
            });
            // 加入到textArr_FinalPrice数组
            textArr_FinalPrice[productIdx] = numT.GetChild(5).GetComponent<Text>();

            go.SetActive(true);
        }


        //for (int productIdx = 0; productIdx < moudle.data.productsList.Count; productIdx++)
        //{
        //    //panel1
        //    GameObject plan = Instantiate(item1);
        //    plan.SetActive(true);
        //    plan.transform.SetParent(calculateCostPricePanel.transform.GetChild(0).Find("Table"));
        //    plan.transform.SetLocalPositionZ(0);
        //    plan.transform.localScale = Vector3.one;

        //    // 序号
        //    plan.transform.GetChild(0).GetComponent<Text>().text = (productIdx + 1).ToString();
        //    // 月折旧与摊销费总计
        //    plan.transform.GetChild(1).GetComponent<Text>().text = moudle.data.totalAmortizationMonthly.ToString();
        //    // 月流动资金
        //    plan.transform.GetChild(2).GetComponent<Text>().text = moudle.data.workingCapitalMonthly.ToString("F2");

        //    // 【当前产品？】预测月平均销售量
        //    //Debug.LogError($"sellNumList:{moudle.data.salesVolumeLi.Count}");
        //    // 【当前产品？】总销售量 / 12
        //    double monthlySalesVolume‌ = moudle.data.monthlySalesVolumeDic[productIdx].Sum() / 12;
        //    monthlySalesVolume‌ = monthlySalesVolume‌ == 0 ? 1 : monthlySalesVolume‌;
        //    plan.transform.GetChild(3).GetComponent<Text>().text = monthlySalesVolume‌.ToString("F2");

        //    // 月成本总金额 = 月折旧与摊销总金额 + 月流动总金额
        //    plan.transform.GetChild(4).GetComponent<Text>().text = (moudle.data.totalAmortizationMonthly + moudle.data.workingCapitalMonthly).ToString("F2");

        //    // 【当前产品？】单位成本总金额 = (月成本总金额) / 预测月平均销售量
        //    double totalUnitCost = 0;
        //    totalUnitCost = (moudle.data.totalAmortizationMonthly + moudle.data.workingCapitalMonthly) / monthlySalesVolume‌;
        //    plan.transform.GetChild(5).GetComponent<Text>().text = totalUnitCost.ToString("F2");

        //    Transform item1Now = plan.transform;
        //    int selfIdx = productIdx;

        //    // 【手动填写】成本利润率
        //    plan.transform.GetChild(6).GetComponent<InputField>().onEndEdit.AddListener(delegate (string str)
        //    {
        //        double num = double.Parse(str);

        //        // 不含税的产品定价价格 = 单位产品成本金额 * (1 + 成本利润)
        //        double preTaxPrice = 0;
        //        preTaxPrice = totalUnitCost * (1 + num);
        //        item1Now.GetChild(7).GetComponent<Text>().text = preTaxPrice.ToString("F2");

        //        // 含税的产品定价价格 = 不含税的产品定价价格 * (1 + 3%)
        //        double withTaxPrice = 0;
        //        withTaxPrice = preTaxPrice * 1.03d;
        //        item1Now.GetChild(8).GetComponent<Text>().text = withTaxPrice.ToString("F2");

        //        Debug.Log("selfIdx: " + selfIdx);
        //        unitPriceArr[selfIdx] = withTaxPrice;
        //    });
        //    // 用于判断是否能继续下一步
        //    costProfitRatioInputFieldLi.Add(plan.transform.GetChild(6).GetComponent<InputField>());

        //    // 不含税的产品定价价格
        //    plan.transform.GetChild(7).GetComponent<Text>().text = "0";
        //    //(moudle.data.monthCost + moudle.data.salesVolumeLi[i].Sum() / moudle.data.salesVolumeLi[i].Sum()).ToString("F2");

        //    // 含税的产品定价价格
        //    plan.transform.GetChild(8).GetComponent<Text>().text = "0";
        //    //(moudle.data.monthCost + moudle.data.salesVolumeLi[i].Sum() / moudle.data.salesVolumeLi[i].Sum() * 1.03f).ToString("F2");

        //    //panel2
        //    //plan = Instantiate(item2);
        //    //plan.SetActive(true);
        //    //plan.transform.SetParent(panel2.transform.GetChild(0).Find("Table"));
        //    //plan.transform.SetLocalPositionZ(0);
        //    //plan.transform.localScale = Vector3.one;

        //    //plan.transform.GetChild(1).GetChild(0).GetComponent<Text>().text = (productIdx + 1).ToString();

        //    //mainPanel
        //    GameObject mainPlan = Instantiate(mainItem);
        //    mainPlan.SetActive(true);
        //    mainPlan.transform.SetParent(table);
        //    mainPlan.transform.SetLocalPositionZ(0);
        //    mainPlan.transform.localScale = Vector3.one;

        //    mainPlan.transform.GetChild(0).GetChild(0).GetComponent<Text>().text = (productIdx + 1).ToString();
        //    mainPlan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = moudle.data.productsList[productIdx];

        //    // 成本加成定价金额
        //    table.GetChild(curProductIdx).GetChild(0).GetChild(2).GetComponent<Text>().text = "待定";
        //    // 按钮事件
        //    mainPlan.transform.GetChild(0).GetChild(2).GetChild(0).GetComponent<Button>().onClick.AddListener(
        //            () => OnBtnClick_ShowSelectMonthPanel(selfIdx)
        //        );
        //    // 显示按钮
        //    mainPlan.transform.GetChild(0).GetChild(2).GetChild(0).gameObject.SetActive(true);

        //    // 竞争参照定价金额
        //    //table.GetChild(curProductIdx).GetChild(0).GetChild(3).GetComponent<Text>().text = "待定";
        //    // 输入框事件
        //    InputField selfIF = mainPlan.transform.GetChild(0).GetChild(3).GetComponent<InputField>();
        //    selfIF.onEndEdit.AddListener(
        //         (string text) =>
        //         {

        //             double num = double.Parse(text);
        //             if (num < 0)
        //             {
        //                 num = 0;
        //             }
        //             selfIF.text = num.ToString("F2");
        //         }
        //        );
        //    // 显示按钮
        //    //mainPlan.transform.GetChild(0).GetChild(3).GetChild(0).gameObject.SetActive(true);

        //    moudle.data.sellPrice1.Add(0);
        //    moudle.data.sellPrice2.Add(0);
        //    moudle.data.sellPrice3.Add(0);
        //}

        //Vector2 sizeDelta = table.parent.GetComponent<RectTransform>().sizeDelta;
        //sizeDelta.y = 60 * table.childCount;
        //table.parent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        //GetComponentInChildren<ScrollSlider>().gameObject.SetActive(
        //    table.parent.GetComponent<RectTransform>().sizeDelta.y > table.parent.parent.parent.GetComponent<RectTransform>().sizeDelta.y);

        //Transform title = calculateCostPricePanel.transform.GetChild(0).GetChild(0);
        //for (int i = 0; i < title.childCount; i++)
        //{
        //    title.GetChild(i).gameObject.SetClick(ClickTitle);
        //}

    }


    Dictionary<string, string> desctibDic = new Dictionary<string, string>
    {
        {"月折旧与摊销费用","固定资产月折旧总额+无形资产月摊销总额+一次性装修费月摊销额" },
        //{"月流动资金","" },
        {"预测月平均销售量","前面预测的各产品全年销售总量/经营的月数" },
        {"月成本总金额","月折旧与摊销总金额+月流动总金额" },
        {"单位成本总金额","月成本总金额/产品预测月平均销售额" },
        {"不含税的产品定价价格","单位产品成本金额*（1+成本利润率）" },
        {"含税的产品定价价格","不含税定价价格*(1+3%)" },
    };
    void ClickTitle(GameObject obj)
    {
        if (desctibDic.ContainsKey(obj.name))
        {
            describtion.SetText(desctibDic[obj.name]);
            describtion.SetItem(obj);
        }
    }

    int curProductIdx = 0;
    public Text text_ProductName;
    public GameObject[] btnsArr_Month;
    public GameObject selectMonthPanel;
    public void OnBtnClick_ShowSelectMonthPanel(int _productIdx)
    {
        curProductIdx = _productIdx;
        text_ProductName.text = "产品：" + moudle.data.productsList[_productIdx];
        // 显示【月总成本】
        for (int monthIdx = 0; monthIdx < btnsArr_Month.Length; monthIdx++)
        {
            btnsArr_Month[monthIdx].GetComponentInChildren<Text>().text = (monthIdx + 1) + "月："
                + moudle.data.monthlyTotalCostDic[_productIdx][monthIdx] + "元";
        }

        //模拟点击一下 
        OnBtnClick_SelectMonth(curSelectedMonthIdx);
        selectMonthPanel.SetActive(true);
    }

    /// <summary>
    /// 当前选中月份
    /// </summary>
    int curSelectedMonthIdx = 0;
    /// <summary>
    /// 当前选中月份的月总成本
    /// </summary>
    double curSelectedMonthTotalCostPrice = 0;
    public Sprite spr_Unselected;
    public Sprite spr_Selected;
    public void OnBtnClick_SelectMonth(int _monthIdx)
    {
        for (int i = 0; i < btnsArr_Month.Length; i++)
        {
            btnsArr_Month[i].GetComponent<Image>().sprite = spr_Unselected;
        }

        curSelectedMonthIdx = _monthIdx;
        btnsArr_Month[curSelectedMonthIdx].GetComponent<Image>().sprite = spr_Selected;

        // 当前选中月份的月总成本
        curSelectedMonthTotalCostPrice = moudle.data.monthlyTotalCostDic[curProductIdx][curSelectedMonthIdx];

        Debug.Log("curCostPrice: " + curSelectedMonthTotalCostPrice);
    }

    public GameObject calculateCostPricePanel;
    public void OnBtnClick_ConfirmCostPrice()
    {
        // 显示成本定价明细表
        ShowCalculateCostPricePanel(curProductIdx);


        selectMonthPanel.SetActive(false);
    }

    public Transform costPriceTable;
    double unitCostInCurMonth = 0;
    public InputField inputField_CostProfitRatio;
    void ShowCalculateCostPricePanel(int productIdx)
    {
        Transform dataItem = costPriceTable.GetChild(0);
        // 0.产品名
        dataItem.GetChild(0).GetComponent<Text>().text = moudle.data.productsList[productIdx];

        // 1.月销售量
        dataItem.GetChild(1).GetComponent<Text>().text = moudle.data.monthlySalesVolumeDic[productIdx][curSelectedMonthIdx].ToString("F2");

        // 2.月购买原材料与商品费用
        dataItem.GetChild(2).GetComponent<Text>().text = curSelectedMonthTotalCostPrice.ToString("F2");

        // 3.月购买原材料与商品单位成本
        dataItem.GetChild(3).GetComponent<Text>().text = moudle.data.monthlyUnitCostDic[productIdx][curSelectedMonthIdx].ToString("F2");

        // 【弃用】4.月折旧额/摊销额与月其他流动资金【成本总费用】
        //dataItem.GetChild(4).GetComponent<Text>().text = moudle.data.totalAmortizationMonthly.ToString("F2");

        // 【弃用】5.月折旧额/摊销额与月其他流动资金【单位成本费用】 = 【月折旧额、摊销额与月其他流动资金成本总费用】/【所有产品月总销量(产品1+产品2+。。。)】
        // 月折旧额/摊销额与月其他流动资金【单位成本费用】
        //【所有产品月总销量(产品1+产品2+。。。)】
        //double allProductsSalesVolumeInCurSelectedMonth = 0;
        //for (int _productIdx = 0; _productIdx < moudle.data.productsList.Count; _productIdx++)
        //{
        //    allProductsSalesVolumeInCurSelectedMonth +=
        //    moudle.data.monthlySalesVolumeDic[_productIdx][curSelectedMonthIdx];
        //}
        //unitCostInCurMonth = moudle.data.totalAmortizationMonthly / allProductsSalesVolumeInCurSelectedMonth;
        //dataItem.GetChild(5).GetComponent<Text>().text = unitCostInCurMonth.ToString("F2");

        // 【弃用】6.产品单位成本总金额 = 当前产品【购买原材料与商品单位成本费用】+【月折旧额/摊销额与月其他流动资金 单位成本费用 】
        //unitCostInCurMonth = moudle.data.monthlyUnitCostDic[productIdx][curSelectedMonthIdx] + unitCostInCurMonth;
        //dataItem.GetChild(6).GetComponent<Text>().text = unitCostInCurMonth.ToString("F2");

        // 7. 成本利润率 回显
        inputField_CostProfitRatio.text = costProfitRatioArr[productIdx].ToString("F2");

        // 8. 成本加成定价法产品定价（含增值税）回显
        dataItem.GetChild(8).GetComponent<Text>().text = productSellPriceArr[productIdx].ToString("F2");

        // 9. 竞品定价1 回显
        dataItem.GetChild(9).GetComponent<InputField>().text = competitorUnitPriceArr_0[productIdx].ToString("F2");

        // 10. 竞品定价2 回显
        dataItem.GetChild(10).GetComponent<InputField>().text = competitorUnitPriceArr_1[productIdx].ToString("F2");

        // 11. 最终定价 回显
        dataItem.GetChild(11).GetComponent<InputField>().text = finalPriceArr[productIdx].ToString("F2");

        calculateCostPricePanel.SetActive(true);

        //if (moudle)
        //{
        //if (show == false)
        //{
        //    for (int i = 0; i < moudle.data.productsList.Count; i++)
        //    {
        //        table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Text>().text =
        //            calculateCostPricePanel.transform.GetChild(0).Find("Table").GetChild(i).GetChild(7).GetComponent<Text>().text;
        //        //成本加成定价金额
        //        moudle.data.sellPrice1[i] = float.Parse(table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Text>().text);

        //        table.GetChild(i).GetChild(0).GetChild(4).GetComponent<Text>().text =
        //            calculateCostPricePanel.transform.GetChild(0).Find("Table").GetChild(i).GetChild(8).GetComponent<Text>().text;
        //        //含增值税定价金额
        //        moudle.data.sellPrice3[i] = float.Parse(table.GetChild(i).GetChild(0).GetChild(4).GetComponent<Text>().text);
        //    }
        //}
        //else
        //{
        //}
        //}
    }

    /// <summary>
    /// 【Array】各产品的成本利润率
    /// </summary>
    double[] costProfitRatioArr = null;

    /// <summary>
    /// 【Array】成本加成定价法产品定价（含增值税）
    /// </summary>
    double[] productSellPriceArr = null;

    // 输入成本利润率
    public void OnInputFieldEditDone_CostProfitRatio()
    {
        Debug.Log("OnInputFieldEditDone_CostProfitRatio()");
        costProfitRatioArr[curProductIdx] = double.Parse(inputField_CostProfitRatio.text);
        inputField_CostProfitRatio.text = costProfitRatioArr[curProductIdx].ToString("F2");

        Debug.Log("curProductIdx: " + curProductIdx);

        // 【原来的】成本加成定价法产品定价（含增值税）= 产品单位成本总金额 *（1 + 成本利润率）*（1 + 3 %）
        // 修复：新公式：成本加成定价法产品定价(含增值税) = （月购买原材料与商品单位成本-monthlyUnitCostDic * (1 + 成本利润率/100)）
        productSellPriceArr[curProductIdx] = 
            moudle.data.monthlyUnitCostDic[curProductIdx][curSelectedMonthIdx] * (1 + costProfitRatioArr[curProductIdx] / 100);

        // 【260625】成本加成定价法产品定价（含增值税）= 购买原材料与商品单位成本 *（1 + 成本利润率 / 100）
        //productSellPriceArr[curProductIdx] = moudle.data.monthlyUnitCostDic[curProductIdx][curSelectedMonthIdx] * (1 + costProfitRatioArr[curProductIdx] / 100);

        Debug.Log("productSellPriceArr[curProductIdx]: " + productSellPriceArr[curProductIdx]);
        costPriceTable.GetChild(0).GetChild(8).GetComponent<Text>().text = productSellPriceArr[curProductIdx].ToString("F2");

        // 数据回显
        Debug.Log("数据回显() costPriceTable.GetChild(0).GetChild(8).GetComponent<Text>().text: " + costPriceTable.GetChild(0).GetChild(8).name);
        Debug.Log("数据回显() textArr_CostPrice[curProductIdx].text: " + textArr_CostPrice[curProductIdx].text);
        textArr_CostPrice[curProductIdx].text = costPriceTable.GetChild(0).GetChild(8).GetComponent<Text>().text;
    }

    public InputField inputField_CompetitorUnitPrice_0;
    public InputField inputField_CompetitorUnitPrice_1;
    /// <summary>
    /// 【Array】竞品价格，1
    /// </summary>
    double[] competitorUnitPriceArr_0 = null;
    /// <summary>
    /// 【Array】竞品价格，2
    /// </summary>
    double[] competitorUnitPriceArr_1 = null;
    // 输入竞品单价
    public void OnInputFieldEditDone_CompetitorUnitPrice(int idx)
    {
        if (idx == 0)
        {
            competitorUnitPriceArr_0[curProductIdx] = double.Parse(inputField_CompetitorUnitPrice_0.text);
            inputField_CompetitorUnitPrice_0.text = competitorUnitPriceArr_0[curProductIdx].ToString("F2");
        }
        else
        {
            competitorUnitPriceArr_1[curProductIdx] = double.Parse(inputField_CompetitorUnitPrice_1.text);
            inputField_CompetitorUnitPrice_1.text = competitorUnitPriceArr_1[curProductIdx].ToString("F2");
        }
    }

    public InputField inputField_FinalPrice;
    double[] finalPriceArr = null;
    // 输入产品最终定价
    public void OnInputFieldEditDone_FinalPrice()
    {
        finalPriceArr[curProductIdx] = double.Parse(inputField_FinalPrice.text);
        inputField_FinalPrice.text = finalPriceArr[curProductIdx].ToString("F2");

        // 刷新成本加成定价金额
        textArr_FinalPrice[curProductIdx].text = inputField_FinalPrice.text;
    }

    void ShowPanel2(bool show)
    {
        panel2.gameObject.SetActive(show);

        if (moudle)
        {
            if (!show)
            {
                for (int i = 0; i < moudle.data.productsList.Count; i++)
                {
                    table.GetChild(i).GetChild(0).GetChild(3).GetComponent<Text>().text = panel2.transform.GetChild(0).Find("Table").GetChild(i).GetChild(1).GetChild(1).GetComponent<InputField>().text;
                    moudle.data.sellPrice2[i] = float.Parse(table.GetChild(i).GetChild(0).GetChild(3).GetComponent<Text>().text);
                }
            }
        }
    }

    //protected override void OnShow(IViewData data)
    //{
    //    base.OnShow(data);
    //    Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
    //    if (moudle)
    //    {
    //        for (int i = 0; i < table.childCount; i++)
    //        {
    //            float num = moudle.data.sellNumList[i].Sum() / 12;
    //            float price = 0;
    //            table.GetChild(0).GetChild(i).GetComponent<Text>().text = num.ToString();
    //            table.GetChild(1).GetChild(i).GetComponent<Text>().text = price.ToString();
    //            table.GetChild(2).GetChild(i).GetComponent<Text>().text = (num * price).ToString();
    //        }
    //    }
    //}

    /// <summary>模拟数据：给「产品最终定价」填数值（跳步调试时没人点定价按钮，默认显示「待定」）</summary>
    public void MockFillFinalPrices()
    {
        int idx = 0;
        foreach (Text t in GetComponentsInChildren<Text>(true))
        {
            if (t != null && t.text == "待定")
            {
                t.text = (25 + idx * 10).ToString("F2");
                idx++;
            }
        }
        if (finalPriceArr != null)
            for (int i = 0; i < finalPriceArr.Length; i++)
                finalPriceArr[i] = 25 + i * 10;

        // 模拟数据也必须写回共享 data，否则后续收入表读到的还是默认单价 10/20/30
        moudle = (Moudle2)Main.MoudleControl.moudle;
        if (moudle != null && finalPriceArr != null)
        {
            moudle.data.productUnitPriceLi.Clear();
            for (int i = 0; i < finalPriceArr.Length; i++)
                moudle.data.productUnitPriceLi.Add(finalPriceArr[i]);
        }
    }

    public Text[] textArr_CostPrice = null;
    public Text[] textArr_FinalPrice = null;
    protected virtual void ButtonEvent()
    {
        //Debug.Log("costProfitRatioText.text: " + costProfitRatioText.text);
        // 如果 成本加成定价金额 有没填的，那不能继续下一步
        foreach (var c in textArr_CostPrice)
        {
            if (c.text == "待定")
            {
                return;
            }
        }

        // 如果 含增值税定价 有没填的，那不能继续下一步
        foreach (var c in textArr_FinalPrice)
        {
            if (c.text == "待定")
            {
                return;
            }
        }

        moudle = (Moudle2)Main.MoudleControl.moudle;
        if (moudle)
        {
            // 初始化
            moudle.data.productUnitPriceLi.Clear();

            // 写入产品单价数据
            for (int i = 0; i < finalPriceArr.Length; i++)
            {
                Debug.Log("finalPriceArr[i]: " + finalPriceArr[i]);

                moudle.data.productUnitPriceLi.Add(finalPriceArr[i]);
            }
        }

        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }
}
