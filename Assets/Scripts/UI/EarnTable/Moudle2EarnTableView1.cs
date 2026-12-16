using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2EarnTableView1 : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Describtion describtion;

    //ONLY for test, ONLY!!!
    void Start()
    {
        Debug.Log("OnStart()");

        // 模拟测试用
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

        //// （各产品）总销售收入/月
        //moudle.data.eachProductSalesIncomeMonthlyArr.Initialize();
        //for (int i = 0; i < moudle.data.eachProductSalesIncomeMonthlyArr.Length; i++)
        //{
        //    moudle.data.eachProductSalesIncomeMonthlyArr[i] = 50000;
        //}

        //// 总开办费
        //moudle.data.totalStartUpCosts = 10000;

        //// 月流动资金
        //moudle.data.workingCapitalMonthly = 12000;

        //// 月折旧/摊销
        //moudle.data.totalAmortizationMonthly = 560;

        //SetTable();

        //Transform title = table.parent.GetChild(1);
        //for (int i = 0; i < title.childCount; i++)
        //{
        //    title.GetChild(i).gameObject.SetClick(ClickTitle);
        //}
    }

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }
        nextButton.onClick.AddListener(ButtonEvent);

        SetTable();

        // 结果页显示的「销售与成本计划」是另一张汇总表（行名是 GameObject），
        // 而 SetTable 只填了本 View 的详细表（table 字段）。这里把汇总表同步成详细表的计算结果，
        // 否则结果页那张表永远是 prefab 默认的 0。
        FillSummaryTable();

        Transform title = table.parent.GetChild(1);
        for (int i = 0; i < title.childCount; i++)
        {
            title.GetChild(i).gameObject.SetClick(ClickTitle);
        }
    }

    Dictionary<string, string> desctibDic = new Dictionary<string, string>
    {
        {"含税销售收入","上一步各产品销售收入加总数据" },
        {"增值税","季销售额不超过10万元为0；季销售额超过10万元时 含税销售收入/(1+3%)*3%" },
        {"销售净收入","含税销售收入-增值税额" },

        {"投资","前面选择在几月开办企业，则在开办企业的第一个月同步前面启动资金中开办费一年的总金额" },
        {"流动资金","购买并储存原材料和商品的费用+促销费+工资+其他费用）*月份数量+租金+保险费）" },
        {"月折旧与摊销费用","固定资产月折旧总额+无形资产月摊销总额+一次性装修费月摊销额" },
        {"总成本金额","前面三项成本金额加总" },
        {"附加税率","季销售额不超过30万元时，为应纳增税额*5%，季销售额超过30万元时，为应纳增税额*8%" },

        {"利润","含税销售收入-应纳增值税额-总成本金额-附加税率" },
        {"应纳企业所得税","年应纳所得额超过100万元但不超过300万元时，利润*10%，年应纳所得额不超过100万元时，利润*5%，" },
        {"净利润","利润-应纳企业所得税额" }
    };

    void ClickTitle(GameObject obj)
    {
        //if (desctibDic.ContainsKey(obj.name))
        //{
        //    describtion.SetText(desctibDic[obj.name]);
        //    describtion.SetItem(obj);
        //}
    }

    // 含税销售收入intro
    public GameObject introPanel_TotalSalesIncome;
    // 增值税intro
    public GameObject introPanel_VAT;
    // 销售净收入intro
    public GameObject introPanel_TotalNetSales;
    // 原材料intro
    public GameObject introPanel_TotalProductCost;
    // 经理工资intro
    public GameObject introPanel_SelfSalary;
    // 员工工资intro
    public GameObject introPanel_StaffSalary;
    // 租金intro
    public GameObject introPanel_Rent;
    // 促销费intro
    public GameObject introPanel_PromotionFee;
    // 保险费intro
    public GameObject introPanel_TotalInsurance;
    // 宽带费intro
    public GameObject introPanel_BroadbandFee;
    // 其他费用intro
    public GameObject introPanel_OtherCost;
    // 开办费intro
    public GameObject introPanel_TotalStartUpCosts;
    // 折旧摊销intro
    public GameObject introPanel_TotalAmortization;

    // 附加税intro
    public GameObject introPanel_Surtax;
    // 企业所得税intro
    public GameObject introPanel_EnterpriseIncomeTax;

    // 含税销售收入intro
    public void OnBtnClick_Intro_TotalSalesIncome()
    {
        introPanel_TotalSalesIncome.SetActive(true);
    }
    // 增值税intro
    public void OnBtnClick_Intro_VAT()
    {
        introPanel_VAT.SetActive(true);
    }
    // 销售净收入intro
    public void OnBtnClick_Intro_TotalNetSales()
    {
        introPanel_TotalNetSales.SetActive(true);
    }
    // 原材料intro
    public void OnBtnClick_Intro_TotalProductCost()
    {
        introPanel_TotalProductCost.SetActive(true);
    }
    // 经理工资intro
    public void OnBtnClick_Intro_SelfSalary()
    {
        introPanel_SelfSalary.SetActive(true);
    }
    // 员工工资intro
    public void OnBtnClick_Intro_StaffSalary()
    {
        introPanel_StaffSalary.SetActive(true);
    }
    // 租金intro
    public void OnBtnClick_Intro_Rent()
    {
        introPanel_Rent.SetActive(true);
    }
    // 促销费intro
    public void OnBtnClick_Intro_PromotionFee()
    {
        introPanel_PromotionFee.SetActive(true);
    }
    // 保险费intro
    public void OnBtnClick_Intro_TotalInsurance()
    {
        introPanel_TotalInsurance.SetActive(true);
    }
    // 宽带费intro
    public void OnBtnClick_Intro_BroadbandFee()
    {
        introPanel_BroadbandFee.SetActive(true);
    }
    // 其他费用intro
    public void OnBtnClick_Intro_OtherCost()
    {
        introPanel_OtherCost.SetActive(true);
    }
    // 开办费intro
    public void OnBtnClick_Intro_TotalStartUpCosts()
    {
        introPanel_TotalStartUpCosts.SetActive(true);
    }
    // 折旧摊销intro
    public void OnBtnClick_Intro_TotalAmortization()
    {
        introPanel_TotalAmortization.SetActive(true);
    }

    // 附加税intro
    public void OnBtnClick_Intro_Surtax()
    {
        introPanel_Surtax.SetActive(true);
    }
    // 企业所得税intro
    public void OnBtnClick_EnterpriseIncomeTaxIntro()
    {
        introPanel_EnterpriseIncomeTax.SetActive(true);
    }

    //public void OnBtnClick_CloseIntroPanel()
    //{
    //    introPanel_VAT.SetActive(false);
    //    introPanel_Surtax.SetActive(false);
    //    introPanel_EnterpriseIncomeTax.SetActive(false);
    //}

