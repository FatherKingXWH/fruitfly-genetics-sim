using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2WorkerItemView : UIView
{
    public Button nextButton;
    private Action nextAction;
    public Transform toggles;
    public Text contentText;
    public GameObject bar;

    // 社会保险条款（idx=3）末尾的保险金额对照表图
    private Image insuranceTableImage;
    // 两种配色：insurance_table_white（白底黑字）/ insurance_table_dark（深底亮字）
    private const string InsuranceTableSpritePath = "UI/InsuranceTable/insurance_table_white";

    // 倒计时相关
    public GameObject text_Countdown;
    public Text text_Countdown_Num;
    // 是否某条款已完成倒计时
    bool[] isOptionCountdownDone = { false, false, false, false };

    private List<string> contentStrList = new List<string>
    {
        "\u3000\u3000劳动合同是劳动者与企业签订的确立劳动关系、明确双方权利和义务的协议。劳动合同对双方都产生约束力，不仅保护劳动者的利益，也保护企业的利益，它是解决劳动争议的法律依据，你绝对不能嫌麻烦或者为了眼前的小利而设法逃避签订劳动合同。\n\u3000\u3000劳动合同的基本内容包括:\n\u3000\u3000工作内容和工作地点\n\u3000\u3000工作时间和休息休假(法定工作时间和年假、病假、事假等)。\n\u3000\u3000劳动保护和劳动条件。\n\u3000\u3000劳动报酬(工资形式、标准工资、奖金、津贴、加班工资等)。\n\u3000\u3000社会保险和福利待遇。\n\u3000\u3000劳动合同的变更、解除、终止、续订。\n\u3000\u3000其他约定条款。\n\u3000\u3000在劳动合同中，用人单位与劳动者除约定上述基本内容外，还可以约定试用期、培训、保守秘密等其他事项。一般来说，各地都有统一的劳动合同文本，有关信息可以从当地人力资源社会保障部门获取。",
        "\u3000\u3000尽管创业初期资金紧张，但是企业仍然要尽量创造良好的工作条件，防止发生工伤事故和职业病，做好危险品和有毒物品的使用和储存工作，改善声、光、气、温、行、居等条件，以保证员工的人身安全并提高他们的工作积极性和工作效率。",
        "\u3000\u3000劳动合同中有关劳动报酬的约定要符合我国有关最低工资标准的规定，并且必须按时以货币形式发放给劳动者本人。有关最低工资标准的规定可以从当地人力资源社会保障部门获得。另外，你还要知道我国法律对于加班工资报酬的规定。\n\u3000\u3000安排劳动者延长工作时间的，应支付不低于劳动者工资150%的工资报酬。\n\u3000\u3000休息日安排劳动者工作又不能安排补休的，应支付不低于劳动者工资200%的工资报酬。\n\u3000\u3000法定休假日安排劳动者工作的，应支付不低于劳动者工资300%的工资报酬。",
        "\u3000\u3000社会保险是通过国家立法强制实行的，由劳动者、企业或社区、国家三方共同筹资，建立保险基金，在劳动者因年老、工伤、疾病、生育、残疾、失业、死亡等原因丧失劳动动能力或暂时失去工作时，给予劳动者本人或供养直系亲属物质帮助的一种社会保障制度。\n\u3000\u3000我国社会保险法规定，国家建立基本养老保险、基本医疗保险、失业保险、工伤保险和生育保险等社会保险制度，用人单位和个人依法缴纳社会保险费，其中前三项保险由单位和职工共同缴费，后两项保险仅由单位缴费，此处出现各社会保险缴纳比例，供教学使用，具体如下：\n\u3000\u3000社会保险缴款的比例如下：\n\u3000\u30001.基本养老保险：单位缴费费率为20%，职工个人缴费费率为8%。个体经济组织的单位缴费费率为12%，从业人员个人缴费费率为8%。\n\u3000\u30002.基本医疗保险：单位缴费费率为8%。职工个人缴费费率为2%。\n\u3000\u30003.失业保险：单位缴费费率为2%。职工个人缴费费率为1%。\n\u3000\u30004.工伤保险：根据行业风险程度，确定单位的基准费率，基准费率控制在0.5%—3%之间，并根据有关情况适时调整。职工本人不缴费。\n\u3000\u30005.生育保险：国家机关、全额拨款事业单位的缴费费率为0.4%;企业的缴费费率为0.8%;其它用人单位的缴费费率可选择0.4%或0.8%。职工本人不缴费。\n\u3000\u3000办理社会保险的具体程序和要求，可向当地人力资源社会保障部门咨询。请你履行企业主的职责，主动去查询有关规定。\n\u3000\u3000保险费计算方式：\n\u3000\u3000(1)养老保险\n\u3000\u3000缴纳基数:所在地区月社会平均工资*60%\n\u3000\u3000例:2024年佳木斯社会平均工资(月)7570元，则缴纳基数为7570*60%=4542元\n\u3000\u3000缴纳数额:\n\u3000\u3000工资<4542，缴纳数额为4542*16%=727\n\u3000\u3000工资>4542，缴纳数额为工资*16%\n\u3000\u3000工资>7570的3 倍，缴纳数额为7570x3x16%=3634\n\u3000\u3000(2)医疗保险\n\u3000\u3000缴纳基数:6334元\n\u3000\u3000缴纳数额:\n\u3000\u3000工资<6334，缴纳数额为6334*7.5%=475\n\u3000\u3000工资>6334，缴纳数额为工资x7.5%\n\u3000\u3000工资>6334的3倍，缴纳数额为6334x3x7.5%=1425\n\u3000\u3000保险费用依据所在地区月社会平均工资计算，因为每个地区员工保险费用有所区别，此实验课程中，为方便计算，我们将根据以上算法，结合各招聘的员工工资，计算保险费用如下："
    };

    int countdown;
    protected override void OnInit(IViewData data)
    {
        Debug.Log("Moudle2WorkerItemView OnInit()");
        
        base.OnInit(data);
        nextButton.onClick.AddListener(ButtonEvent);

        // 初始化
        isOptionCountdownDone = new bool[] { false, false, false, false };

        for (int i = 0; i < toggles.childCount; i++)
        {
            toggles.GetChild(i).GetComponent<Toggle>().onValueChanged.AddListener(RefreshTable);
        }
        contentText.text = contentStrList[0];
        contentText.LateFramePunctuationFormat();

        // 保险金额对照表图：挂在 contentText 父节点（Choices）下，锚底部居中，默认隐藏
        CreateInsuranceTableImage();

        // 默认开始第一条条款的倒计时
        StartCoroutine(Countdown(0));
    }

    // 创建保险金额对照表图（仅运行时生成，不改 prefab）
    private void CreateInsuranceTableImage()
    {
        if (insuranceTableImage != null) return;

        Sprite sp = Resources.Load<Sprite>(InsuranceTableSpritePath);
        if (sp == null)
        {
            Debug.LogWarning("[WorkerItemView] 未找到保险金额对照表图: " + InsuranceTableSpritePath);
            return;
        }

        GameObject go = new GameObject("InsuranceTable", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(contentText.transform.parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 30f);   // 底部留 30px 间距
        // 宽度占内容区 70%，按原图 3.78:1 等比算高（等布局刷新后按实际宽度再算）
        rt.sizeDelta = new Vector2(980f, 980f / 3.78f);

        insuranceTableImage = go.GetComponent<Image>();
        insuranceTableImage.sprite = sp;
        insuranceTableImage.preserveAspect = true;
        insuranceTableImage.raycastTarget = false;

        go.SetActive(false);
    }

    // 显示/隐藏保险金额对照表图（只在社会保险条款 idx==3 显示）
    private void SetInsuranceTableVisible(bool visible)
    {
        if (insuranceTableImage == null) return;
        insuranceTableImage.gameObject.SetActive(visible);
    }



    IEnumerator Countdown(int idx)
    {
        text_Countdown.SetActive(true);
        for (int i = 0; i < toggles.childCount; i++)
        {
            // 倒计时期间，所有选项按钮不可交互
            toggles.GetChild(i).GetComponent<Toggle>().interactable = false;
        }

        // 倒计时期间，【继续】按钮隐藏
        nextButton.gameObject.SetActive(false);

#if UNITY_EDITOR
        // 本地测试减少等待时长
        countdown = 3;
#else
        countdown = 10;
#endif
        text_Countdown_Num.text = countdown.ToString();

        while (countdown > 0)
        {
            yield return new WaitForSeconds(1);
            countdown--;
            text_Countdown_Num.text = countdown.ToString();
        }

        // 倒计时结束
        isOptionCountdownDone[idx] = true;

        text_Countdown.SetActive(false);
        nextButton.gameObject.SetActive(true);

        // 倒计时结束，所有选项按钮可交互
        for (int i = 0; i < toggles.childCount; i++)
        {
            toggles.GetChild(i).GetComponent<Toggle>().interactable = true;
        }

        yield return null;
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

    void RefreshTable(bool doIsOn)
    {
        Debug.Log("Moudle2WorkerItemView RefreshTable()");
        for (int i = 0; i < toggles.childCount; i++)
        {
            if (toggles.GetChild(i).GetComponent<Toggle>().isOn)
            {
                // 条款_3需要滑条
                GetComponentInChildren<ScrollSlider>(true).gameObject.SetActive(i == 3);

                // 保险金额对照表图只在社会保险条款（idx==3）显示
                SetInsuranceTableVisible(i == 3);

                contentText.text = contentStrList[i];
                contentText.LateFramePunctuationFormat();

                // 修复（反馈第27条「工资>6334那行未显示」）：
                // LateFramePunctuationFormat 是异步协程（下一帧才完成标点格式化），
                // 原来在这里立即读 preferredHeight 拿到的是未格式化完整的高度，导致长文本最后一行被裁掉。
                // 改为延迟到标点格式化完成后再自适应高度。
                StartCoroutine(SetContentHeight(i));

                return;
            }
        }
    }

    // 延迟设置内容高度，等 LateFramePunctuationFormat 协程完成
    IEnumerator SetContentHeight(int idx)
    {
        // 等两帧，确保 LateFramePunctuationFormat 的 WaitUntil + PunctuationFormat 执行完
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();

        Vector2 size = contentText.transform.parent.GetComponent<RectTransform>().sizeDelta;
        bool overHeight = contentText.preferredHeight > 650;

        // 社会保险条款（idx==3）末尾多了保险金额对照表图，Choices 高度要额外留出图片空间
        float extraHeight = 0f;
        if (idx == 3 && insuranceTableImage != null)
        {
            // 图片宽度占内容区 70%，按 3.78:1 等比算高，底部留 30px 间距，顶部再留 40px 换行空档
            float contentWidth = ((RectTransform)contentText.transform).rect.width;
            float imgWidth = contentWidth * 0.7f;
            float imgHeight = imgWidth / 3.78f;
            insuranceTableImage.rectTransform.sizeDelta = new Vector2(imgWidth, imgHeight);
            insuranceTableImage.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            extraHeight = imgHeight + 30f + 40f;
        }

        size.y = overHeight ? contentText.preferredHeight + extraHeight : 610 + extraHeight;
        contentText.transform.parent.GetComponent<RectTransform>().sizeDelta = size;
        contentText.transform.parent.SetLocalPositionY(0);
        bar.SetActive(overHeight);
        GetComponentInChildren<ScrollRect>().vertical = overHeight;

        // 如果某条款倒计时没完成过，就开始倒计时
        if (isOptionCountdownDone[idx] == false)
        {
            StartCoroutine(Countdown(idx));
        }
    }
}
