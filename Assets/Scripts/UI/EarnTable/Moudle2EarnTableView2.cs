using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2EarnTableView2 : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Describtion describtion;

    //ONLY for test, ONLY!!!
    private void Start()
    {
        //// 模拟测试用
        //Main.MoudleControl.SetMoudle<Moudle2>();
        //Moudle2 module = (Moudle2)Main.MoudleControl.moudle;
        //Debug.Log("moudle: " + module);

        //module.data = new Moudle2Data();
        //Debug.Log("moudle.data: " + module.data);

        //// 模拟产品列表数据
        //module.data.productsList.Clear();
        //module.data.productsList.Add("1");
        //module.data.productsList.Add("2");
        //module.data.productsList.Add("3");
        //module.data.productsList.Add("4");
        //module.data.productsList.Add("5");
        //module.data.productsList.Add("6");

        //// 模拟产品各月销售数量数据
        //module.data.salesVolumeLi.Clear();
        //for (int productIdx = 0; productIdx < module.data.productsList.Count; productIdx++)
        //{
        //    List<float> eachMonthSalesLi = new List<float>();
        //    for (int i = 0; i < 12; i++)
        //    {
        //        eachMonthSalesLi.Add(1);
        //    }
        //    module.data.salesVolumeLi.Add(eachMonthSalesLi);
        //}

        //// 模拟各产品价格
        //module.data.productUnitPriceLi.Clear();
        //for (int i = 0; i < module.data.productsList.Count; i++)
        //{
        //    module.data.productUnitPriceLi.Add(100);
        //}

        //// （各产品）总销售收入/月
        //module.data.eachProductSalesIncomeMonthlyArr.Initialize();
        //for (int i = 0; i < module.data.eachProductSalesIncomeMonthlyArr.Length; i++)
        //{
        //    module.data.eachProductSalesIncomeMonthlyArr[i] = 50000;
        //}

        //// 有流动资金的月数
        //module.data.wCNeededMonth = 6;
        //// 月流动资金
        //module.data.workingCapitalMonthly = 12000;
        //// 总流动资金
        //module.data.totalWorkingCapital = 72000;

        //// 模拟员工
        //Worker worker_0 = new Worker();
        //worker_0.realFund = 120000;
        //module.data.workers.Add(worker_0);

        //Worker worker_1 = new Worker();
        //worker_1.realFund = 500000;
        //module.data.workers.Add(worker_1);

        //// 租金
        //module.data.houseRent = 100000;

        //// 促销费
        //module.data.promotionFee = 10000;

        //// 保险费
        //module.data.totalInsurance = 3000;

        //// 其他投资
        //module.data.totalOtherInvestmentCosts = 5000;

        //// 固定资产，放1月
        //module.data.totalFixedAssetsCosts = 10000;

        //// 办公用品费，放1月
        //module.data.totalOfficeSuppliesCost = 25000;

        //// 总开办费，放1月
        //module.data.totalStartUpCosts = 10000;

        //// 一次性装修费
        //module.data.totalOneTimeDecorationCost = 25000;

        //// 月净销售收入
        //for (int i = 0; i < 12; i++)
        //{
        //    module.data.netSalesIncomeMonthlyArr[i] = 20000;
        //}

        //// 月折旧/摊销
        //module.data.totalAmortizationMonthly = 560;

        //// 月增值税
        //for (int i = 0; i < 12; i++)
        //{
        //    module.data.vATMonthlyArr[i] = 400;
        //}

        //// 附加税费
        //for (int i = 0; i < 12; i++)
        //{
        //    module.data.surTaxMonthlyArr[i] = 200;
        //}

        //// 宽带费
        //module.data.totalBroadbandFee = 2000;

        //// 企业所得税
        //module.data.enterpriseIncomeTax = 3500;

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

        Transform title = table.parent.GetChild(1);
        for (int i = 0; i < title.childCount; i++)
        {
            title.GetChild(i).gameObject.SetClick(ClickTitle);
        }
    }

    Dictionary<string, string> desctibDic = new Dictionary<string, string>
    {
        {"含税销售收入","上一步各产品销售收入加总数据" },
        {"增值税","季销售额不超过10万元为0 季销售额超过10万元时 含税销售收入/(1+3%)*3%" },
        {"销售净收入","含税销售收入-增值税额" },

        {"投资","前面选择在几月开办企业，则在开办企业的第一个月同步前面启动资金中开办费一年的总金额" },
        {"流动资金","购买并储存原材料和商品的费用+促销费+工资+其他费用）*月份数量+租金+保险费）" },
        {"月折旧与摊销费用","固定资产月折旧总额+无形资产月摊销总额+一次性装修费月摊销额" },
        {"总成本金额","前面三项成本金额加总" },
        {"附加税率","季销售额不超过30万元时，为应纳增税额*5%，季销售额超过30万元时，为应纳增税额*8%" },

        {"利润","含税销售收入-应纳增值税额-总成本金额-附加税率" },
        {"应纳企业所得税","年应纳所得额超过100万元但不超过300万元时，利润*10%，年应纳所得额不超过100万元时，利润*5%，" },
        {"企业所得税","年应纳所得额超过100万元但不超过300万元时，利润*10%，年应纳所得额不超过100万元时，利润*5%，" },
        {"净利润","利润-应纳企业所得税额" },

        {"租金","流动资金中一年的租金"},
        {"宽带费","宽带费一年的金额"},
        {"保险费","开办企业第一个月，年财产保险+月工资*(20%+8%+2%+0.6%+0.8%)，之后的月份，月工资*(20%+8%+2%+0.6%+0.8%)"},
    };

    void ClickTitle(GameObject obj)
    {
        if (desctibDic.ContainsKey(obj.name))
        {
            describtion.SetText(desctibDic[obj.name]);
            describtion.SetItem(obj);
        }
    }

    void SetTable()
    {
        Moudle2 module = (Moudle2)Main.MoudleControl.moudle;

        // 0_月初现金
        double[] cashAtMonthBeginningArr = new double[12];
        double cashAtMonthBeginingTotal = 0;
        // 去年12月的月初现金是0，在最后面和月底一起算

        // 月净销售收入
        double netSalesIncomeMonthly = 0;
        // 合计净销售收入
        double totalNetSalesIncome = 0;
        // 1_现金销售数据，从1月份开始算
        for (int monthIdx = 1; monthIdx < 12; monthIdx++)
        {
            netSalesIncomeMonthly = module.data.netSalesIncomeMonthlyArr[monthIdx];
            table.GetChild(1).GetChild(monthIdx).GetComponent<Text>().text = netSalesIncomeMonthly.ToString("F2");
            totalNetSalesIncome += netSalesIncomeMonthly;
        }
        table.GetChild(1).GetChild(12).GetComponent<Text>().text = totalNetSalesIncome.ToString("F2");

        // 4_【预计启动资金总额暨股东投入资金】 = 预留流动资金额总额 + 投资总额
        module.data.totalStartMoney = module.data.totalWorkingCapital + module.data.totalInvestAmount;
        // 去年12月，企业现金流入合计 = 股东流入金额 = 投资总额 + 预留的流动资金额总额（预计启动资金总额）
        // 股东投入 = 【预计启动资金总额暨股东投入资金】 
        double shareholderInvestment = module.data.totalStartMoney;
        table.GetChild(4).GetChild(0).GetComponent<Text>().text = shareholderInvestment.ToString("F2");
        table.GetChild(4).GetChild(12).GetComponent<Text>().text = shareholderInvestment.ToString("F2");

        double[] totalCashInMonthlyArr = new double[12];
        double totalCashInMonthly = 0;
        double totalCashInYearly = 0;
        // 5_取所有【现金流入】各月总和
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            totalCashInMonthly = 0;
            for (int j = 1; j < 5; j++)
            {
                // 累计月
                totalCashInMonthly += double.Parse(table.GetChild(j).GetChild(monthIdx).GetComponent<Text>().text);
            }
            totalCashInMonthlyArr[monthIdx] = totalCashInMonthly;
            // 累计年
            totalCashInYearly += totalCashInMonthly;

            // 记录月合计
            table.GetChild(5).GetChild(monthIdx).GetComponent<Text>().text = totalCashInMonthly.ToString("F2");
        }
        // 记录年合计
        table.GetChild(5).GetChild(12).GetComponent<Text>().text = totalCashInYearly.ToString("F2");


        // ====================================================↓↓↓ 9_经理工资 ↓↓↓====================================================
        // 经理工资，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            table.GetChild(9).GetChild(i).GetComponent<Text>().text = (module.data.selfSalaryYearly / 12).ToString("F2");

            // 累加各月成本
            //totalCostMonthlyArr[i] += module.data.selfSalaryYearly / 12;
        }
        // 经理工资合计
        table.GetChild(9).GetChild(12).GetComponent<Text>().text = module.data.selfSalaryYearly.ToString("F2");

        // 累加合计成本
        //totalCostAll += module.data.selfSalaryYearly;
        // ====================================================↑↑↑ 9_经理工资 ↑↑↑====================================================


        // 10_员工工资
        double salaryCost = 0;
        // 取所有员工工资计算总额
        for (int i = 0; i < module.data.workers.Count; i++)
        {
            salaryCost += module.data.workers[i].realFundYearly;
        }
        // 加上用户自己的年度工资
        //salaryCost += module.data.selfSalaryYearly;

        // 换算每月
        double salaryCostMonthly = salaryCost / 12;
        // 员工工资，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            table.GetChild(10).GetChild(i).GetComponent<Text>().text = salaryCostMonthly.ToString("F2");
        }
        // 合计员工工资
        table.GetChild(10).GetChild(12).GetComponent<Text>().text = salaryCost.ToString("F2");

        // 11_租金，放1月、合计
        table.GetChild(11).GetChild(0).GetComponent<Text>().text = module.data.companyRent.ToString("F2");
        table.GetChild(11).GetChild(12).GetComponent<Text>().text = module.data.companyRent.ToString("F2");

        // 12_促销费、13_保险费，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            // 促销费
            table.GetChild(12).GetChild(i).GetComponent<Text>().text = (module.data.promotionFeeYearly / 12).ToString("F2");
            // 保险费
            table.GetChild(13).GetChild(i).GetComponent<Text>().text = module.data.totalInsuranceMonthly.ToString("F2");
        }
        // 12_促销费合计
        table.GetChild(12).GetChild(12).GetComponent<Text>().text = module.data.promotionFeeYearly.ToString("F2");
        // 13_保险费合计
        table.GetChild(13).GetChild(12).GetComponent<Text>().text = (module.data.totalInsuranceMonthly * 12).ToString("F2");


        // ====================================================↓↓↓ 14_维修费(月) ↓↓↓====================================================
        // 维修费，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            table.GetChild(14).GetChild(i).GetComponent<Text>().text = module.data.repairCostMonthly.ToString("F2");

            // 累加各月成本
            //totalCostMonthlyArr[i] += module.data.repairCostMonthly;
        }
        // 维修费合计
        table.GetChild(14).GetChild(12).GetComponent<Text>().text = (module.data.repairCostMonthly * 12).ToString("F2");

        // 累加合计成本
        //totalCostAll += (module.data.repairCostMonthly * 12);
        // ====================================================↑↑↑ 14_维修费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 15_水电费(月) ↓↓↓====================================================
        // 水电费，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            table.GetChild(15).GetChild(i).GetComponent<Text>().text = module.data.utilityBillMonthly.ToString("F2");

            // 累加各月成本
            //totalCostMonthlyArr[i] += module.data.utilityBillMonthly;
        }
        // 水电费合计
        table.GetChild(15).GetChild(12).GetComponent<Text>().text = (module.data.utilityBillMonthly * 12).ToString("F2");

        // 累加合计成本
        //totalCostAll += (module.data.utilityBillMonthly * 12);
        // ====================================================↑↑↑ 15_水电费(月) ↑↑↑====================================================


        // ====================================================↓↓↓ 16_电话费(月) ↓↓↓====================================================
        // 电话费，从1月份开始算
        for (int i = 1; i < 12; i++)
        {
            table.GetChild(16).GetChild(i).GetComponent<Text>().text = module.data.phoneBillMonthly.ToString("F2");

            // 累加各月成本
            //totalCostMonthlyArr[i] += module.data.phoneBillMonthly;
        }
        // 电话费合计
        table.GetChild(16).GetChild(12).GetComponent<Text>().text = (module.data.phoneBillMonthly * 12).ToString("F2");

        // 累加合计成本
        //totalCostAll += (module.data.phoneBillMonthly * 12);
        // ====================================================↑↑↑ 16_电话费(月) ↑↑↑====================================================


        // 17_宽带费，放0月、合计
        table.GetChild(17).GetChild(0).GetComponent<Text>().text = (module.data.broadbandFeeMonthly * 12).ToString("F2");
        table.GetChild(17).GetChild(12).GetComponent<Text>().text = (module.data.broadbandFeeMonthly * 12).ToString("F2");

        // 18_办公用品费，放0月、合计
        table.GetChild(18).GetChild(0).GetComponent<Text>().text = (module.data.officeSuppliesCostMonthly * 12).ToString("F2");
        table.GetChild(18).GetChild(12).GetComponent<Text>().text = (module.data.officeSuppliesCostMonthly * 12).ToString("F2");

        // 20_其他投资，放0月、合计
        table.GetChild(20).GetChild(0).GetComponent<Text>().text = module.data.totalOtherInvestmentCosts.ToString("F2");
        table.GetChild(20).GetChild(12).GetComponent<Text>().text = module.data.totalOtherInvestmentCosts.ToString("F2");

        // 21_总固定资产费，放0月、合计
        table.GetChild(21).GetChild(0).GetComponent<Text>().text = module.data.totalFixedAssetsCosts.ToString("F2");
        table.GetChild(21).GetChild(12).GetComponent<Text>().text = module.data.totalFixedAssetsCosts.ToString("F2");

        // 22_开办费，放0月、合计
        table.GetChild(22).GetChild(0).GetComponent<Text>().text = module.data.totalStartUpCosts.ToString("F2");
        table.GetChild(22).GetChild(12).GetComponent<Text>().text = module.data.totalStartUpCosts.ToString("F2");

        // 23_一次性装修费，放0月、合计
        table.GetChild(23).GetChild(0).GetComponent<Text>().text = module.data.totalOneTimeDecorationCost.ToString("F2");
        table.GetChild(23).GetChild(12).GetComponent<Text>().text = module.data.totalOneTimeDecorationCost.ToString("F2");

        // 24_增值税
        double vATTotal = 0;
        for (int i = 0; i < 12; i++)
        {
            table.GetChild(24).GetChild(i).GetComponent<Text>().text = module.data.vATMonthlyArr[i].ToString("F2");
            vATTotal += module.data.vATMonthlyArr[i];
        }
        table.GetChild(24).GetChild(12).GetComponent<Text>().text = vATTotal.ToString("F2");

        // 25_附加税费
        double surTaxTotal = 0;
        for (int i = 0; i < 12; i++)
        {
            table.GetChild(25).GetChild(i).GetComponent<Text>().text = module.data.surTaxMonthlyArr[i].ToString("F2");
            surTaxTotal += module.data.surTaxMonthlyArr[i];
        }
        table.GetChild(25).GetChild(12).GetComponent<Text>().text = surTaxTotal.ToString("F2");

        // 26_企业所得税
        table.GetChild(26).GetChild(0).GetComponent<Text>().text = module.data.enterpriseIncomeTax.ToString("F2");
        table.GetChild(26).GetChild(12).GetComponent<Text>().text = module.data.enterpriseIncomeTax.ToString("F2");

        double[] totalCashOutMonthlyArr = new double[12];
        double totalCashOutMonthly = 0;
        double totalCashOutYearly = 0;
        // 27_取所有【现金流出】各月总和
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            totalCashOutMonthly = 0;
            for (int j = 6; j < 27; j++)
            {
                // 累计月
                totalCashOutMonthly += double.Parse(table.GetChild(j).GetChild(monthIdx).GetComponent<Text>().text);
            }
            totalCashOutMonthlyArr[monthIdx] = totalCashOutMonthly;
            // 累计年
            totalCashOutYearly += totalCashOutMonthly;

            // 记录月合计
            table.GetChild(27).GetChild(monthIdx).GetComponent<Text>().text = totalCashOutMonthly.ToString("F2");
        }
        // 记录年合计
        table.GetChild(27).GetChild(12).GetComponent<Text>().text = totalCashOutYearly.ToString("F2");

        // 28_月底现金 
        double[] cashSavedMonthlyArr = new double[12];
        double cashSavedMonthlyTotal = 0;

        // 0_同步计算月初与月底现金
        for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        {
            // 去年12月
            if (monthIdx == 0)
            {
                // 月初是0
                cashAtMonthBeginningArr[0] = 0;
                table.GetChild(0).GetChild(0).GetComponent<Text>().text = cashAtMonthBeginningArr[0].ToString("F2");

                // 计算月底 = 月初现金 + 月现金流入 - 月现金流出
                cashSavedMonthlyArr[0] = cashAtMonthBeginningArr[0] + totalCashInMonthlyArr[monthIdx] - totalCashOutMonthlyArr[monthIdx];
                table.GetChild(28).GetChild(monthIdx).GetComponent<Text>().text = cashSavedMonthlyArr[0].ToString("F2");
            }
            else
            {
                // 计算月初 = 上一个月底
                cashAtMonthBeginningArr[monthIdx] = cashSavedMonthlyArr[monthIdx - 1];
                table.GetChild(0).GetChild(monthIdx).GetComponent<Text>().text = cashAtMonthBeginningArr[monthIdx].ToString("F2");
                // 累积月初
                cashAtMonthBeginingTotal += cashAtMonthBeginningArr[monthIdx];

                // 计算月底 = 月初现金 + 月现金流入 - 月现金流出
                cashSavedMonthlyArr[monthIdx] = cashAtMonthBeginningArr[monthIdx] + totalCashInMonthlyArr[monthIdx] - totalCashOutMonthlyArr[monthIdx];
                table.GetChild(28).GetChild(monthIdx).GetComponent<Text>().text = cashSavedMonthlyArr[monthIdx].ToString("F2");
            }

            // 累积月底
            cashSavedMonthlyTotal += cashSavedMonthlyArr[monthIdx];
        }

        // 合计月初现金
        table.GetChild(0).GetChild(12).GetComponent<Text>().text = cashAtMonthBeginingTotal.ToString("F2");
        // 合计月底现金
        table.GetChild(28).GetChild(12).GetComponent<Text>().text = cashSavedMonthlyTotal.ToString("F2");
    }

    // 12月说明intro
    public GameObject introPanel_MonthIntro;
    public void OnBtnClick_MonthIntro()
    {
        introPanel_MonthIntro.SetActive(true);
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
