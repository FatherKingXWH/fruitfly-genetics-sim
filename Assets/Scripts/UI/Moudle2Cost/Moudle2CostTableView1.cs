using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2CostTableView1 : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Button addButton;
    public GameObject worker;
    public GameObject addPanel;
    public Dropdown dropdown_Classification;
    public InputField input1;
    public InputField input2;
    public Button closePanelButton;
    public Dropdown dropdown_NeededMonth;

    public Button addDataButton;

    // 流动资金
    public Text costText;
    private bool canAddPlan;

    Moudle2 moudle2;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        nextButton.onClick.AddListener(ButtonEvent);
        addButton.onClick.AddListener(ShowPanel);

        addDataButton.onClick.AddListener(AddCostPlan);
        closePanelButton.onClick.AddListener(ClosePanel);

        moudle2 = (Moudle2)Main.MoudleControl.moudle;

        // 初始化
        // 如果【促销方式】选择了【人员推销】
        if (moudle2.data.promotionWay.Contains("人员推销"))
        {
            // 添加固定成本，不包括【促销费用】，包括【薪资】、【租金】
            AddFixedCost(false);
        }
        else
        {
            // 添加固定成本，包括【促销费用】、【薪资】、【租金】
            AddFixedCost(true);
        }

        // 初始化一下
        OnDropdownValueChanged_Classification();
    }

    public GameObject tip;
    protected virtual void ButtonEvent()
    {
        if (table.childCount <= 1)
        {
            return;
        }

        // 产品对应的 购买并储存原材料和商品的费用(月)表 没有全部填好
        if (pmcvDic.Count < moudle2.data.productsList.Count)
        {
            tip.SetActive(true);

            return;
        }

        nextAction?.Invoke();
        Hide();
    }

    void ShowPanel()
    {
        addPanel.gameObject.SetActive(true);
    }

    void ClosePanel()
    {
        addPanel.gameObject.SetActive(false);
    }

    public GameObject text_Name;
    public GameObject text_Number;
    public GameObject scrollView_costTable;

    public Transform table_ProductsName;
    public Transform table_MonthlySalesVolume;
    public Transform table_MonthlyCost;
    public Transform table_ShowDetail;

    // 一次游戏运行期间，Table_ShowDetail 下的 SellPlan（"调整"按钮）首次出现时播放一次讲解音频
    private static bool showDetailAudioPlayed;

    public void OnDropdownValueChanged_Classification()
    {
        // 修复（反馈第33/34条）：促销费(月)/工资(月)/租金(年)/保险费(月) 这4项
        // 是系统根据前面步骤自动计算并已添加到表格的固定成本，学生不能选择。
        // value: 0=购买原材料 1=促销费 2=工资 3=租金 4=保险费 5=其他费用 6~10=水电费/维修费/电话费/宽带费/办公用品费
        if (dropdown_Classification.value >= 1 && dropdown_Classification.value <= 4)
        {
            // 弹提示，并重置回上一个合法选项（默认回到"购买原材料"）
            Main.UI.ShowOrLoadView<MessageBoxView>().SetContent("该项费用已由系统自动计算，无需选择");
            Main.UI.ShowOrLoadView<MessageBoxView>().SetAction(null, "确定");
            dropdown_Classification.value = 0;
            return;
        }

        // 购买并储存原材料和商品的费用（月）
        if (dropdown_Classification.value == 0)
        {
            // 隐藏消费名称、金额
            text_Name.SetActive(false);
            text_Number.SetActive(false);

            // 根据产品数量，动态显示产品基准值scroll view
            int productCount = moudle2.data.productsList.Count;
            ShowProductCostTable(table_ProductsName, productCount);
            ShowProductCostTable(table_MonthlySalesVolume, productCount);
            ShowProductCostTable(table_MonthlyCost, productCount);

            // 产品对应的 购买并储存原材料和商品的费用(月)表 全部填好了
            if (pmcvDic.Count >= moudle2.data.productsList.Count)
            {
                // 显示 addDataButton
                addDataButton.SetActive(true);
            }
            else
            {
                // 否则隐藏 addDataButton
                addDataButton.SetActive(false);
            }

            scrollView_costTable.SetActive(true);
        }
        else
        {
            // 恢复显示消费名称、金额
            text_Name.SetActive(true);
            text_Number.SetActive(true);

            scrollView_costTable.SetActive(false);

            // 显示 addDataButton
            addDataButton.SetActive(true);
        }
    }

    void ShowProductCostTable(Transform t, int maxNum)
    {
        //先隐藏所有子对象
        for (int i = 0; i < t.childCount; i++)
        {
            t.GetChild(i).gameObject.SetActive(false);
        }
        // 按照产品数量，动态显示表格
        for (int i = 0; i < maxNum; i++)
        {
            // 设置产品名称
            if (t == table_ProductsName)
            {
                t.GetChild(i).GetComponent<Text>().text = moudle2.data.productsList[i];
            }
            t.GetChild(i).gameObject.SetActive(true);
        }
    }

    // 检查是否对应的输入框有值
    public void OnInputFieldEditDone_MonthlySalesVolume(int idx)
    {
        // 无输入
        if (string.IsNullOrEmpty(table_MonthlySalesVolume.GetChild(idx).GetComponentInChildren<InputField>().text) == true)
        {
            // 隐藏【调整】按钮
            table_ShowDetail.GetChild(idx).gameObject.SetActive(false);
            return;
        }

        // 有输入
        else
        {
            // 对应的输入框有值
            if (string.IsNullOrEmpty(table_MonthlyCost.GetChild(idx).GetComponentInChildren<InputField>().text) == false)
            {
                // 显示【调整】按钮
                table_ShowDetail.GetChild(idx).gameObject.SetActive(true);
            }
            else
            {
                // 隐藏【调整】按钮
                table_ShowDetail.GetChild(idx).gameObject.SetActive(false);
            }
        }
    }

    // 检查是否对应的输入框有值
    public void OnInputFieldEditDone_MonthlyCost(int idx)
    {
        // 无输入
        if (string.IsNullOrEmpty(table_MonthlyCost.GetChild(idx).GetComponentInChildren<InputField>().text) == true)
        {
            table_ShowDetail.GetChild(idx).gameObject.SetActive(false);

            return;
        }
        // 有输入
        else
        {
            // 月销售额要四舍五入
            table_MonthlyCost.GetChild(idx).GetComponentInChildren<InputField>().text =
              double.Parse(table_MonthlyCost.GetChild(idx).GetComponentInChildren<InputField>().text).ToString("F2");

            // 对应的输入框有值
            if (string.IsNullOrEmpty(table_MonthlySalesVolume.GetChild(idx).GetComponentInChildren<InputField>().text) == false)
            {
                table_ShowDetail.GetChild(idx).gameObject.SetActive(true);
            }
            // 对应的输入框无值
            else
            {
                table_ShowDetail.GetChild(idx).gameObject.SetActive(false);
            }
        }
    }

    public GameObject moudle2ProductMonthCostView;
    public Dictionary<int, GameObject> pmcvDic = new Dictionary<int, GameObject>();
    public void OnBtnClick_ShowDetail(int idx)
    {
        // 如果有，打开
        if (pmcvDic.ContainsKey(idx) && pmcvDic[idx] != null)
        {
            pmcvDic[idx].SetActive(true);
        }
        // 没有则创建
        else
        {
            GameObject pmcv = Instantiate(moudle2ProductMonthCostView, transform.parent);
            pmcv.name = "Moudle2ProductMonthCostView_" + idx;
            pmcv.transform.localPosition = Vector3.zero;
            pmcv.transform.localScale = Vector3.one;

            // 月销售量
            int monthlySalesVolume = int.Parse(table_MonthlySalesVolume.GetChild(idx).GetComponentInChildren<InputField>().text);
            double monthlyCost = double.Parse(table_MonthlyCost.GetChild(idx).GetComponentInChildren<InputField>().text);
            pmcv.GetComponent<Moudle2ProductMonthCostView>().SetProductData(idx, moudle2.data.productsList[idx], monthlySalesVolume, monthlyCost);

            pmcvDic.Add(idx, pmcv);
        }
    }

    /// <summary>
    /// 添加固定成本，可以包括或不包括【促销费用】
    /// </summary>
    /// <param name="isIncludingSaleCost"></param>
    void AddFixedCost(bool isIncludingSalesCost)
    {
        // 需要加上【促销费用】
        if (isIncludingSalesCost == true)
        {
            // 每月促销费用
            GameObject salesCostplan = Instantiate(worker);
            salesCostplan.GetComponentInChildren<Button>().interactable = false;
            salesCostplan.SetActive(true);
            salesCostplan.transform.SetParent(table);
            salesCostplan.transform.SetLocalPositionZ(0);
            salesCostplan.transform.localScale = Vector3.one;
            salesCostplan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = "促销费（月）";
            salesCostplan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = "每月固定促销费";
            salesCostplan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = (moudle2.data.promotionFeeYearly / 12).ToString("F2");

            // 显示introBtn
            salesCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.onClick.AddListener(() => OnBtnClick_Intro(0));
            salesCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.gameObject.SetActive(true);
        }

        // 薪资费用
        GameObject salaryCostplan = Instantiate(worker);
        salaryCostplan.GetComponentInChildren<Button>().interactable = false;
        salaryCostplan.SetActive(true);
        salaryCostplan.transform.SetParent(table);
        salaryCostplan.transform.SetLocalPositionZ(0);
        salaryCostplan.transform.localScale = Vector3.one;
        salaryCostplan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = "工资（月）";
        salaryCostplan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = "每月固定工资";
        // 显示introBtn
        salaryCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.onClick.AddListener(() => OnBtnClick_Intro(1));
        salaryCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.gameObject.SetActive(true);

        double salaryCost = 0;
        // 取所有员工工资计算总额
        for (int i = 0; i < moudle2.data.workers.Count; i++)
        {
            salaryCost += moudle2.data.workers[i].realFundYearly;
        }
        // 加上用户自己的年度工资
        salaryCost += moudle2.data.selfSalaryYearly;

        // 换算每月
        salaryCost = salaryCost / 12;
        salaryCostplan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = salaryCost.ToString("F2");

        // 租金费用
        GameObject rentCostplan = Instantiate(worker);
        rentCostplan.GetComponentInChildren<Button>().interactable = false;
        rentCostplan.SetActive(true);
        rentCostplan.transform.SetParent(table);
        rentCostplan.transform.SetLocalPositionZ(0);
        rentCostplan.transform.localScale = Vector3.one;
        rentCostplan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = "租金（年）";
        rentCostplan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = "每年固定租金";
        rentCostplan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = moudle2.data.companyRent.ToString("F2");
        // 显示introBtn
        rentCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.onClick.AddListener(() => OnBtnClick_Intro(2));
        rentCostplan.transform.GetChild(0).GetChild(1).GetComponentInChildren<Button>(true)?.gameObject.SetActive(true);

        RefreshTable();
    }

    public GameObject[] introsArr;
    public void OnBtnClick_Intro(int idx)
    {
        introsArr[idx].SetActive(true);
    }


    // 添加费用
    void AddCostPlan()
    {
        // 购买并储存原材料和商品的费用
        if (dropdown_Classification.value == 0)
        {
            GameObject plan = Instantiate(worker);
            plan.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                DestroyImmediate(plan);
                RefreshTable();
            });
            plan.SetActive(true);
            plan.transform.SetParent(table);
            plan.transform.SetLocalPositionZ(0);
            plan.transform.localScale = Vector3.one;
            // 分类
            plan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = dropdown_Classification.captionText.text;
            // 消费名称
            plan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = "购买并储存原材料和商品的费用（月）";
            // 计算所有产品的月总成本费用
            double totalProductCost = 0;
            for (int productIdx = 0; productIdx < moudle2.data.productsList.Count; productIdx++)
            {
                for (int monthIdx = 0; monthIdx < 12; monthIdx++)
                {
                    totalProductCost += moudle2.data.monthlyTotalCostDic[productIdx][monthIdx];

                    Debug.Log("productIdx: " + productIdx);
                    Debug.Log("monthIdx: " + monthIdx);
                    Debug.Log("totalProductCost: " + totalProductCost);
                }
            }
            // 算月平均数
            double totalProductMonthlyCost = totalProductCost / 12;
            plan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = totalProductMonthlyCost.ToString("F2");
        }
        // 其它
        else
        {
            if (string.IsNullOrEmpty(input1.text) || string.IsNullOrEmpty(input2.text))
            {
                return;
            }

            GameObject plan = Instantiate(worker);
            plan.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                DestroyImmediate(plan);
                RefreshTable();
            });
            plan.SetActive(true);
            plan.transform.SetParent(table);
            plan.transform.SetLocalPositionZ(0);
            plan.transform.localScale = Vector3.one;
            plan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = dropdown_Classification.captionText.text;
            plan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = input1.text;
            plan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = input2.text;
        }

        RefreshTable();

        ClosePanel();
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

        if (table.childCount > 0)
        {
            double yearCost = 0;
            double monthCost = 0;

            // 宽带费
            moudle2.data.broadbandFeeMonthly = 0;

            // 计算各类年/月费用综合
            for (int i = 0; i < table.childCount; i++)
            {
                // 年费用相加
                if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("年"))
                {
                    double cost = double.Parse(table.GetChild(i).GetChild(0).GetChild(3).GetComponent<Text>().text);
                    yearCost += cost;

                }
                // 月费用相加
                else
                {
                    double cost = double.Parse(table.GetChild(i).GetChild(0).GetChild(3).GetComponent<Text>().text);
                    monthCost += cost;

                    // 累计宽带费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("宽带费"))
                    {
                        moudle2.data.broadbandFeeMonthly += cost;

                        // 这里先不加宽带费，后面按照年算
                        monthCost -= cost;
                    }
                    // 累计保险费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("保险"))
                    {
                        moudle2.data.totalInsuranceMonthly += cost;
                    }
                    // 累计维修费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("维修费"))
                    {
                        moudle2.data.repairCostMonthly += cost;
                    }
                    // 累计水电费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("水电费"))
                    {
                        moudle2.data.utilityBillMonthly += cost;
                    }
                    // 累计电话费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("电话费"))
                    {
                        moudle2.data.phoneBillMonthly += cost;
                    }
                    // 累计电话费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("电话费"))
                    {
                        moudle2.data.phoneBillMonthly += cost;
                    }
                    // 累计办公用品购置费（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("办公用品"))
                    {
                        moudle2.data.officeSuppliesCostMonthly += cost;
                    }
                    // 其他费用（月）
                    if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("其他"))
                    {
                        moudle2.data.otherCostMonthly += cost;
                    }
                }
            }

            // 累计保险费（月），需要同时加上员工平均保险费（月）
            moudle2.data.totalInsuranceMonthly += moudle2.data.averageStuffInsuranceMonthly;

            // 计算前几月流动资金总额 = (原材料 + 促销费 + 工资 + 保险费 + 其他费用) * 预留月数 + 租金（年） + 宽带费（年）
            double totalCost;
            // 这里不用加租金（年），因为列表里会自动添加相应费用
            totalCost = monthCost * moudle2.data.wCNeededMonth + yearCost + moudle2.data.broadbandFeeMonthly * 12;
            costText.text = totalCost.ToString("F2");

            if (moudle2)
            {
                moudle2.data.totalWorkingCapital = totalCost;

                // 月流动资金，后面计算产品定价用
                moudle2.data.workingCapitalMonthly = totalCost / moudle2.data.wCNeededMonth;
            }
        }

        Vector2 sizeDelta = table.parent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 62 * (table.childCount + 1);
        table.parent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        table.parent.parent.parent.Find("Slider").gameObject.SetActive(table.parent.GetComponent<RectTransform>().sizeDelta.y >
            table.parent.parent.parent.GetComponent<RectTransform>().sizeDelta.y);
    }

    public void OnDropdown_NeededMonthValueChanged()
    {
        moudle2.data.wCNeededMonth = int.Parse(dropdown_NeededMonth.options[dropdown_NeededMonth.value].text);

        // 刷新列表
        RefreshTable();
    }

    // 一次游戏运行期间，Table_ShowDetail 下的 SellPlan（"调整"按钮）激活数量首次 >= 1 时播放讲解音频
    // 用 static 标记保证整局只播一次（重新进入 Play 会重置）
    private void Update()
    {
        if (showDetailAudioPlayed || table_ShowDetail == null) return;

        for (int i = 0; i < table_ShowDetail.childCount; i++)
        {
            if (!table_ShowDetail.GetChild(i).gameObject.activeSelf) continue;

            showDetailAudioPlayed = true;
            Main.AudioControl.PlayAudio("Audio_260619/Moudle2CostTableView1");
            break;
        }
    }
}