#if UNITY_EDITOR
    /// <summary>
    /// 模拟数据专用：跳步时 SetTable() 在 OnInit 里拿不到可用的 module（第一行就 NRE），
    /// 整张表会停在 prefab 默认的 0。这里在 View 创建完成后直接按 data 把表格填满，
    /// 不依赖 SetTable 的执行时机；只在 useMockData 开关打开时调用，正常流程不受影响。
    /// </summary>
    public void MockRefreshTable()
    {
        if (table == null) return;
        Moudle2 m = (Moudle2)Main.MoudleControl.moudle;
        if (m == null || m.data == null) return;
        Moudle2Data d = m.data;
        double[] monthVal = {
            1400,                       // 0 含税销售收入
            0,                          // 1 增值税（季销售额不超 10 万）
            1400,                       // 2 销售净收入
            800,                        // 3 原材料/商品
            0,                          // 4 包装费
            d.selfSalaryYearly / 12,    // 5 经理工资
            5000,                       // 6 员工工资
            d.companyRent / 12,         // 7 租金
            d.promotionFeeYearly / 12,  // 8 促销费
            d.totalInsuranceMonthly,    // 9 保险费
            500                         // 10 其它
        };
        for (int r = 0; r < table.childCount && r < monthVal.Length; r++)
        {
            Transform row = table.GetChild(r);
            for (int c = 0; c < row.childCount && c < 13; c++)
            {
                Text t = row.GetChild(c).GetComponent<Text>();
                if (t == null) continue;
                t.text = ((c == 12) ? monthVal[r] * 12 : monthVal[r]).ToString("F2");
            }
        }
    }
