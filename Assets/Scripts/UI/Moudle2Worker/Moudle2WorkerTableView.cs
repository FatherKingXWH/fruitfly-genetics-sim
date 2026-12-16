using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2WorkerTableView : UIView
{
    Moudle2WorkerFinalView moudle2WorkerFinalView = new Moudle2WorkerFinalView();
    public Button nextButton;
    private Action nextAction;
    public Transform table;
    public Button addButton;
    public GameObject worker;
    public Dropdown dropDown_3;
    private string itemString = "北京市;天津市;河北;山西;内蒙古;辽宁;吉林;黑龙江;上海市;江苏;浙江;安徽;福建;江西;山东;河南;湖北;湖南;广东;广西;海南;重庆市;四川;贵州;云南;西藏;陕西;甘肃;青海;宁夏;新疆;台湾;香港;澳门";
    string[] surnames = new string[]
    {
        "赵", "钱", "孙", "李", "周", "吴", "郑", "王",
        "冯", "陈", "褚", "卫", "蒋", "沈", "韩", "杨",
        "朱", "秦", "尤", "许"
    };
    public GameObject tip;

    Moudle2 moudle2;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);

        nextButton.onClick.AddListener(ButtonEvent);
        addButton.onClick.AddListener(AddStaff);
        string[] itemArray = itemString.Split(';');
        foreach (string str in itemArray)
        {
            if (!string.IsNullOrEmpty(str))
                dropDown_3.options.Add(new Dropdown.OptionData(str));
        }

        moudle2 = (Moudle2)Main.MoudleControl.moudle;
        // 如果【促销方式】选择了【人员推销】
        if (moudle2.data.promotionWay.Contains("人员推销"))
        {
            // todo: 初始化

            //【招聘人员】必有一个14w的销售人员
            AddSalesStaff();
        }
    }

    // 发布招聘
    protected virtual void ButtonEvent()
    {
        // 验证
        bool hasEmpty = false;

        if (string.IsNullOrEmpty(inputField_SelfName.text))
        {
            hasEmpty = true;
            nextButton.enabled = false;
            Vector3 temp = inputField_SelfName.transform.position;
            inputField_SelfName.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
            {
                inputField_SelfName.transform.position = temp;
                nextButton.enabled = true;
            });
        }
        if (string.IsNullOrEmpty(inputField_SelfSalary.text))
        {
            hasEmpty = true;
            nextButton.enabled = false;
            Vector3 temp = inputField_SelfSalary.transform.position;
            inputField_SelfSalary.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
            {
                inputField_SelfSalary.transform.position = temp;
                nextButton.enabled = true;
            });
        }

        if(table.childCount < 1)
        {
            hasEmpty = true;
            tip.SetActive(true);
            nextButton.enabled = false;
        }
        else
        {
            for (int i = 0; i < table.childCount; i++)
            {
                // 岗位名未填
                InputField tempInputField = table.GetChild(i).GetChild(0).GetChild(6).GetComponent<InputField>();
                if (string.IsNullOrEmpty(tempInputField.text))
                {
                    hasEmpty = true;
                    nextButton.enabled = false;
                    Vector3 temp = tempInputField.transform.position;
                    tempInputField.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
                    {
                        tempInputField.transform.position = temp;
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

    public InputField inputField_SelfName;
    public InputField inputField_SelfSalary;

    // 用户姓名
    public void OnInputFieldEditDone_SelfName()
    {
        if (string.IsNullOrEmpty(inputField_SelfName.text) == false)
        {
            moudle2.data.selfName = inputField_SelfName.text;
        }
    }
    // 用户年度工资
    public void OnInputFieldEditDone_SelfSalary()
    {
        if (string.IsNullOrEmpty(inputField_SelfSalary.text) == false)
        {
            moudle2.data.selfSalaryYearly = int.Parse(inputField_SelfSalary.text);
        }
    }

    /// <summary>
    /// 添加预置员工
    /// </summary>
    void AddStaff()
    {
        GameObject staff = Instantiate(worker);
        staff.GetComponentInChildren<Button>().onClick.AddListener(delegate
        {
            DestroyImmediate(staff);
            RefreshTable();
        });
        staff.SetActive(true);
        staff.transform.SetParent(table);
        staff.transform.SetLocalPositionZ(0);
        staff.transform.localScale = Vector3.one;
        RefreshTable();
    }

    /// <summary>
    /// 添加销售员工
    /// </summary>
    void AddSalesStaff()
    {
        GameObject staff = Instantiate(worker);
        staff.SetActive(true);
        staff.transform.SetParent(table);
        staff.transform.SetLocalPositionZ(0);
        staff.transform.localScale = Vector3.one;

        // 销售数据
        //staff.transform.GetComponentsInChildren<InputField>()[1].text = "销售";
        // 工资固定
        staff.transform.GetComponentsInChildren<Dropdown>()[6].value = 3;
        staff.transform.GetComponentsInChildren<Dropdown>()[6].interactable = false;
        // 不可删除
        staff.GetComponentInChildren<Button>().interactable = false;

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
            for (int i = 0; i < table.childCount; i++)
            {
                // 序号
                table.GetChild(i).GetChild(0).GetChild(0).GetComponent<Text>().text = (i + 1).ToString();
            }
            nextButton.enabled = true;
        }
        table.GetComponent<VerticalLayoutGroup>().enabled = true;

        Vector2 sizeDelta = table.parent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 62 * (table.childCount + 1);
        table.parent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        table.parent.parent.parent.Find("Slider").gameObject.SetActive(
            table.parent.GetComponent<RectTransform>().sizeDelta.y > table.parent.parent.parent.GetComponent<RectTransform>().sizeDelta.y);

        // 最多限制20人
        if (table.childCount >= 20)
        {
            addButton.interactable = false;
            addButton.GetComponentInChildren<Text>().color = Color.gray;
        }
        // 解除限制
        else
        {
            addButton.interactable = true;
            addButton.GetComponentInChildren<Text>().color = Color.white;
        }
    }

    private List<int> ageMinList = new List<int> { 18, 23, 29, 35, 40 };
    private List<int> ageMaxList = new List<int> { 23, 29, 35, 40, 45 };
    private List<int> fundMinList = new List<int> { 2, 5, 8, 12, 30, 50 };
    private List<int> fundMaxList = new List<int> { 5, 8, 12, 30, 50, 100 };

    public List<Worker> GetTable()
    {
        List<Worker> workers = new List<Worker>();
        //Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        //if (!moudle)
        //{
        //    return workers;
        //}
        double totalStuffPremiumYearly = 0;

        for (int i = 0; i < table.childCount; i++)
        {
            Worker temp = new Worker();
            temp.sex = table.GetChild(i).GetChild(0).GetChild(1).GetComponent<Dropdown>().captionText.text;
            temp.age = table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Dropdown>().captionText.text;
            //Debug.LogWarning($"age:{temp.age}");
            temp.educational = table.GetChild(i).GetChild(0).GetChild(3).GetComponent<Dropdown>().captionText.text;
            temp.province = table.GetChild(i).GetChild(0).GetChild(4).GetComponent<Dropdown>().captionText.text;
            temp.department = table.GetChild(i).GetChild(0).GetChild(5).GetComponent<Dropdown>().captionText.text;
            temp.job = table.GetChild(i).GetChild(0).GetChild(6).GetComponent<InputField>().text;
            temp.level = table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Dropdown>().captionText.text;
            temp.fund = table.GetChild(i).GetChild(0).GetChild(8).GetComponent<Dropdown>().captionText.text;

            temp.realAge = Main.DataManager.random.Next(ageMinList[table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Dropdown>().value],
            ageMaxList[table.GetChild(i).GetChild(0).GetChild(2).GetComponent<Dropdown>().value]);

            // 如果【促销方式】选择了【人员推销】
            if (moudle2.data.promotionWay.Contains("人员推销") && i == 1) // 默认第1个
            {
                // 固定工资14w
                temp.realFundYearly = 140000;
            }
            // 随机工资
            else
            {
                //Debug.Log("DropdownValue: " + table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Dropdown>().value);
                //Debug.Log("fundMin: " + fundMinList[table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Dropdown>().value]);
                //Debug.Log("fundMax: " + fundMaxList[table.GetChild(i).GetChild(0).GetChild(7).GetComponent<Dropdown>().value]);

                int dropValue = table.GetChild(i).GetChild(0).GetChild(8).GetComponent<Dropdown>().value;

                temp.realFundYearly = Main.DataManager.random.Next(fundMinList[dropValue], fundMaxList[dropValue]) * 10000;
            }

            string firstName = surnames[Main.DataManager.random.Next(0, surnames.Length)];
            int num = Main.DataManager.random.Next(0, 2);
            if (num == 0)
            {
                temp.name = firstName + GenerateRandomChineseCharacter();
            }
            else
            {
                temp.name = firstName + GenerateRandomChineseCharacter() + GenerateRandomChineseCharacter();
            }

            // 计算员工保险费
            temp.premiumYearly = moudle2WorkerFinalView.CaculatePremiumYearly(temp.realFundYearly);

            // 累计综合
            totalStuffPremiumYearly += temp.premiumYearly;
            workers.Add(temp);
        }

        // 计算员工平均保险费（月）
        // 修复（反馈第27条）：premiumYearly 本身已是月保险金额，累加后除以员工数即得平均月保险，
        // 原来多除了一个 /12，把月保险误当成年保险再摊到月，导致流动资金里保险金额偏低 12 倍。
        moudle2.data.averageStuffInsuranceMonthly = totalStuffPremiumYearly / table.childCount;

        return workers;
    }

    public string GenerateRandomChineseCharacter()
    {
        int regionCode = Main.DataManager.random.Next(0x4e00, 0x9fa5); // 汉字编码的范围
        return char.ConvertFromUtf32(regionCode);
    }

#if UNITY_EDITOR
    // 跳步调试用：给招聘表塞 N 行模拟员工（随机性别/年龄/学历/省份/部门/职级/公积金，岗位填名字）
    public void MockFillRows(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject staff = Instantiate(worker);
            staff.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                DestroyImmediate(staff);
                RefreshTable();
            });
            staff.SetActive(true);
            staff.transform.SetParent(table);
            staff.transform.SetLocalPositionZ(0);
            staff.transform.localScale = Vector3.one;

            Transform row = staff.transform.GetChild(0);
            row.GetChild(1).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 2);   // 性别
            row.GetChild(2).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 5);   // 年龄
            row.GetChild(3).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 5);   // 学历
            row.GetChild(4).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 33);  // 省份
            row.GetChild(5).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 5);   // 部门
            row.GetChild(6).GetComponent<InputField>().text = "岗位" + (i + 1);                    // 岗位
            row.GetChild(7).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 5);   // 职级
            row.GetChild(8).GetComponent<Dropdown>().value = Main.DataManager.random.Next(0, 6);   // 公积金档
        }
        RefreshTable();

        // 模拟数据也要写回共享 data，否则组织架构图/薪资统计用的还是另一套随机员工
        Moudle2 m = (Moudle2)Main.MoudleControl.moudle;
        if (m != null && m.data != null)
            m.data.workers = GetTable();
    }
#endif
}
