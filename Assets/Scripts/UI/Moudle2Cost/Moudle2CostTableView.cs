using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2CostTableView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Button addButton;
    public GameObject worker;
    public GameObject addPanel;
    public Button addWorkButton;
    public Button closePanelButton;
    List<string> contentList = new List<string>
    {
        "固定资产是指企业为生产产品、提供劳务、出租或者经营管理而持有的、使用时间超过12个月的，价值达到一定标准的非货币性资产，包括房屋、建筑物、机器、机械、运输工具以及其他与生产经营活动有关的设备、器具、工具等。固定资产是企业的劳动手段，也是企业赖以生产经营的主要资产。",
        "无形资产是指没有实物形态的可辨认非货币性资产。无形资产具有广义和狭义之分，广义的无形资产包括金融资产、长期股权投资、专利权、商标权等，因为它们没有物质实体，而是表现为某种法定权利或技术。但是，会计上通常将无形资产作狭义的理解，即将专利权、商标权等称为无形资产。",
        "开办费是指企业在筹建期间发生的各项费用，包括培训费、差旅费、印刷费、注册登记费以及不计入固定资产和无形资产价值的借款费用等。",
        "除上述投资外，开办企业还可能发生一次性装修费、转让费等支出。"
    };

    public Text addPanelContent;
    // 下拉单 分类 
    public Dropdown dropdown_Type;
    // 下拉单 消费类别
    public Dropdown dropdown_Consumption;

    public Transform bottom;
    public Text num1Text;
    public Text num2Text;
    bool isCanAddSell = true;

    // 其他投资 一次性装修费用 text
    public GameObject bottom_3_text_2;
    // 其他投资 一次性装修费用 inputField
    public GameObject bottom_3_inputField_2;

    private List<List<string>> dropdown2List = new List<List<string>>
    {
        new List<string>{ "企业用地和建筑-造房（折旧/摊销年限：20年）",
            "企业用地和建筑-买房（折旧/摊销年限：20年）",
            "设备-机器（折旧/摊销年限：10年）",
            "设备-机械（折旧/摊销年限：10年）",
            "设备-工具（折旧/摊销年限：5年）",
            "设备-车辆（折旧/摊销年限：4年）",
            "设备-办公家具（折旧/摊销年限：5年）",
            "设备-其他(请注明)（折旧/摊销年限：1年）"},
        new List<string>{ "特许经营权（折旧/摊销年限：30年）",
            "商标权（折旧/摊销年限：20年）",
            "专利权（折旧/摊销年限：15年）",
            "土地使用权（折旧/摊销年限：50年）",
            "大型软件（折旧/摊销年限：15年）",
            "其他(请注明)（折旧/摊销年限：15年）"},
        new List<string>{"培训费","差旅费","印刷费","注册登记费","不计入无形资产与固定资产价值的借款费用","其他(请注明)"},
        new List<string>{ "一次性装修费用（折旧/摊销年限：5年）", "转让费","其他(请注明)"},
    };

    private Dictionary<string, int> itemYearDic = new Dictionary<string, int>
    {
        { "企业用地和建筑-造房（折旧/摊销年限：20年）",20 },
        { "企业用地和建筑-买房（折旧/摊销年限：20年）",20 },
        { "设备-机器（折旧/摊销年限：10年）",10 },
        { "设备-机械（折旧/摊销年限：10年）",10 },
        { "设备-工具（折旧/摊销年限：5年）",5 },
        { "设备-车辆（折旧/摊销年限：4年）",4 },
        { "设备-办公家具（折旧/摊销年限：5年）",5 },
        { "设备-其他(请注明)（折旧/摊销年限：1年）",1 },
        { "特许经营权（折旧/摊销年限：30年）",30 },
        { "商标权（折旧/摊销年限：20年）",20 },
        { "专利权（折旧/摊销年限：15年）",15 },
        { "土地使用权（折旧/摊销年限：50年）",50 },
        { "大型软件（折旧/摊销年限：15年）",15 },
        { "其他(请注明)（折旧/摊销年限：15年）",15 },
        { "一次性装修费用（折旧/摊销年限：5年）",5 },
    };

    Moudle2 moudle2;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        moudle2 = (Moudle2)Main.MoudleControl.moudle;

        nextButton.onClick.AddListener(ButtonEvent);
        addButton.onClick.AddListener(AddSellPlan);
        addPanel.SetActive(false);

        addWorkButton.onClick.AddListener(AddSell);
        closePanelButton.onClick.AddListener(ClosePanel);

        dropdown_Type.onValueChanged.AddListener(SetAddPanel);

        // 固定资产-数量 输入完毕
        bottom.GetChild(0).Find("InputField_1").GetComponent<InputField>().onValueChanged.AddListener(InputField0Event);
        // 固定资产-单价 输入完毕
        bottom.GetChild(0).Find("InputField_2").GetComponent<InputField>().onValueChanged.AddListener(InputField0Event);

        // 无形资产-总金额 输入完毕
        bottom.GetChild(1).Find("InputField_1").GetComponent<InputField>().onEndEdit.AddListener(InputField1Event);
        // 开办费-总金额 输入完毕
        bottom.GetChild(2).Find("InputField_1").GetComponent<InputField>().onEndEdit.AddListener(InputField2Event);
        // 其他投资-总金额 输入完毕
        bottom.GetChild(3).Find("InputField_1").GetComponent<InputField>().onEndEdit.AddListener(InputField3Event);

        bottom_3_text_2.SetActive(false);
        bottom_3_inputField_2.SetActive(false);

        SetAddPanel(0);
    }

    void InputField0Event(string str)
    {
        string str1 = bottom.GetChild(0).Find("InputField_1").GetComponent<InputField>().text;
        string str2 = bottom.GetChild(0).Find("InputField_2").GetComponent<InputField>().text;
        isCanAddSell = !string.IsNullOrEmpty(str1) && !string.IsNullOrEmpty(str2);
        if (isCanAddSell == false)
        {
            bottom.GetChild(0).Find("InputField_3").GetComponent<InputField>().text = "";
            bottom.GetChild(0).Find("InputField_4").GetComponent<InputField>().text = "";
        }
        else
        {
            int num = 1;
            if (itemYearDic.TryGetValue(dropdown_Consumption.captionText.text, out num) == false)
            {
                num = 1;
            }

            // 总价
            bottom.GetChild(0).Find("InputField_4").GetComponent<InputField>().text =
                (float.Parse(str1) * float.Parse(str2)).ToString("F2");
            // 月折旧
            bottom.GetChild(0).Find("InputField_3").GetComponent<InputField>().text =
                (float.Parse(str1) * float.Parse(str2) / num / 12).ToString("F2");
        }
    }

    // 无形资产-总金额 输入完毕
    void InputField1Event(string str)
    {
        string str_0 = bottom.GetChild(1).Find("InputField_1").GetComponent<InputField>().text;
        Debug.Log("InputField1Event() str_0, before: " + str_0);

        // 防止直接改【消费类别】时报错
        if (str_0.Length == 0)
        {
            return;
        }

        if (str_0[str_0.Length - 1] == '.')
        {
            Debug.Log("InputField1Event() 数字没输完，加0");
            str_0 = str_0 + '0';
        }

        //Debug.Log("InputField1Event() float.Parse(str_0): " + float.Parse(str_0));
        //Debug.Log("InputField1Event() Mathf.Round(float.Parse(str_0) * 100f) / 100): " + Mathf.Round(float.Parse(str_0) * 100f) / 100);
        // 保留两位小数
        str_0 = double.Parse(str_0).ToString("F2"); // 使用double，防止大数错误地加了小数点
        Debug.Log("InputField1Event() str_0 after: " + str_0);
        bottom.GetChild(1).Find("InputField_1").GetComponent<InputField>().text = str_0;

        // 总金额未输入
        isCanAddSell = !string.IsNullOrEmpty(str_0);

        if (isCanAddSell == false)
        {
            // 月折旧置空
            bottom.GetChild(1).Find("InputField_2").GetComponent<InputField>().text = "";
            //bottom.GetChild(1).Find("InputField3").GetComponent<InputField>().text = "";
        }
        else
        {
            int num = 1;
            if (!itemYearDic.TryGetValue(dropdown_Consumption.captionText.text, out num))
            {
                num = 1;
            }

            //bottom.GetChild(1).Find("InputField4").GetComponent<InputField>().text = (float.Parse(str1)).ToString();
            // 计算 月折旧额/摊销额 = 总金额/摊销年限/12
            double amortizationMonthly = double.Parse(str_0) / num / 12;
            bottom.GetChild(1).Find("InputField_2").GetComponent<InputField>().text = amortizationMonthly.ToString("F2");
        }
    }

    // 无形资产-选择消费类别
    public void OnDropdown_ConsumptionValueChanged()
    {
        // 无形资产
        if (dropdown_Type.value == 1)
        {
            // 刷新【总金额】数值
            InputField1Event(bottom.GetChild(1).Find("InputField_1").GetComponent<InputField>().text);
        }
        // 其他投资
        else if (dropdown_Type.value == 3)
        {
            // 一次性装修费用
            if (dropdown_Consumption.value == 0)
            {
                // 显示一次性装修费用对应UI
                bottom_3_text_2.SetActive(true);
                bottom_3_inputField_2.SetActive(true);
                // 刷新【总金额】数值
                InputField3Event(bottom.GetChild(3).Find("InputField_1").GetComponent<InputField>().text);
            }
            // 非【一次性装修费用】
            else
            {
                // 隐藏一次性装修费用对应UI
                bottom_3_text_2.SetActive(false);
                bottom_3_inputField_2.SetActive(false);
            }
        }
    }

    // 开办费 - 总金额 输入完毕
    void InputField2Event(string str)
    {
        string str_0 = bottom.GetChild(2).Find("InputField_1").GetComponent<InputField>().text;
        Debug.Log("InputField2Event() str_0, before: " + str_0);

        if (str_0.Length == 0)
        {
            return;
        }

        if (str_0[str_0.Length - 1] == '.')
        {
            Debug.Log("InputField2Event() 数字没输完，加0");
            str_0 = str_0 + '0';
        }
        // 保留两位小数
        str_0 = double.Parse(str_0).ToString("F2"); // 使用double，防止大数错误地加了小数点
        Debug.Log("InputField2Event() str_0 after: " + str_0);

        isCanAddSell = !string.IsNullOrEmpty(str_0);
        //if (cannotAddSell)
        //{
        //    bottom.GetChild(2).Find("InputField4").GetComponent<InputField>().text = "";
        //}
        //else
        //{
        //    bottom.GetChild(2).Find("InputField4").GetComponent<InputField>().text = (float.Parse(str1)).ToString();
        //}
    }

    // 其他投资 - 总金额 输入完毕
    void InputField3Event(string str)
    {
        string str_0 = bottom.GetChild(3).Find("InputField_1").GetComponent<InputField>().text;
        Debug.Log("InputField3Event() str_0, before: " + str_0);

        if (str_0.Length == 0)
        {
            return;
        }

        if (str_0[str_0.Length - 1] == '.')
        {
            Debug.Log("InputField3Event() 数字没输完，加0");
            str_0 = str_0 + '0';
        }
        // 保留两位小数
        str_0 = double.Parse(str_0).ToString("F2"); // 使用double，防止大数错误地加了小数点
        Debug.Log("InputField3Event() str_0 after: " + str_0);

        // 未输入【总金额】
        isCanAddSell = !string.IsNullOrEmpty(str_0);

        // 一次性装修费用，需要计算 月折旧/摊销额
        if (dropdown_Consumption.value == 0)
        {
            // 不可添加
            if (isCanAddSell == false)
            {
                // 月折旧置空
                bottom.GetChild(3).Find("InputField_2").GetComponent<InputField>().text = "";
            }
            else
            {
                int num = 1;
                if (!itemYearDic.TryGetValue(dropdown_Consumption.captionText.text, out num))
                {
                    num = 1;
                }
                // 计算 月折旧额/摊销额 = 总金额/摊销年限/12
                double amortizationMonthly = double.Parse(str_0) / num / 12;
                bottom.GetChild(3).Find("InputField_2").GetComponent<InputField>().text = amortizationMonthly.ToString("F2");
            }
        }
    }

    // 选择投资分类
    void SetAddPanel(int num)
    {
        dropdown_Consumption.options.Clear();

        addPanelContent.text = contentList[num];

        foreach (string opinion in dropdown2List[num])
        {
            dropdown_Consumption.options.Add(new Dropdown.OptionData(opinion));
        }
        dropdown_Consumption.value = 0;
        dropdown_Consumption.captionText.text = dropdown_Consumption.options[0].text;

        for (int i = 0; i < bottom.childCount; i++)
        {
            bottom.GetChild(i).gameObject.SetActive(false);
        }

        bottom.GetChild(num).gameObject.SetActive(true);

        // 其他投资
        if (dropdown_Type.value == 3)
        {
            // 显示一次性装修费用对应UI
            bottom_3_text_2.SetActive(true);
            bottom_3_inputField_2.SetActive(true);
        }
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        addPanel.SetActive(false);
    }

    protected virtual void ButtonEvent()
    {
        if (table.childCount <= 0)
        {
            return;
        }

        nextAction?.Invoke();
        Hide();
    }

    void AddSellPlan()
    {
        isCanAddSell = false;

        addPanel.SetActive(true);
        foreach (InputField input in addPanel.GetComponentsInChildren<InputField>())
        {
            input.text = "";
        }
        tip_AddSell.SetActive(false);
    }

    public GameObject tip_AddSell;
    void AddSell()
    {
        isCanAddSell = true;

        // 检查是否可添加
        foreach (InputField input in addPanel.GetComponentsInChildren<InputField>())
        {
            if (string.IsNullOrEmpty(input.text))
            {
                isCanAddSell = false;

                tip_AddSell.SetActive(true);
                return;
            }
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

        // 分类
        plan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = dropdown_Type.captionText.text;
        // 消费类别
        // 企业用地和建筑-造房（折旧/摊销年限：20年）-> 企业用地和建筑-造房
        plan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = dropdown_Consumption.captionText.text.Split('（')[0];
        // 消费名称
        plan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text =
            bottom.GetChild(dropdown_Type.value).Find("InputField_0").GetComponent<InputField>().text;

        // 消费类别_0 固定资产
        if (dropdown_Type.value == 0)
        {
            // 数量
            plan.transform.GetChild(0).GetChild(4).GetComponent<Text>().text =
                bottom.GetChild(0).Find("InputField_1").GetComponent<InputField>().text;

            // 单价（金额），可能有
            if (bottom.GetChild(dropdown_Type.value).Find("InputField_2"))
            {
                plan.transform.GetChild(0).GetChild(5).GetComponent<Text>().text =
                    bottom.GetChild(dropdown_Type.value).Find("InputField_2").GetComponent<InputField>().text;
            }

            // 月摊销（第6列，与 RefreshTable 读取列对齐）
            plan.transform.GetChild(0).GetChild(6).GetComponent<Text>().text =
                bottom.GetChild(0).Find("InputField_3").GetComponent<InputField>().text;
            // 总金额（第7列，与 RefreshTable 读取列对齐）
            plan.transform.GetChild(0).GetChild(7).GetComponent<Text>().text =
                bottom.GetChild(0).Find("InputField_4").GetComponent<InputField>().text;
        }
        else
        {
            // 消费类别
            //plan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = "1";

            // 无形资产
            if (dropdown_Type.value == 1)
            {
                // 数量
                plan.transform.GetChild(0).GetChild(4).GetComponent<Text>().text = "-";
                // 单价（金额）
                plan.transform.GetChild(0).GetChild(5).GetComponent<Text>().text = "-";
                // 月摊销
                plan.transform.GetChild(0).GetChild(6).GetComponent<Text>().text =
                    bottom.GetChild(1).Find("InputField_2").GetComponent<InputField>().text;
                // 总金额
                plan.transform.GetChild(0).GetChild(7).GetComponent<Text>().text =
                    bottom.GetChild(1).Find("InputField_1").GetComponent<InputField>().text;
            }
            // 开办费
            else if (dropdown_Type.value == 2)
            {
                // 数量
                plan.transform.GetChild(0).GetChild(4).GetComponent<Text>().text = "-";
                // 单价（金额）
                plan.transform.GetChild(0).GetChild(5).GetComponent<Text>().text = "-";
                // 月摊销
                plan.transform.GetChild(0).GetChild(6).GetComponent<Text>().text = "0";
                // 总金额
                plan.transform.GetChild(0).GetChild(7).GetComponent<Text>().text =
                    bottom.GetChild(2).Find("InputField_1").GetComponent<InputField>().text;
            }

            // 其他投资
            else if (dropdown_Type.value == 3)
            {
                // 隐藏一次性装修费用对应UI
                bottom_3_text_2.SetActive(false);
                bottom_3_inputField_2.SetActive(false);

                // 数量
                plan.transform.GetChild(0).GetChild(4).GetComponent<Text>().text = "-";
                // 单价（金额）
                plan.transform.GetChild(0).GetChild(5).GetComponent<Text>().text = "-";

                if (bottom.GetChild(3).Find("InputField_2").GetComponent<InputField>())
                {
                    // 月摊销
                    plan.transform.GetChild(0).GetChild(6).GetComponent<Text>().text =
                        bottom.GetChild(3).Find("InputField_2").GetComponent<InputField>().text;
                }
                // 总金额
                plan.transform.GetChild(0).GetChild(7).GetComponent<Text>().text =
                    bottom.GetChild(3).Find("InputField_1").GetComponent<InputField>().text;
            }
        }

        RefreshTable();

        ClosePanel();
    }

    void ClosePanel()
    {
        addPanel.SetActive(false);
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

#if UNITY_EDITOR
    // 跳步调试用：给投资成本表塞几行模拟数据（行内是纯 Text，直接填）
    public void MockFillRows()
    {
        AddMockCostRow("固定资产", "设备-机器", "生产机器", "1", "50000", "416.67", "50000");
        AddMockCostRow("开办费", "注册登记费", "公司注册费", "-", "-", "0", "2000");
        AddMockCostRow("无形资产", "商标权", "商标注册", "-", "-", "166.67", "20000");
        AddMockCostRow("其他投资", "一次性装修费用", "店面装修", "-", "-", "416.67", "50000");
    }

    private void AddMockCostRow(string type, string category, string name, string qty, string price, string monthly, string total)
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

        plan.transform.GetChild(0).GetChild(1).GetComponent<Text>().text = type;      // 分类
        plan.transform.GetChild(0).GetChild(2).GetComponent<Text>().text = category; // 消费类别
        plan.transform.GetChild(0).GetChild(3).GetComponent<Text>().text = name;     // 消费名称
        plan.transform.GetChild(0).GetChild(4).GetComponent<Text>().text = qty;      // 数量
        plan.transform.GetChild(0).GetChild(5).GetComponent<Text>().text = price;    // 单价金额
        plan.transform.GetChild(0).GetChild(6).GetComponent<Text>().text = monthly;  // 月折旧/摊销
        plan.transform.GetChild(0).GetChild(7).GetComponent<Text>().text = total;    // 总金额
        RefreshTable();
    }
#endif

    void RefreshTable()
    {
        Debug.Log("RefreshTable()");
        table.GetComponent<VerticalLayoutGroup>().enabled = false;
        if (table.childCount > 1)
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
            double investAmount = 0;
            double amortization = 0;
            double fixedAssetsCosts = 0;
            double officeSuppliesCost = 0;
            double startUpCosts = 0;
            double intangibleAssetsCosts = 0;
            double oneTimeDecorationCost = 0;
            double otherInvestmentCosts = 0;

            for (int i = 0; i < table.childCount; i++)
            {
                // 使用【总金额】单元格数据
                string tempInvestAmount = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                if (string.IsNullOrEmpty(tempInvestAmount) == false)
                {
                    investAmount += double.Parse(tempInvestAmount);
                    Debug.Log("RefreshTable() 总金额 investAmount: " + investAmount);
                }

                // 使用【月折旧】单元格数据
                string tempAmortization = table.GetChild(i).GetChild(0).GetChild(6).GetComponent<Text>().text;
                if (!string.IsNullOrEmpty(tempAmortization))
                {
                    amortization += double.Parse(tempAmortization);
                    Debug.Log("RefreshTable() amortization: " + amortization);
                }

                // 判断【分类】单元格
                if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("固定资产"))
                {
                    // 使用【总金额】单元格数据（第7列）
                    string str = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                    fixedAssetsCosts += double.Parse(str);

                    // 判断【消费类别】单元格
                    if (table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Text>().text.Contains("办公"))
                    {
                        // 使用【总金额】单元格数据（第7列）
                        string tempStr = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                        officeSuppliesCost += double.Parse(tempStr);
                    }
                }
                // 判断【分类】单元格
                if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("开办费"))
                {
                    // 使用【总金额】单元格数据
                    string str = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                    startUpCosts += double.Parse(str);
                }
                // 判断【分类】单元格
                if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("无形资产"))
                {
                    // 使用【总金额】单元格数据
                    string str = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                    intangibleAssetsCosts += double.Parse(str);
                }
                // 判断【分类】单元格
                if (table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Text>().text.Contains("其他"))
                {
                    // 使用【总金额】单元格数据
                    string str = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                    otherInvestmentCosts += double.Parse(str);

                    // 判断【消费类别】单元格
                    if (table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Text>().text.Contains("装修"))
                    {
                        // 使用【总金额】单元格数据
                        string tempStr = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Text>().text;
                        oneTimeDecorationCost += double.Parse(str);
                    }
                }
            }

            // 投资总额
            num1Text.text = investAmount.ToString();
            num2Text.text = amortization.ToString();

            if (moudle2)
            {
                // 投资总额
                moudle2.data.totalInvestAmount = investAmount;

                // 总月折旧/摊销额
                moudle2.data.totalAmortizationMonthly = amortization;
                Debug.Log("总月折旧/摊销额 totalAmortizationMonthly: " + moudle2.data.totalAmortizationMonthly);

                // 记录总固定资产费
                moudle2.data.totalFixedAssetsCosts = fixedAssetsCosts;
                // 记录办公用品费
                moudle2.data.officeSuppliesCostMonthly = officeSuppliesCost;

                // 记录总开办费
                moudle2.data.totalStartUpCosts = startUpCosts;

                // 记录总无形资产费
                moudle2.data.totalIntangibleAssetsCosts = intangibleAssetsCosts;
                // 记录总一次性装修费
                moudle2.data.totalOneTimeDecorationCost = oneTimeDecorationCost;

                // 记录总其他投资费
                moudle2.data.totalOtherInvestmentCosts = otherInvestmentCosts;
            }
        }

        Vector2 sizeDelta = table.parent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 50 * (table.childCount + 1);
        table.parent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        table.parent.parent.parent.Find("Slider").gameObject.SetActive(
            table.parent.GetComponent<RectTransform>().sizeDelta.y > table.parent.parent.parent.GetComponent<RectTransform>().sizeDelta.y);
    }
}