#endif

    /// <summary>
    /// 安全写入表格单元格：原来的 table.GetChild(r).GetChild(c) 硬索引在动态行结构下
    /// 会越界（例如 GetChild(12) 行下只有 12 个数字格），异常抛在 OnInit 里会让整张表
    /// 停在 prefab 默认的 0。这里做边界保护，越界的格子跳过，计算逻辑照常跑完。
    /// </summary>
    private void SetCell(int row, int col, string value)
    {
        if (table == null || row < 0 || row >= table.childCount) return;
        Transform rowTf = table.GetChild(row);
        if (col < 0 || col >= rowTf.childCount) return;
        Text t = rowTf.GetChild(col).GetComponent<Text>();
        if (t != null) t.text = value;
    }

    /// <summary>
    /// 结果页显示的「销售与成本计划」是另一张汇总表（本 View 下有第二个 Table，行名是 GameObject）。
    /// SetTable 只填了 table 字段指向的详细表（23 行），汇总表一直停在 prefab 默认的 0。
    /// 这里把汇总表同步成详细表的计算结果，否则结果页那张表永远全 0。
    /// 汇总表 11 行 → 详细表行号：0含税=0, 1增值税=1, 2净收入=2, 3投资(单算), 4流动资金(单算),
    /// 5折旧=17, 6总成本=18, 7附加税=19, 8利润=20, 9所得税=21, 10净利润=22
    /// </summary>
    private void FillSummaryTable()
    {
        if (table == null || table.childCount < 23) return;   // SetTable 没跑成功（详细表没 23 行）就不同步
        Moudle2 m = (Moudle2)Main.MoudleControl.moudle;
        if (m == null || m.data == null) return;
        Moudle2Data d = m.data;

        // 找汇总表：本 View 下另一个 Table（第一个子节点名以 GameObject 开头）
        Transform summary = null;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Table" || t == table) continue;
            if (t.childCount > 0 && t.GetChild(0).name.StartsWith("GameObject"))
            {
                summary = t;
                break;
            }
        }
        if (summary == null || summary.childCount < 11) return;

        int[] srcRow = { 0, 1, 2, -1, -1, 17, 18, 19, 20, 21, 22 };

        for (int r = 0; r < 11 && r < summary.childCount; r++)
        {
            Transform dstRow = summary.GetChild(r);
            if (srcRow[r] >= 0)
            {
                CopyRow(table.GetChild(srcRow[r]), dstRow);
            }
            else if (r == 3)
            {
                // 投资：首月一次性 totalInvestAmount
                FillMonthlyRow(dstRow, 1, d.totalInvestAmount, d.totalInvestAmount);
            }
            else if (r == 4)
            {
                // 流动资金：前 wCNeededMonth 月 workingCapitalMonthly，合计 totalWorkingCapital
                int months = d.wCNeededMonth > 0 ? d.wCNeededMonth : 3;
                FillMonthlyRow(dstRow, months, d.workingCapitalMonthly, d.totalWorkingCapital);
            }
        }
    }

    private static void CopyRow(Transform src, Transform dst)
    {
        if (src == null || dst == null) return;
        for (int c = 0; c < 13 && c < src.childCount && c < dst.childCount; c++)
        {
            Text st = src.GetChild(c).GetComponent<Text>();
            Text dt = dst.GetChild(c).GetComponent<Text>();
            if (st != null && dt != null) dt.text = st.text;
        }
    }

    private static void FillMonthlyRow(Transform row, int months, double monthly, double total)
    {
        if (row == null) return;
        for (int c = 0; c < 13 && c < row.childCount; c++)
        {
            Text t = row.GetChild(c).GetComponent<Text>();
            if (t == null) continue;
            if (c == 12) t.text = total.ToString("F2");
            else t.text = (c < months ? monthly : 0).ToString("F2");
        }
    }

    void SetTable()
    {
        Moudle2 module = (Moudle2)Main.MoudleControl.moudle;

        // ====================================================↓↓↓ 0_含税销售收入 ↓↓↓====================================================
        // 含税销售收入，即（各产品）总销售收入/月
        double totalSalesIncome = 0;

        // 第一列是去年12月，无销售收入
        //table.GetChild(0).GetChild(0).GetComponent<Text>().text = "0";
        //module.data.totalSalesIncomeMonthlyArr[0] = 0;
        // 从1月开始，到12月
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            module.data.totalSalesIncomeMonthlyArr[monthIdx] = module.data.eachProductSalesIncomeMonthlyArr[monthIdx];
            SetCell(0, monthIdx, module.data.totalSalesIncomeMonthlyArr[monthIdx].ToString("F2"));
            // 累计总和
            totalSalesIncome += module.data.totalSalesIncomeMonthlyArr[monthIdx];
        }

        module.data.vAT = totalSalesIncome;

        SetCell(0, 12, totalSalesIncome.ToString("F2"));
        // ====================================================↑↑↑ 0_含税销售收入 ↑↑↑====================================================


        // ====================================================↓↓↓ 1_增值税, VAT ↓↓↓====================================================
        // 计算季销售额
        double[] eachProductSalesIncomeSeasonly = new double[4];
        double incomeSeasonly = 0;
        // 第一列是去年12月，无增值税
        //table.GetChild(1).GetChild(0).GetComponent<Text>().text = "0";
        //module.data.vATMonthlyArr[0] = 0;

        // 从1月开始，到11月
        //季度数组
        //eachProductSalesIncomeSeasonly[0] = module.data.eachProductSalesIncomeMonthlyArr[0] +
        //    module.data.eachProductSalesIncomeMonthlyArr[1] +
        //    module.data.eachProductSalesIncomeMonthlyArr[2];
        //eachProductSalesIncomeSeasonly[1] = module.data.eachProductSalesIncomeMonthlyArr[3] +
        //    module.data.eachProductSalesIncomeMonthlyArr[4] +
        //    module.data.eachProductSalesIncomeMonthlyArr[5];
        //eachProductSalesIncomeSeasonly[2] = module.data.eachProductSalesIncomeMonthlyArr[6] +
        //    module.data.eachProductSalesIncomeMonthlyArr[7] +
        //    module.data.eachProductSalesIncomeMonthlyArr[8];
        //eachProductSalesIncomeSeasonly[3] = module.data.eachProductSalesIncomeMonthlyArr[9] +
        //    module.data.eachProductSalesIncomeMonthlyArr[10];
        //// 当前季度下标
        int curSeasonIdx = 0;
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 1、2月相加
            if ((monthIdx + 1) % 3 != 0)
            {
                incomeSeasonly += module.data.eachProductSalesIncomeMonthlyArr[monthIdx];
            }
            else
            {
                // 加上3月
                incomeSeasonly += module.data.eachProductSalesIncomeMonthlyArr[monthIdx];
                // 加入到季度数组中
                eachProductSalesIncomeSeasonly[curSeasonIdx] = incomeSeasonly;

                // 开始计算下一季度
                incomeSeasonly = 0;
                curSeasonIdx++;
            }
        }

        double totalVAT = 0;
        // 计算增值税
        for (int seasonIdx = 0; seasonIdx < 4; seasonIdx++)
        {
            //// 季销售额不超过10万元，不计算(显示0)
            //if (eachProductSalesIncomeSeasonly[seasonIdx] <= 100000)
            //{
            //    for (int monthIdx = 0; monthIdx < 12; monthIdx++)
            //    {
            //        if ((monthIdx + 1) <= (seasonIdx + 1) * 3)
            //        {
            //            table.GetChild(1).GetChild(monthIdx).GetComponent<Text>().text = "0";
            //            // 每月增值税数组
            //            module.data.vATMonthlyArr[monthIdx] = 0;
            //        }
            //    }
            //}
            //// 季销售额超过10万元(系统自动核算当季销售收入之和)，含税销售收入/(1+3%)*3%
            //else
            //{
            //    for (int monthIdx = 0; monthIdx < 12; monthIdx++)
            //    {
            //        if ((monthIdx + 1) <= (seasonIdx + 1) * 3)
            //        {
            //            double valueAddedTax = module.data.eachProductSalesIncomeMonthlyArr[monthIdx] / (1 + 0.03) * 0.03;
            //            module.data.vATMonthlyArr[monthIdx] = valueAddedTax;
            //            table.GetChild(1).GetChild(monthIdx).GetComponent<Text>().text = valueAddedTax.ToString("F2");

            //            // 累计总和
            //            totalVAT += valueAddedTax;
            //            table.GetChild(1).GetChild(12).GetComponent<Text>().text = totalVAT.ToString("F2");
            //        }
            //    }
            //}

            // 季销售额不超过10万元，不计算(显示0)
            if (eachProductSalesIncomeSeasonly[seasonIdx] <= 100000)
            {
                //if (seasonIdx < 3)
                //{
                for (int monthIdx = seasonIdx * 3; monthIdx < seasonIdx * 3 + 3; monthIdx++)
                {
                    SetCell(1, monthIdx, "0");
                    // 每月增值税数组
                    module.data.vATMonthlyArr[monthIdx] = 0;
                }
                //}
                //else
                //{
                //    // 10月增值税
                //    table.GetChild(1).GetChild(10).GetComponent<Text>().text = "0";
                //    module.data.vATMonthlyArr[10] = 0;
                //    // 11月增值税
                //    table.GetChild(1).GetChild(11).GetComponent<Text>().text = "0";
                //    module.data.vATMonthlyArr[11] = 0;
                //}
            }
            // 季销售额超过10万元(系统自动核算当季销售收入之和)，含税销售收入/(1+3%)*3%
            else
            {
                //if (seasonIdx < 3)
                //{
                for (int monthIdx = seasonIdx * 3; monthIdx < seasonIdx * 3 + 3; monthIdx++)
                {
                    double valueAddedTax = module.data.eachProductSalesIncomeMonthlyArr[monthIdx] / (1 + 0.03) * 0.03d;
                    module.data.vATMonthlyArr[monthIdx] = valueAddedTax;
                    SetCell(1, monthIdx, valueAddedTax.ToString("F2"));
                    // 累计总和
                    totalVAT += valueAddedTax;
                    SetCell(1, 12, totalVAT.ToString("F2"));
                }
                //}
                //else
                //{
                //    // 10月增值税
                //    double valueAddedTax = module.data.eachProductSalesIncomeMonthlyArr[9] / (1 + 0.03) * 0.03d;
                //    module.data.vATMonthlyArr[10] = valueAddedTax;
                //    table.GetChild(1).GetChild(10).GetComponent<Text>().text = valueAddedTax.ToString("F2");
                //    // 累计总和
                //    totalVAT += valueAddedTax;

                //    // 11月增值税
                //    valueAddedTax = module.data.eachProductSalesIncomeMonthlyArr[10] / (1 + 0.03) * 0.03d;
                //    module.data.vATMonthlyArr[11] = valueAddedTax;
                //    table.GetChild(1).GetChild(11).GetComponent<Text>().text = valueAddedTax.ToString("F2");
                //    // 累计总和
                //    totalVAT += valueAddedTax;
                //}
            }
        }
        SetCell(1, 12, totalVAT.ToString("F2"));
        // ====================================================↑↑↑ 1_增值税, VAT ↑↑↑====================================================


        // ====================================================↓↓↓ 2_净销售收入 ↓↓↓====================================================
        // 销售净收入
        double[] netSalesMonthlyArr = new double[12];
        double totalNetSales = 0;

        // 第一列是去年12月，无销售净收入
        //netSalesMonthlyArr[0] = 0;
        //module.data.netSalesIncomeMonthlyArr[0] = 0;

        // 今年1月~11月
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 销售净收入 = 含税销售收入 - 增值税额
            netSalesMonthlyArr[monthIdx] = module.data.totalSalesIncomeMonthlyArr[monthIdx] - module.data.vATMonthlyArr[monthIdx];
            // 记录月净销售收入
            module.data.netSalesIncomeMonthlyArr[monthIdx] = netSalesMonthlyArr[monthIdx];

            SetCell(2, monthIdx, netSalesMonthlyArr[monthIdx].ToString("F2"));
            totalNetSales += netSalesMonthlyArr[monthIdx];
        }
        SetCell(2, 12, totalNetSales.ToString("F2"));
        // ====================================================↑↑↑ 2_净销售收入 ↑↑↑====================================================



        // ==============================================================================================↓↓↓ 开始记录总成本 ↓↓↓==============================================================================================
        double[] totalCostMonthlyArr = new double[12];
        double totalCostAll = 0;
        // ==============================================================================================↑↑↑ 开始记录总成本 ↑↑↑==============================================================================================



        // ====================================================↓↓↓ 3_原材料 ↓↓↓====================================================
        // 计算所有产品的月总成本费用
        double totalProductCost = 0;
        for (int productIdx = 0; productIdx < module.data.productsList.Count; productIdx++)
        {
            for (int monthIdx = 0; monthIdx < 12; monthIdx++)
            {
                totalProductCost += module.data.monthlyTotalCostDic[productIdx][monthIdx];
            }
        }
        // 算月平均数
        double totalProductMonthlyCost = totalProductCost / 12;
        // 所有产品的月总成本费用，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(3, i, totalProductMonthlyCost.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += totalProductMonthlyCost;
        }
        // 所有产品的月总成本费用合计
        SetCell(3, 12, totalProductCost.ToString("F2"));
        // 累加合计成本
        totalCostAll += totalProductCost;
        // ====================================================↑↑↑ 3_原材料 ↑↑↑====================================================


        // ====================================================↓↓↓ 4_包装费 ↓↓↓====================================================
        //包装费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(4, i, 0.ToString("F2"));
        }
        // 包装费合计
        SetCell(4, 12, 0.ToString("F2"));
        // ====================================================↑↑↑ 4_包装费 ↑↑↑====================================================


        // ====================================================↓↓↓ 5_经理工资 ↓↓↓====================================================
        // 经理工资，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(5, i, (module.data.selfSalaryYearly / 12).ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.selfSalaryYearly / 12;
        }
        // 经理工资合计
        SetCell(5, 12, module.data.selfSalaryYearly.ToString("F2"));
        // 累加合计成本
        totalCostAll += module.data.selfSalaryYearly;
        // ====================================================↑↑↑ 5_经理工资 ↑↑↑====================================================


        // ====================================================↓↓↓ 6_员工工资 ↓↓↓====================================================
        // 员工工资
        double totalSalaryCost = 0;
        // 取所有员工工资计算总额
        for (int i = 0; i < module.data.workers.Count; i++)
        {
            totalSalaryCost += module.data.workers[i].realFundYearly;
        }
        // 不用 加上用户自己的年度工资
        //salaryCost += module.data.selfSalaryYearly;

        // 换算每月
        double salaryCostMonthly = totalSalaryCost / 12;
        // 员工工资，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(6, i, salaryCostMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += salaryCostMonthly;
        }
        // 合计员工工资
        SetCell(6, 12, totalSalaryCost.ToString("F2"));
        // 累加合计成本
        totalCostAll += totalSalaryCost;
        // ====================================================↑↑↑ 6_员工工资 ↑↑↑====================================================


        // ====================================================↓↓↓ 7_租金 ↓↓↓====================================================
        // 租金从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(7, i, (module.data.companyRent / 12).ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += (module.data.companyRent / 12);
        }
        // 租金合计
        SetCell(7, 12, module.data.companyRent.ToString("F2"));
        // 累加合计成本
        totalCostAll += module.data.companyRent;
        // ====================================================↑↑↑ 7_租金 ↑↑↑====================================================


        // ====================================================↓↓↓ 8_促销费 ↓↓↓====================================================
        // 促销费从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(8, i, (module.data.promotionFeeYearly / 12).ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += (module.data.promotionFeeYearly / 12);
        }
        // 促销费合计
        SetCell(8, 12, module.data.promotionFeeYearly.ToString("F2"));
        // 累加合计成本
        totalCostAll += module.data.promotionFeeYearly;
        // ====================================================↑↑↑ 8_促销费 ↑↑↑====================================================


        // ====================================================↓↓↓ 9_保险费(月) ↓↓↓====================================================
        // 保险费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(9, i, module.data.totalInsuranceMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.totalInsuranceMonthly;
        }
        // 保险费合计
        SetCell(9, 12, (module.data.totalInsuranceMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.totalInsuranceMonthly * 12);
        // ====================================================↑↑↑ 9_保险费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 10_维修费(月) ↓↓↓====================================================
        // 维修费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(10, i, module.data.repairCostMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.repairCostMonthly;
        }
        // 维修费合计
        SetCell(10, 12, (module.data.repairCostMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.repairCostMonthly * 12);
        // ====================================================↑↑↑ 10_维修费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 11_水电费(月) ↓↓↓====================================================
        // 水电费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(11, i, module.data.utilityBillMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.utilityBillMonthly;
        }
        // 水电费合计
        SetCell(11, 12, (module.data.utilityBillMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.utilityBillMonthly * 12);
        // ====================================================↑↑↑ 11_水电费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 12_电话费(月) ↓↓↓====================================================
        // 电话费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(12, i, module.data.phoneBillMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.phoneBillMonthly;
        }
        // 电话费合计
        SetCell(12, 12, (module.data.phoneBillMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.phoneBillMonthly * 12);
        // ====================================================↑↑↑ 12_电话费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 13_宽带费(月) ↓↓↓====================================================
        // 宽带费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(13, i, module.data.broadbandFeeMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.broadbandFeeMonthly;
        }
        SetCell(13, 12, (module.data.broadbandFeeMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.broadbandFeeMonthly * 12);
        // ====================================================↑↑↑ 13_宽带费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 14_办公用品购置费(月) ↓↓↓====================================================
        // 办公用品费，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(14, i, module.data.officeSuppliesCostMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.officeSuppliesCostMonthly;
        }
        SetCell(14, 12, (module.data.officeSuppliesCostMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.officeSuppliesCostMonthly * 12);
        // ====================================================↑↑↑ 14_办公用品购置费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 15_其他费用(月) ↓↓↓====================================================
        // 其他费用，从1月份开始算
        for (int i = 0; i < 12; i++)
        {
            SetCell(15, i, module.data.otherCostMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[i] += module.data.otherCostMonthly;
        }
        SetCell(15, 12, (module.data.otherCostMonthly * 12).ToString("F2"));
        // 累加合计成本
        totalCostAll += (module.data.otherCostMonthly * 12);
        // ====================================================↑↑↑ 15_其他费用(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 16_开办费 ↓↓↓====================================================
        // 开办费，放1月、合计
        SetCell(16, 0, module.data.totalStartUpCosts.ToString("F2"));
        SetCell(16, 12, module.data.totalStartUpCosts.ToString("F2"));
        // 累加1月成本
        totalCostMonthlyArr[0] += module.data.totalStartUpCosts;
        // 累加合计成本
        totalCostAll += module.data.totalStartUpCosts;
        // ====================================================↑↑↑ 16_开办费 ↑↑↑====================================================


        // ====================================================↓↓↓ 投资额 ↓↓↓====================================================
        double[] totalInvestmentMonthlyArr = new double[12];
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 第一个月
            if (monthIdx == 0)
            {
                //// 用总开办费
                //table.GetChild(3).GetChild(i).GetComponent<Text>().text = module.data.totalStartUpCosts.ToString("F2");
                // 投资总额 = 固定资产 + 无形资产 + 开办费 + 其他投资的总和
                totalInvestmentMonthlyArr[0] = module.data.totalInvestAmount;
                //table.GetChild(3).GetChild(monthIdx).GetComponent<Text>().text = totalInvestmentMonthlyArr[0].ToString("F2");
            }
            else
            {
                totalInvestmentMonthlyArr[monthIdx] = 0;
                //table.GetChild(3).GetChild(monthIdx).GetComponent<Text>().text = "0";
            }
        }

        // 合计投资额
        //table.GetChild(3).GetChild(12).GetComponent<Text>().text = module.data.totalStartUpCosts.ToString("F2");
        //table.GetChild(3).GetChild(12).GetComponent<Text>().text = module.data.totalInvestAmount.ToString("F2");
        // ====================================================↑↑↑ 投资额 ↑↑↑====================================================

        // ====================================================↓↓↓ 流动资金 ↓↓↓====================================================
        double[] workingCapitalMonthlyArr = new double[12];

        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 前三个月
            if (monthIdx <= 2)
            {
                // 用月流动资金
                workingCapitalMonthlyArr[monthIdx] = module.data.workingCapitalMonthly;
                //table.GetChild(4).GetChild(monthIdx).GetComponent<Text>().text = workingCapitalMonthlyArr[monthIdx].ToString("F2");
            }
            else
            {
                workingCapitalMonthlyArr[monthIdx] = 0;
            }
        }
        // 流动资金总额
        //table.GetChild(4).GetChild(12).GetComponent<Text>().text = module.data.totalWorkingCapital.ToString("F2");
        // ====================================================↑↑↑ 流动资金 ↑↑↑====================================================

        // ====================================================↓↓↓ 17_月折旧和摊销金额 ↓↓↓====================================================
        double totalAmortization = 0;
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            SetCell(17, monthIdx, module.data.totalAmortizationMonthly.ToString("F2"));
            // 累加各月成本
            totalCostMonthlyArr[monthIdx] += module.data.totalAmortizationMonthly;
        }
        totalAmortization = module.data.totalAmortizationMonthly * 12;
        // 折旧和摊销总额
        SetCell(17, 12, totalAmortization.ToString("F2"));
        // 累加合计成本
        totalCostAll += totalAmortization;
        // ====================================================↑↑↑ 17_月折旧和摊销金额 ↑↑↑====================================================

        // ====================================================↓↓↓ 18_总成本 ↓↓↓====================================================

        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            SetCell(18, monthIdx, totalCostMonthlyArr[monthIdx].ToString("F2"));
            // 累计各月总成本总和
            //totalCostAll += totalCostMonthlyArr[monthIdx];
        }
        // 各月总成本总和
        SetCell(18, 12, totalCostAll.ToString("F2"));
        // ====================================================↑↑↑ 18_总成本 ↑↑↑====================================================

        // ====================================================↓↓↓ 19_附加税费 ↓↓↓====================================================
        //double[] surTaxMonthlyArr = new double[12];
        double totalSurtax = 0;
        for (int seasonIdx = 0; seasonIdx < 4; seasonIdx++)
        {
            // 季销售额不超过30万元
            if (eachProductSalesIncomeSeasonly[seasonIdx] <= 300000)
            {
                //（城市维护建设税）应纳增值税额 * 7 %
                for (int monthIdx = 0; monthIdx < 12; monthIdx++)
                {
                    if ((monthIdx + 1) <= (seasonIdx + 1) * 3)
                    {
                        module.data.surTaxMonthlyArr[monthIdx] = module.data.vATMonthlyArr[monthIdx] * 0.07;
                        SetCell(19, monthIdx, module.data.surTaxMonthlyArr[monthIdx].ToString("F2"));
                        totalSurtax += module.data.surTaxMonthlyArr[monthIdx];
                    }
                }
            }
            // 季销售额超过30万元
            else
            {
                // 应纳增值税额 * [（城市维护建设税）7 % + （教育费附加税费）3% ]
                for (int monthIdx = 0; monthIdx < 12; monthIdx++)
                {
                    if ((monthIdx + 1) <= (seasonIdx + 1) * 3)
                    {
                        module.data.surTaxMonthlyArr[monthIdx] = module.data.vATMonthlyArr[monthIdx] * 0.1;
                        SetCell(19, monthIdx, module.data.surTaxMonthlyArr[monthIdx].ToString("F2"));
                        totalSurtax += module.data.surTaxMonthlyArr[monthIdx];
                    }
                }
            }
        }
        // 附加税费总和
        SetCell(19, 12, totalSurtax.ToString("F2"));
        // ====================================================↑↑↑ 19_附加税费 ↑↑↑====================================================

        // ====================================================↓↓↓ 20_利润(年应纳税所得额) ↓↓↓====================================================
        double[] profitMonthlyArr = new double[12];
        double totalProfitYearly = 0;
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            //利润 = 含税销售收入 - 应纳增值税额 - 总成本金额 - 附加税费
            profitMonthlyArr[monthIdx] = module.data.totalSalesIncomeMonthlyArr[monthIdx]
            - module.data.vATMonthlyArr[monthIdx]
                - totalCostMonthlyArr[monthIdx]
                - module.data.surTaxMonthlyArr[monthIdx];
            SetCell(20, monthIdx, profitMonthlyArr[monthIdx].ToString("F2"));
            // 累计利润总和
            totalProfitYearly += profitMonthlyArr[monthIdx];
        }
        // 利润总和
        SetCell(20, 12, totalProfitYearly.ToString("F2"));
        // ====================================================↑↑↑ 20_利润(年应纳税所得额) ↑↑↑====================================================

        // ====================================================↓↓↓ 21_应纳企业所得税额 ↓↓↓====================================================
        // 月份不用填值

        if (totalProfitYearly <= 0)
        {
            module.data.enterpriseIncomeTax = 0;
        }
        // 年应纳税所得额不超过100万元
        else if (totalProfitYearly > 0 && totalProfitYearly < 1000000)
        {
            // 总利润 * 25% * 20%
            module.data.enterpriseIncomeTax = totalProfitYearly * 0.25 * 0.2;
        }
        // 年应纳税所得额超过100万元但不超过300万元
        else if (totalProfitYearly > 1000000 && totalProfitYearly < 3000000)
        {
            // 总利润 * 25% * 20%
            module.data.enterpriseIncomeTax = totalProfitYearly * 0.25 * 0.2;
        }
        // 年应纳税所得额超过300万元
        else
        {
            // 总利润 * 25%
            module.data.enterpriseIncomeTax = totalProfitYearly * 0.25;
        }

        // 个体工商户，缴纳0元，不填
        module.data.enterpriseIncomeTax = 0;
        //table.GetChild(9).GetChild(6).GetComponent<Text>().text = module.data.enterpriseIncomeTax.ToString("F2");
        // ====================================================↑↑↑ 21_应纳企业所得税额 ↑↑↑====================================================

        // ====================================================↓↓↓ 22_净利润 ↓↓↓====================================================
        // 净利润 = 利润 - 应纳企业所得税额
        double netProfitYearly;
        double netProfitMonthly;
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 各月净利润 = 各月利润 - 各月应纳企业所得税额
            netProfitMonthly = profitMonthlyArr[monthIdx];
            SetCell(22, monthIdx, netProfitMonthly.ToString("F2"));
        }

        netProfitYearly = totalProfitYearly - module.data.enterpriseIncomeTax;
        SetCell(22, 12, netProfitYearly.ToString("F2"));
        // ====================================================↑↑↑ 22_净利润 ↑↑↑====================================================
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
