using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2ResultView : UIView
{
    Moudle2 module;

    public Button nextButton;
    private Action nextAction;
    public Transform items;

    public GameObject postscriptPanel;

    public ScrollViewExporter scrollViewExporter;

    // ===== 仅「结果页/总览页」排版参数（单位：UI 像素）。可在 Inspector/AiBridge 里调整，不用重编译 =====
    [Header("结果页排版间隔(px)")]
    public float textTextGap = 22f;     // 文字块 → 文字块
    public float textTableGap = 14f;    // 文字块 → 表格
    public float tableTextGap = 30f;    // 表格 → 下一个文字块
    public float itemGap = 40f;         // 两个章节(Item)之间
    public float topMargin = 20f;
    public float bottomMargin = 80f;
    public float tablePadding = 10f;    // 表格内容上下留白
    public float maxTableHeight = 4000f;
    public float workerOperationColumnWidth = 128f;  // 招聘表最右「操作」列宽度
    public float workerTablePosX = 660f;             // 招聘表 x（用户指定：往右一点，让「序号」列完整）
    public bool enableWorkerHorizontalLock = true;   // 招聘表横向锁（关掉可做负例自检）

    // 招聘表横向锁：结果页固定从「序号」列开始显示，任何情况下都不让最右「操作」列露出来
    private GameObject workerTableClone;
    private ScrollRect lockedWorkerScroll;
    private float lockedWorkerContentX;

    // SetItem 创建的表格克隆，记录创建时的 y（原 prefab 顺序），避免被后续重排打乱
    private readonly List<RectTransform> createdTableClones = new List<RectTransform>();
    private readonly Dictionary<RectTransform, float> cloneOriginalY = new Dictionary<RectTransform, float>();
    private readonly Dictionary<int, List<RectTransform>> cachedBlockOrder = new Dictionary<int, List<RectTransform>>();

    private void Start()
    {
        //// 模拟测试用
        //Main.MoudleControl.SetMoudle<Moudle2>();
        //module = (Moudle2)Main.MoudleControl.moudle;
        //Debug.Log("moudle: " + module);

        //module.data = new Moudle2Data();
        //Debug.Log("moudle.data: " + module.data);

        //// 创业项目名
        //module.data.startupProjectName = "测试创业项目";
        //module.data.companyLegalForm = "个体工商户";
        //module.data.enterpriseType = "贸易公司";
        //module.data.companyAddress = "小区、居民楼、政府机关";
        //module.data.promotionWay = "公共关系";

        //// 风险
        //module.data.riskFactor = "测试风险";
        //module.data.riskResolveSolution = "测试风险解决方案";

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
        //worker_0.name = "张三";
        //worker_0.level = "一级";
        //worker_0.job = "开发";
        //worker_0.realFund = 120000;
        //module.data.workers.Add(worker_0);

        //Worker worker_1 = new Worker();
        //worker_1.name = "李四";
        //worker_1.level = "二级";
        //worker_1.job = "设计";
        //worker_1.realFund = 90000;
        //module.data.workers.Add(worker_1);

        //// 租金
        //module.data.houseRent = 100000;

        //// 促销费
        //module.data.promotionFee = 10000;

        //// 保险费
        //module.data.totalInsuranceMonthly = 3000;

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

        //Main.MoudleControl.SetMoudle<Moudle2>();
        //module = (Moudle2)Main.MoudleControl.moudle;
        //// 准备截图
        //scrollViewExporter = GameObject.Find("ScrollViewExporter").GetComponent<ScrollViewExporter>();

        //scrollViewExporter.PerpaerScorllViews(module);
    }


    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }

        module = (Moudle2)Main.MoudleControl.moudle;

        nextButton.onClick.AddListener(ButtonEvent);
        postscriptPanel.SetActive(false);

        // 准备截图（MainScene 里可能没有 ScrollViewExporter 物体，缺失时跳过，避免 NRE 中断 OnInit）
        GameObject exporterGo = GameObject.Find("ScrollViewExporter");
        if (exporterGo != null)
        {
            scrollViewExporter = exporterGo.GetComponent<ScrollViewExporter>();
            if (scrollViewExporter != null)
                scrollViewExporter.PerpaerScorllViews(module);
        }
        else
        {
            Debug.LogWarning("[ResultView] 场景中未找到 ScrollViewExporter，跳过截图准备（跳步调试时正常）");
        }
    }

    protected virtual void ButtonEvent()
    {
        // 截图还没上传完毕
        if (ScrollViewExporter.isReady == false)
        {
            Debug.LogWarning("截图还没上传完毕");
            return;
        }

        // 上传是异步的：回调里弹提示框，等用户点掉按钮后才执行 nextAction 回首页。
        // 旧代码在这里同步 nextAction?.Invoke() -> EndExam -> ExitAction -> UnloadAll + 回菜单，
        // 抢在上传回调之前把结果页换掉，弹窗根本来不及显示。
        Main.LabReport.SetReportCompleteAction(nextAction);
        Main.LabReport.ShowReportLoading();
        module.PrepareReportData();

        // 不再立即 Hide()：nextAction 里的 ExitAction 会 UnloadAll 销毁结果页。
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    public void SetData(Moudle2Data data)
    {
        items.Find("Item1/Text1").GetComponent<Text>().text = $"创业企业名称：{data.startupProjectName}";

        items.Find("Item2/Text1").GetComponent<Text>().text =
            $"企业法律形态：{data.companyLegalForm}\n企业类型：{data.enterpriseType}";

        items.Find("Item4/Text_Address").GetComponent<Text>().text = $"所选地址：{data.companyAddress}";
        items.Find("Item4/Text_Area").GetComponent<Text>().text = $"占地面积：{data.companyArea}";
        items.Find("Item4/Text_Rent").GetComponent<Text>().text = $"年租金：{data.companyRent}元";
        items.Find("Item4/Text_AddressDetail").GetComponent<Text>().text = $"具体地点：{data.companyAddressDetail}";

        items.Find("Item5/Text1").GetComponent<Text>().text = $"所选促销方式：{data.promotionWay}";

        items.Find("Item7/Text_SelfName").GetComponent<Text>().text = $"个人姓名：{data.selfName}";
        items.Find("Item7/Text_SelfValue").GetComponent<Text>().text = $"个人年度工资：{data.selfSalaryYearly}元";

        //items.Find("Item10/Text1").GetComponent<TextMeshProUGUI>().text =
        //    $"1.突发风险因素：{data.riskFactor}\n2.突发风险的处理方案：{data.riskResolveSolution}";
    }

    public GameObject SetItem(int num, GameObject obj, bool isSetParent = false, int index = -1)
    {
        GameObject temp = Instantiate(obj);
        Transform _parent = FindChild(transform, "Item" + num);
        if (isSetParent == false)
        {
            temp.transform.SetParent(items.Find($"Item{num}"));
        }
        else
        {
            temp.transform.SetParent(FindChild(_parent, "Content"));
        }

        if (index < 0)
        {
            temp.transform.position = items.Find($"Item{num}/ScrollViewPos").position;
        }
        else
        {
            if (isSetParent == false)
            {
                temp.transform.position = FindChild(_parent, "ScrollViewPos" + index).position;
            }
            else
            {
                // 置零z轴，不然看不到
                temp.transform.localPosition = new Vector3(temp.transform.localPosition.x, temp.transform.localPosition.y, 0);
            }
        }
        temp.transform.localScale = Vector3.one;

        // 记录克隆表格的原始 y（= ScrollViewPos 标记位置），后续排版用它还原 prefab 里的阅读顺序
        RectTransform cloneRt = temp.transform as RectTransform;
        if (cloneRt != null)
        {
            createdTableClones.Add(cloneRt);
            if (!cloneOriginalY.ContainsKey(cloneRt)) cloneOriginalY[cloneRt] = cloneRt.anchoredPosition.y;
        }

        foreach (Button button in temp.GetComponentsInChildren<Button>())
        {
            button.interactable = false;
        }
        foreach (InputField input in temp.GetComponentsInChildren<InputField>())
        {
            input.interactable = false;
        }
        foreach (Dropdown dropdown in temp.GetComponentsInChildren<Dropdown>())
        {
            dropdown.interactable = false;
        }
        return temp;
    }

    /// <summary>
    /// 总览页收尾：去掉多余文字/空白表格 → 按「标题 → 表格 → 标题 → 表格」顺序重排 → 隐藏表格自带滚动条。
    /// 只在 ShowResult 之后调用，前面过程页完全不受影响。
    /// </summary>
    public void PostProcessOverview()
    {
        // 去掉"各产品购买并储存原材料和商品费用表"文字，以及它配套的空表格
        // （该 Scroll View 的 Content 运行时为空，只剩一条 600px 的空面板/横向滚动条）
        HideItemChild("Item8/Text3");
        HideItemChild("Item8/Scroll View");

        // 关键：把「标题文字」和「表格」一起按原顺序重新排，标题不会再压在表格上，间隔也不会忽大忽小
        LayoutAdaptive();

        // 最后统一藏掉表格自带的滚动条/滑块；主滚动区的 Slider 不在 items 下，保持用户自己摆的位置
        HideAllTableScrollbars();

        // 所有复位都做完之后，再把招聘表的横向位置锁死，防止任何后续改动把它重新滚到右边
        LockWorkerHorizontal();
    }

    /// <summary>
    /// 招聘表横向锁：克隆体会继承过程页里被横向拖过的滚动位置，
    /// 一旦被滚到右边，「序号」列就被顶出视口、最右「操作」列反而露出来。
    /// 结果页禁用该 ScrollRect，并每帧把 Content 的 x 拉回复位值。
    /// 注意：这里不修改任何尺寸 / 列坐标，只维持左对齐位置。
    /// </summary>
    private void LockWorkerHorizontal()
    {
        if (workerTableClone == null) return;
        ScrollRect sr = workerTableClone.GetComponent<ScrollRect>();
        if (sr == null || sr.content == null) return;
        sr.normalizedPosition = new Vector2(0f, 1f);
        sr.enabled = false;
        lockedWorkerScroll = sr;
        lockedWorkerContentX = sr.content.anchoredPosition.x;
    }

    private void LateUpdate()
    {
        if (!enableWorkerHorizontalLock) return;
        if (lockedWorkerScroll == null || lockedWorkerScroll.content == null) return;
        Vector2 p = lockedWorkerScroll.content.anchoredPosition;
        if (Mathf.Abs(p.x - lockedWorkerContentX) > 0.5f)
        {
            p.x = lockedWorkerContentX;
            lockedWorkerScroll.content.anchoredPosition = p;
        }
    }

    /// <summary>隐藏结果页里所有克隆表格的滚动条与 Slider（只留主滚动区的），并断开引用防止 ScrollRect 每帧重新激活</summary>
    private void HideAllTableScrollbars()
    {
        foreach (ScrollRect sr in items.GetComponentsInChildren<ScrollRect>(true))
        {
            sr.normalizedPosition = new Vector2(0f, 1f);   // 收尾再复位一次，防止重排过程中被带回旧滚动位置
            sr.vertical = false;
            sr.horizontal = false;
            sr.verticalScrollbar = null;
            sr.horizontalScrollbar = null;
            foreach (Scrollbar sb in sr.GetComponentsInChildren<Scrollbar>(true))
            {
                sb.gameObject.SetActive(false);
            }
        }
        // 表格 prefab 自带的 Slider 也是滚动指示条，一并隐藏（主滚动区那个不在 items 下，不动）
        foreach (Slider sld in items.GetComponentsInChildren<Slider>(true))
        {
            sld.gameObject.SetActive(false);
        }
    }

    /// <summary>隐藏 Item 下某个子节点（按路径）</summary>
    public void HideItemChild(string path)
    {
        Transform t = items.Find(path);
        if (t != null) t.gameObject.SetActive(false);
    }

    /// <summary>图3：裁剪定价表的"定价过程"两列，并把三列宽度对齐 Tabel.png（1057 宽，竖线在 161/501）
    /// 静态化：结果页与导出链路（ScrollViewExporter）共用同一套逻辑，避免两处参数漂移。</summary>
    public static void StripPricingProcessColumn(GameObject clone)
    {
        if (clone == null) return;

        Sprite rowSprite = Resources.Load<Sprite>("UI/PriceTable/Tabel");
        const float TABLE_W = 1057f;
        const float COL_IDX_X = -448f;      // 序号列中心（0~161）
        const float COL_IDX_W = 161f;
        const float COL_NAME_X = -197.5f;   // 产品名称列中心（161~501）
        const float COL_NAME_W = 340f;
        const float COL_FINAL_X = 250.5f;   // 产品最终定价列中心（501~1057）
        const float COL_FINAL_W = 556f;

        foreach (Transform t in clone.GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Text_Title_2":        // 表头"定价过程"合并列头
                case "Text_Title_3":        // 表头"竞争参照定价金额"
                case "Text_CostPrice":      // 行-成本加成定价金额
                case "Btn_ShowSelectMonthPanel": // 行-开始定价按钮
                case "InputField":          // 行-竞争参照定价输入框
                    t.gameObject.SetActive(false);
                    break;
                case "Text_Title_0":        // 表头"序号"
                case "Text_0":              // 行-序号
                    SetColumn(t, COL_IDX_X, COL_IDX_W);
                    break;
                case "Text_Title_1":        // 表头"产品名称"
                case "Text_1":              // 行-产品名称
                    SetColumn(t, COL_NAME_X, COL_NAME_W);
                    break;
                case "Text_Title_4":        // 表头"产品最终定价"
                case "Text_FinalPrice":     // 行-最终定价
                    SetColumn(t, COL_FINAL_X, COL_FINAL_W);
                    break;
                case "Title":               // 表头容器
                case "Table":               // 数据行容器
                case "num":                 // 行文字容器
                    RectTransform crt = t as RectTransform;
                    if (crt != null) crt.sizeDelta = new Vector2(TABLE_W, crt.sizeDelta.y);
                    break;
            }
        }

        if (rowSprite == null)
        {
            Debug.LogWarning("[ResultView] 未找到 Tabel.png: Resources/UI/PriceTable/Tabel");
            return;
        }

        // 换每行背景图：表头 Image + 数据行 MainItem(Clone)，都用 Tabel.png（3 列竖线原生对齐 161/501）
        foreach (Image img in clone.GetComponentsInChildren<Image>(true))
        {
            RectTransform bg = img.rectTransform;
            if (bg == null || bg.rect.width < 1200f) continue;   // 只处理整行背景，跳过按钮底/输入框底等碎片图
            string parentName = bg.parent != null ? bg.parent.name : "";
            bool isTitleBg = parentName == "Title";
            bool isRowBg = bg.name == "MainItem(Clone)";
            if (!isTitleBg && !isRowBg) continue;

            img.sprite = rowSprite;
            img.preserveAspect = false;
            img.color = Color.white;

            if (isTitleBg)
                bg.sizeDelta = new Vector2(TABLE_W, 61f);
            else
            {
                bg.sizeDelta = new Vector2(TABLE_W, bg.sizeDelta.y);
                // 数据行 anchor(0,1) pivot(0.5,0.5)：宽 1400→1057 后保持左边缘贴 Table 左边缘
                bg.anchoredPosition = new Vector2(TABLE_W * 0.5f, bg.anchoredPosition.y);
            }
        }
    }

    private static void SetColumn(Transform t, float x, float w)
    {
        RectTransform rt = t as RectTransform;
        if (rt == null) return;
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
        rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
    }

    /// <summary>
    /// 招聘表：删掉最右「操作」列，并把表格整体宽度变短。
    /// 不新建任何东西：Viewport 自带 Mask，缩短 Scroll View 宽度即可把表头 sprite 里的"操作"字
    /// 和行内删除按钮一起裁掉；左边缘保持不动。
    /// </summary>
    public void StripWorkerDeleteColumn(GameObject clone)
    {
        if (clone == null) return;
        workerTableClone = clone;
        foreach (Transform t in clone.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Text_Delete")
                t.gameObject.SetActive(false);
        }

        RectTransform rt = clone.transform as RectTransform;
        if (rt == null) return;
        float cut = workerOperationColumnWidth;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x - cut, rt.sizeDelta.y);
        // x 由用户指定为 660：表格整体往右一点，最左「序号」列不再贴边/被裁。
        // 只改这一处位置，不动列宽、不动 prefab、不动其他表。
        rt.anchoredPosition = new Vector2(workerTablePosX, rt.anchoredPosition.y);
    }

    /// <summary>图5：关闭克隆表格自身的滚动，隐藏其所有滚动条（总览页由主滚动区统一滚动）</summary>
    public void DisableTableScroll(GameObject clone)
    {
        if (clone == null) return;
        ScrollRect sr = clone.GetComponent<ScrollRect>();
        if (sr == null) sr = clone.GetComponentInChildren<ScrollRect>();
        if (sr != null)
        {
            // 克隆会继承过程页里被滚动过的 normalizedPosition（定价表曾停在 0.37），
            // 滚动禁用后内容就卡在半截：上面几行被顶出视口、下面留一大块空白。
            // 先复位到左上角，再禁用滚动。
            sr.normalizedPosition = new Vector2(0f, 1f);
            sr.vertical = false;
            sr.horizontal = false;
        }
        // 不管 ScrollRect 有没有正确引用滚动条，直接把克隆体里所有滚动条隐藏
        foreach (Scrollbar sb in clone.GetComponentsInChildren<Scrollbar>(true))
        {
            sb.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 结果页排版：按 prefab 原有阅读顺序，把「章节标题 / 子标题 / 表格」逐个从上往下排，
    /// 每个表格高度贴合自己的 Content，间隔固定。标题不再被表格压住，章节之间不再忽大忽小。
    /// </summary>
    public void LayoutAdaptive()
    {
        Canvas.ForceUpdateCanvases();

        List<int> itemNums = new List<int>();
        Dictionary<int, List<RectTransform>> blocks = new Dictionary<int, List<RectTransform>>();
        Dictionary<int, float> heights = new Dictionary<int, float>();
        Dictionary<RectTransform, float> blockH = new Dictionary<RectTransform, float>();

        float totalH = topMargin;
        for (int i = 1; i <= 11; i++)
        {
            Transform itemTf = items.Find("Item" + i);
            if (itemTf == null || !itemTf.gameObject.activeSelf) continue;
            List<RectTransform> seq = BuildBlockSequence(i, (RectTransform)itemTf);
            if (seq.Count == 0) continue;
            float h = 0f;
            for (int k = 0; k < seq.Count; k++)
            {
                float bh = BlockHeight(seq[k]);
                blockH[seq[k]] = bh;
                h += bh;
                if (k < seq.Count - 1) h += GapBetween(seq[k], seq[k + 1]);
            }
            itemNums.Add(i);
            blocks[i] = seq;
            heights[i] = h;
            totalH += h;
        }
        if (itemNums.Count == 0) return;
        totalH += itemGap * (itemNums.Count - 1) + bottomMargin;

        RectTransform choicesRt = (RectTransform)items;
        // Choices 顶部锚定(pivot 0,1)，改高度不会挪动顶边；先把总高算准，后面一次性摆到位
        choicesRt.sizeDelta = new Vector2(choicesRt.sizeDelta.x, Mathf.Max(totalH, 800f));
        Canvas.ForceUpdateCanvases();

        float wup = WorldUnitsPerPixel();
        if (wup <= 0f) wup = 1f;
        float cursorY = GetChoicesTopWorldY() - topMargin * wup;

        for (int n = 0; n < itemNums.Count; n++)
        {
            int num = itemNums[n];
            RectTransform item = (RectTransform)items.Find("Item" + num);
            List<RectTransform> seq = blocks[num];

            // 第一个块的顶边正好落在 Item 中心(本地 y=0)，所以 Item 中心 = 内容顶边
            item.position = new Vector3(item.position.x, cursorY, item.position.z);

            float y = 0f;
            for (int k = 0; k < seq.Count; k++)
            {
                RectTransform rt = seq[k];
                float bh = blockH[rt];
                y -= bh * 0.5f;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
                y -= bh * 0.5f;
                if (k < seq.Count - 1) y -= GapBetween(rt, seq[k + 1]);
            }
            cursorY -= heights[num] * wup + itemGap * wup;
        }
        Canvas.ForceUpdateCanvases();
    }

    /// <summary>取 Item 直接子节点作为排版块，按 prefab 原始 y 从高到低排（缓存顺序，调参重排不乱序）</summary>
    private List<RectTransform> BuildBlockSequence(int num, RectTransform item)
    {
        List<RectTransform> cached;
        if (cachedBlockOrder.TryGetValue(num, out cached)) return cached;

        List<RectTransform> list = new List<RectTransform>();
        foreach (RectTransform child in item)
        {
            if (!child.gameObject.activeSelf) continue;
            if (IsScrollViewPosMarker(child)) continue;   // 纯占位标记，不参与排版
            list.Add(child);
        }
        list.Sort((a, b) => OriginalBlockY(b).CompareTo(OriginalBlockY(a)));
        cachedBlockOrder[num] = list;
        return list;
    }

    /// <summary>表格用创建时记录的原始 y（可能被重排过），文字块位置始终没动过</summary>
    private float OriginalBlockY(RectTransform rt)
    {
        float y;
        if (cloneOriginalY.TryGetValue(rt, out y)) return y;
        return rt.anchoredPosition.y;
    }

    private static bool IsTableBlock(RectTransform rt)
    {
        return rt.name.StartsWith("Scroll View");
    }

    /// <summary>块高度；表格按「实际画出来的内容」收短，消除表格内部大片空白</summary>
    private float BlockHeight(RectTransform rt)
    {
        ScrollRect sr = rt.GetComponent<ScrollRect>();
        if (sr != null && sr.content != null)
        {
            float contentH = Mathf.Min(MeasuredContentHeight(sr), PaintedContentHeight(sr));
            if (contentH > 1f)
            {
                // prefab 在内存里可能残留旧字段值(2000)，用代码下限兜住，避免长表被裁切
                float cap = Mathf.Max(maxTableHeight, 4000f);
                float h = Mathf.Clamp(contentH + tablePadding, 60f, cap);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
                return h;
            }
        }
        return Mathf.Max(rt.rect.height, 10f);
    }

    /// <summary>
    /// 表格内容高度：普通 Content 的 rect.height 就是真实高度；
    /// 纵向拉伸锚定的 Content 会虚高（rect.height = 视口高 + sizeDelta.y，组织架构图虚高到 1494，
    /// 真实只有 440），这时取 sizeDelta.y。
    /// 不再用「遍历子节点外包框」：拉伸锚定的子节点会跟着视口变，越测越飘，价格表曾被误判成 50px 只剩表头。
    /// </summary>
    private static float MeasuredContentHeight(ScrollRect sr)
    {
        RectTransform content = sr != null ? sr.content : null;
        if (content == null) return 0f;
        float rectH = content.rect.height;
        float sdY = content.sizeDelta.y;
        if (sdY > 1f && rectH > sdY + 1f) return sdY;
        return rectH;
    }

    /// <summary>
    /// 量 Content 里「真正画出来的」Graphics 的纵向外包框。
    /// 有些表（如产品定价表）Content 是固定 605 高，删掉两列后内容只剩 200 高，
    /// 只看 rect.height 会在表格底部留一大块空白；取外包框即可把空白收掉。
    /// 撑满整个 Content 的背景图要跳过，否则又量回虚高。
    /// </summary>
    private static float PaintedContentHeight(ScrollRect sr)
    {
        RectTransform content = sr != null ? sr.content : null;
        if (content == null) return float.MaxValue;
        float rectH = content.rect.height;
        float top = float.MinValue, bottom = float.MaxValue;
        Vector3[] c = new Vector3[4];
        foreach (Graphic g in content.GetComponentsInChildren<Graphic>(true))
        {
            if (!g.gameObject.activeInHierarchy) continue;
            RectTransform rt = g.rectTransform;
            if (rt == content) continue;
            if (rectH > 1f && rt.rect.height >= rectH * 0.85f) continue;  // 跳过整块背景
            rt.GetWorldCorners(c);
            for (int k = 0; k < 4; k++)
            {
                float ly = content.InverseTransformPoint(c[k]).y;
                if (ly > top) top = ly;
                if (ly < bottom) bottom = ly;
            }
        }
        if (top == float.MinValue) return float.MaxValue;
        return Mathf.Max(top - bottom, 60f);
    }

    private float GapBetween(RectTransform a, RectTransform b)
    {
        bool at = IsTableBlock(a), bt = IsTableBlock(b);
        if (!at && !bt) return textTextGap;
        if (!at && bt) return textTableGap;
        return tableTextGap;
    }

    /// <summary>标记当前加载的排版版本，用于确认脚本确实编译进去了</summary>
    public string LayoutVersion() { return "v6-resetScroll"; }

    /// <summary>自动回归用：把结果页所有标题/表格的屏幕矩形导出成 JSON</summary>
    public void DumpLayout()
    {
        try { DumpLayoutInner(); }
        catch (Exception e) { Debug.LogError("[ResultView] DumpLayout failed: " + e); }
    }

    private void DumpLayoutInner()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null ? canvas.worldCamera : null;
        StringBuilder sb = new StringBuilder();
        sb.Append("{\"blocks\":[");
        bool first = true;
        for (int i = 1; i <= 11; i++)
        {
            Transform itemTf = items.Find("Item" + i);
            if (itemTf == null || !itemTf.gameObject.activeSelf) continue;
            foreach (RectTransform child in itemTf)
            {
                if (!child.gameObject.activeInHierarchy) continue;
                if (IsScrollViewPosMarker(child)) continue;
                Vector3[] c = new Vector3[4];
                child.GetWorldCorners(c);
                Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
                Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
                Text tx = child.GetComponent<Text>();
                ScrollRect sr = child.GetComponent<ScrollRect>();
                float contentH = (sr != null && sr.content != null) ? sr.content.rect.height : 0f;
                float usedH = (sr != null && sr.content != null)
                    ? Mathf.Min(MeasuredContentHeight(sr), PaintedContentHeight(sr)) : 0f;
                float sdY = (sr != null && sr.content != null) ? sr.content.sizeDelta.y : 0f;
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"item\":").Append(i)
                  .Append(",\"name\":").Append(JStr(child.name))
                  .Append(",\"kind\":").Append(JStr(sr != null ? "table" : (tx != null ? "text" : "other")))
                  .Append(",\"text\":").Append(JStr(tx != null ? tx.text : ""))
                  .Append(",\"x0\":").Append(Mathf.RoundToInt(bl.x))
                  .Append(",\"y0\":").Append(Mathf.RoundToInt(bl.y))
                  .Append(",\"x1\":").Append(Mathf.RoundToInt(tr.x))
                  .Append(",\"y1\":").Append(Mathf.RoundToInt(tr.y))
                  .Append(",\"contentH\":").Append(Mathf.RoundToInt(contentH))
                  .Append(",\"usedH\":").Append(Mathf.RoundToInt(usedH))
                  .Append(",\"sdY\":").Append(Mathf.RoundToInt(sdY))
                  .Append(",\"h\":").Append(Mathf.RoundToInt(child.rect.height))
                  .Append('}');
            }
        }
        sb.Append("]}");
        string outPath = System.IO.Path.Combine(Application.dataPath, "../Temp/result_layout.json");
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log("[ResultView] DumpLayout -> " + outPath);
    }

    private static string JStr(string s)
    {
        if (string.IsNullOrEmpty(s)) return "\"\"";
        return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "|").Replace("\r", "") + "\"";
    }

    private static bool IsScrollViewPosMarker(Transform t)
    {
        return t.name.StartsWith("ScrollViewPos");
    }

    private float GetChoicesTopWorldY()
    {
        RectTransform choicesRt = (RectTransform)items;
        Vector3[] c = new Vector3[4];
        choicesRt.GetWorldCorners(c);
        return c[1].y;
    }

    /// <summary>像素 -> 世界单位换算系数（Choices 世界高度 / 像素高度）</summary>
    private float WorldUnitsPerPixel()
    {
        RectTransform choicesRt = (RectTransform)items;
        Vector3[] c = new Vector3[4];
        choicesRt.GetWorldCorners(c);
        float worldH = Mathf.Abs(c[0].y - c[1].y);
        float pixelH = choicesRt.rect.height;
        if (pixelH <= 0f) return 1f;
        return worldH / pixelH;
    }

    Transform FindChild(Transform tf, string name)
    {
        foreach (var temp in tf.GetComponentsInChildren<Transform>(true))
        {
            if (temp.name == name)
            {
                return temp;
            }
        }
        return null;
    }

    // 补充说明
    public Button confirmPostscriptBtn;
    public InputField postscriptInputField;
    public void OnPostscriptBtnClick()
    {
        if (string.IsNullOrEmpty(postscriptInputField.text))
        {
            confirmPostscriptBtn.interactable = false;
        }
        else
        {
            confirmPostscriptBtn.interactable = true;
        }
        postscriptPanel.SetActive(true);
    }

    public Text postscriptText;
    public void OnPostscriptInputFieldEditDone()
    {
        if (string.IsNullOrEmpty(postscriptInputField.text))
        {
            confirmPostscriptBtn.interactable = false;
        }
        else
        {
            confirmPostscriptBtn.interactable = true;

            // 显示
            postscriptText.text = postscriptInputField.text;
            // 记录补充说明，用于上传
            module.data.postscript = postscriptInputField.text;
        }
    }

    public void OnConfirmPostscriptBtnClick()
    {
        // 关闭弹窗
        postscriptPanel.SetActive(false);
    }

    //public void MockUploadReport()
    //{
    //    // 上传实验报告内容
    //    StringBuilder reportStr = new StringBuilder();
    //    reportStr.Append("一、创业项目选择");
    //    reportStr.Append($"\n创业项目名：{module.data.startupProjectName}");

    //    reportStr.Append("\n");
    //    reportStr.Append("\n二、成立企业");
    //    reportStr.Append($"\n企业法律形态：{module.data.companyLegalForm}");
    //    reportStr.Append($"\n企业类型：{module.data.enterpriseType}");

    //    reportStr.Append("\n");
    //    reportStr.Append("\n三、产品或服务");
    //    // 标题行 序号 产品或服务名称
    //    reportStr.Append("\n" + "序号" + "      " + "产品或服务名称");
    //    for (int i = 0; i < module.data.productsList.Count; i++)
    //    {
    //        reportStr.Append("\n");
    //        reportStr.Append("  " + (i + 1) + "                  " + module.data.productsList[i]);
    //    }
    //    reportStr.Append("\n" + "产品或服务名称列表，截图链接：" + Moudle2Data.tableImgUrlsArr[0]);

    //    reportStr.Append("\n");
    //    reportStr.Append("\n四、地点");
    //    reportStr.Append($"\n具体选择地址：{module.data.companyAddress}");

    //    reportStr.Append("\n");
    //    reportStr.Append("\n五、促销");
    //    reportStr.Append($"\n选择合适的促销方式：{module.data.promotionWay}");

    //    reportStr.Append("\n");
    //    reportStr.Append("\n六、预测销售量");
    //    // 各产品月销量
    //    for (int monthIdx = 0; monthIdx < 12; monthIdx++)
    //    {
    //        string salesAmountLine = "\n" + (monthIdx + 1) + "月销售量";
    //        for (int productIdx = 0; productIdx < module.data.productsList.Count; productIdx++)
    //        {
    //            // 10、11、12月的三行, 第一个间距小一点
    //            if ((monthIdx == 9 || monthIdx == 10 || monthIdx == 11) && productIdx == 0)
    //            {
    //                salesAmountLine += "                ";
    //            }
    //            else
    //            {
    //                salesAmountLine += "                  ";
    //            }
    //            salesAmountLine += module.data.monthlySalesVolumeDic[productIdx][monthIdx];
    //        }
    //        reportStr.Append(salesAmountLine);
    //    }
    //    reportStr.Append("\n" + "预测销售量表，截图链接：" + Moudle2Data.tableImgUrlsArr[1]);

    //    reportStr.Append("\n");
    //    reportStr.Append("\n七、人员信息");
    //    for (int i = 0; i < module.data.workers.Count; i++)
    //    {
    //        Debug.Log("data.workers[i].level:" + module.data.workers[i].level);
    //        Debug.Log("data.workers[i].job:" + module.data.workers[i].job);
    //        Debug.Log("data.workers[i].realFund:" + module.data.workers[i].realFundYearly);

    //        string line = "\n姓名：" + module.data.workers[i].name + "；层级：" + module.data.workers[i].level
    //            + "；岗位：" + module.data.workers[i].job
    //            + "；年薪：" + module.data.workers[i].realFundYearly;
    //        reportStr.Append(line);
    //    }
    //    reportStr.Append("\n" + "人员信息表，截图链接：" + Moudle2Data.tableImgUrlsArr[2]);

    //    reportStr.Append("\n");
    //    reportStr.Append("\n八、投资成本");
    //    reportStr.Append("\n" + "投资成本表，截图链接：" + Moudle2Data.tableImgUrlsArr[3]);

    //    reportStr.Append("\n");
    //    reportStr.Append("\n九、制定利润计划");
    //    reportStr.Append($"\n1.投资总额: {module.data.totalInvestAmount}");
    //    reportStr.Append($"\n2.预测销售收入: {module.data.}");
    //    reportStr.Append($"\n3.需要预留的流动资金: {module.data.totalWorkingCapital}");
    //    reportStr.Append($"\n4.月需求资金: {module.data.workingCapitalMonthly}");
    //    reportStr.Append($"\n5.商品售价: {module.data.workingCapitalMonthly}");
    //    reportStr.Append("\n" + "指定销售价格，截图链接：" + Moudle2Data.tableImgUrlsArr[4]);
    //    reportStr.Append("\n" + "预测销售收入，截图链接：" + Moudle2Data.tableImgUrlsArr[5]);
    //    reportStr.Append("\n" + "销售与成本计划表，截图链接：" + Moudle2Data.tableImgUrlsArr[6]);
    //    reportStr.Append("\n" + "现金流量表，截图链接：" + Moudle2Data.tableImgUrlsArr[7]);

    //    reportStr.Append("\n");
    //    reportStr.Append("\n十、随机商业风险");
    //    reportStr.Append($"\n1.突发风险因素：{module.data.riskFactor}");
    //    reportStr.Append($"\n2.突发风险的处理方案：{module.data.riskResolveSolution}");

    //    reportStr.Append("\n");
    //    reportStr.Append("\n十一、项目补充说明");
    //    reportStr.Append(module.data.postscript);

    //    Main.LabReport.SetScore(1, reportStr.ToString());
    //}
}
