using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using WisdomTree.Common.Function;
using WisdomTree.Xuxiaohao.Function;
using Random = UnityEngine.Random;

public class Moudle2 : MoudleBase
{
    public List<string> Action2List = new List<string> { "贸易企业", "服务企业", "农林牧渔", "制造企业" };
    List<string> enterpriseTypeList = new List<string> { "个体工商户", "个人独资企业", "合伙企业", "有限责任公司" };
    public Moudle2Data data = new Moudle2Data();
    private int specialIndex = 0;

    // ===== 调试开关：模拟数据注入 =====
    // false（默认）= 正常流程：不注入任何模拟数据，所有文字/表格都由用户实际操作产生。
    // true        = 跳步调试：编辑器里自动预填模拟招聘数据、总览文字字段，并预创建各表格 View。
    // 代码全部保留，只是由这个开关决定是否执行；要开就把 Inspector 里 useMockData 勾上再 Play。

    [Header("调试：模拟数据注入（正常流程保持关闭）")]
    public bool useMockData = false;  // 正常流程：不注入任何模拟数据
    //public bool useMockData = true;  // 跳步调试

    // 供其他 View 在 #if UNITY_EDITOR 里判断，Start 时由 useMockData 同步
    public static bool UseMockData = false;

    // ===== 调试：跳步起始 index（仅编辑器生效，打包恒 0）=====
    // 从 MoudleBase.StartLab 挪到这里：Module1 不再被任何跳步值影响。
    // 常用值：28 定义产品 / 30 招聘 / 45 组织架构图 / 41 员工权益 / 56 销售计划 / 64 商业风险。
    // 注意 StartLab 先执行 [0]，第一次「下一步」才走到 [index+1]，所以填目标位的前一位。
    [Header("调试：跳步起始 index（仅编辑器，打包恒 0）")]
    public int debugStartIndex = 0;
    //public int debugStartIndex = 50; // 最后
    //public int debugStartIndex = 64; // 最后

    protected override int DebugStartIndex
    {
        get
        {
#if UNITY_EDITOR
            return debugStartIndex;
#else
            return 0;
#endif
        }
    }

    protected override void Start()
    {
        Debug.Log("Module 2 Start");
        Main.UI.GetView<TopButtonView>().SetExitAction(ExitAction);

        //创业项目选择
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action1));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action2));
        //成立企业
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action3));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action4));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action5));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action6));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action7));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action8));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action9));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action10));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action11));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action12));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action13));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action14));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action15));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action16));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action17));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action18));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action19));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action20));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action21));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action22));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action23));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action24));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action25));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action26));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action27));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action28));
        //产品或服务
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action29));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action30));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action31));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action32));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action33));
        //促销
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action34));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action35));
        //预测销售量
        //actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action36));
        //actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action37));
        //actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action38));
        //actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action39));
        //招聘
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action40));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action41));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action42));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action43));
        //actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action44));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action45));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), AfterAction45));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action46));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action47));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action48));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action49));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action50));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action51));
        //预测启动资金
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action52));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action53));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action54));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action55));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action56));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action57));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action58));
        //制定利润计划
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action59));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action60));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action61));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action62));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action63));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action64));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action65));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action66));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action67));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action68));
        //随机商业风险
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action69));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action70));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action71));

        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), ShowResult));

#if UNITY_EDITOR
        // 统一调试开关：关（默认）= 正常流程零注入；开 = 跳步调试用的全套模拟数据。
        UseMockData = useMockData;
        if (UseMockData)
        {
            // 无论 index 跳到哪一步，workers 为空则预填模拟数据，
            // 保险表/最终表/组织架构图等依赖 workers 的页面都能直接出数据。
            // 注意：必须在 base.Start() 之前填，跳步的 Action 是同步执行的。
            if (data.workers == null || data.workers.Count == 0)
            {
                // true=压力数据(24人/看横向溢出)，false=随机模拟数据
                const bool useStress = false;
                data.workers = useStress ? BuildStressWorkers() : BuildMockWorkers();
                Debug.LogWarning("[Moudle2] 已预填模拟招聘数据 " + data.workers.Count + " 人（模拟数据开关已打开）");
            }

            // 预填总览页（ShowResult）需要的所有 data 字段
            MockFillOverviewData();

            // 预创建 + 填充总览页 SetItem 要克隆的各表格 View
            // （跳步跳过中间步骤后 GetView<XXX>() 会返回 null，否则 SetItem 会 NRE）
            PreloadOverviewTableViews();
        }
#endif

        base.Start();
    }

#if UNITY_EDITOR
    // 预创建并填充总览页需要克隆的表格 View（创建后 Hide，供 ShowResult.SetItem 克隆）
    private void PreloadOverviewTableViews()
    {
        // 产品或服务名称列表（手动 MockFill）
        var sellPlan = Main.UI.ShowOrLoadView<Moudle2SellPlanView>();
        sellPlan.MockFillRows(3);
        Main.UI.HideView<Moudle2SellPlanView>(true);

        // 招聘人员信息（手动 MockFill）
        var workerTable = Main.UI.ShowOrLoadView<Moudle2WorkerTableView>();
        workerTable.MockFillRows(5);
        Main.UI.HideView<Moudle2WorkerTableView>(true);

        // 组织架构图（SetWorkers 自动生成）
        var arch = Main.UI.ShowOrLoadView<Moudle2WorkerArchitectureView>();
        arch.SetWorkers(data.workers);
        Main.UI.HideView<Moudle2WorkerArchitectureView>(true);

        // 投资成本表（手动 MockFill）
        var costTable = Main.UI.ShowOrLoadView<Moudle2CostTableView>();
        costTable.MockFillRows();
        Main.UI.HideView<Moudle2CostTableView>(true);

        // 流动资金表（OnInit 自动 AddFixedCost）
        Main.UI.ShowOrLoadView<Moudle2CostTableView1>();
        Main.UI.HideView<Moudle2CostTableView1>(true);

        // 产品定价表 / 月销量 / 销售成本 / 现金流（OnInit 自动从 data 生成）
        var priceTable = Main.UI.ShowOrLoadView<Moudle2SetPriceTableView>();
        priceTable.MockFillFinalPrices();   // 跳步时没人点「开始定价」，默认全是「待定」
        Main.UI.HideView<Moudle2SetPriceTableView>(true);
        Main.UI.ShowOrLoadView<Moudle2EarnTableView>();
        Main.UI.HideView<Moudle2EarnTableView>(true);
        var earn1 = Main.UI.ShowOrLoadView<Moudle2EarnTableView1>();
        // 注意：不再调用 MockRefreshTable —— 它会用一套错位的硬编码值覆盖 SetTable 的正确计算结果。
        // 汇总表（结果页显示的那张）现在由 OnInit 里的 FillSummaryTable 从 SetTable 结果同步，无需兜底。
        Main.UI.HideView<Moudle2EarnTableView1>(true);
        Main.UI.ShowOrLoadView<Moudle2EarnTableView2>();
        Main.UI.HideView<Moudle2EarnTableView2>(true);
    }
#endif

#if UNITY_EDITOR
    // 预填总览页需要的 data 文字字段（企业名/法律形态/地址/姓名等）
    private void MockFillOverviewData()
    {
        data.startupProjectName = "测试创业公司";
        data.companyLegalForm = "个体工商户";
        data.enterpriseType = "贸易企业";
        data.companyAddress = "写字楼、大型购物商场、市中心、商业中心";
        data.companyArea = "100~200平";
        data.companyAddressDetail = "市中心商业区";
        data.promotionWay = "广告";
        data.selfName = "测试经理";
        data.selfSalaryYearly = 120000;
        data.riskFactor = "资金链紧张";
        data.riskResolveSolution = "催收应收账款、申请贷款";

        // ===== 流程计算结果 =====
        // 跳步跳过了 Action2~69，这些值本来由中间步骤算出来。这里在
        // PreloadOverviewTableViews() 之前一次性给全，各表 OnInit 就能直接读到非零数据。
        for (int m = 0; m < 12; m++)
        {
            data.eachProductSalesIncomeMonthlyArr[m] = 1400;
            data.totalSalesIncomeMonthlyArr[m] = 1400;
            data.netSalesIncomeMonthlyArr[m] = 1400;
            data.vATMonthlyArr[m] = 0;      // 季销售额不超 10 万，增值税为 0
            data.surTaxMonthlyArr[m] = 0;
        }
        data.vAT = 16800;
        data.enterpriseIncomeTax = 840;
        data.workingCapitalMonthly = 12000;
        data.totalWorkingCapital = 36000;
        data.totalStartMoney = 50000;
        data.totalInvestAmount = 50000;
        data.totalFixedAssetsCosts = 30000;
        data.totalIntangibleAssetsCosts = 10000;
        data.totalOtherInvestmentCosts = 5000;
        data.averageStuffInsuranceMonthly = 1200;
    }
#endif

#if UNITY_EDITOR
    // 模拟招聘数据（调试跳步用）
    // 每次进入随机生成一套，方便反复 Play 测不同布局情况；
    // Console 会打印 seed，要复现某一套就调 BuildMockWorkers(seed)。
    public static List<Worker> BuildMockWorkers()
    {
        return BuildMockWorkers(UnityEngine.Random.Range(1000, 9999));
    }

    public static List<Worker> BuildMockWorkers(int seed)
    {
        System.Random rnd = new System.Random(seed);

        string[] levelNames = { "一级", "二级", "三级", "四级", "五级" };
        string[] deptPool = { "销售部", "市场部", "生产部", "研发部", "财务部" };
        string[] sexPool = { "男", "女" };
        string[] eduPool = { "大专", "本科", "硕士" };
        string[] provPool = { "湖北", "湖南", "广东", "河南", "江苏", "四川" };
        string[] fundPool = { "3万-5万", "5万-8万", "8万-12万" };
        int[] premiumPool = { 1202, 1566, 2350, 5059 };

        // 1. 先决定哪几层有人：一级必有人；二~五级各 70%；整体至少 3 层有人
        bool[] hasRow = new bool[5];
        hasRow[0] = true;
        int rowCount = 1;
        for (int i = 1; i < 5; i++)
        {
            hasRow[i] = rnd.NextDouble() < 0.7;
            if (hasRow[i]) rowCount++;
        }
        while (rowCount < 3)
        {
            int i = rnd.Next(1, 5);
            if (!hasRow[i]) { hasRow[i] = true; rowCount++; }
        }

        // 2. 逐层生成：每层 1~3 个不同部门（各层部门不重复），每组 1~4 人，每层最多 7 人
        var list = new List<Worker>();
        var sb = new System.Text.StringBuilder();
        sb.Append("[模拟数据] seed=").Append(seed).Append(" | ");
        int seq = 0;

        for (int lv = 0; lv < 5; lv++)
        {
            string level = levelNames[lv];
            if (!hasRow[lv])
            {
                sb.Append(level).Append(":空 | ");
                continue;
            }

            // 一级是根节点：1 个部门 1 个人
            int deptCount = (lv == 0) ? 1 : rnd.Next(1, 4);
            List<string> pool = new List<string>(deptPool);
            List<string> parts = new List<string>();
            int rowTotal = 0;

            for (int d = 0; d < deptCount; d++)
            {
                int pick = rnd.Next(pool.Count);
                string dept = pool[pick];
                pool.RemoveAt(pick);

                int maxCount = Mathf.Min(4, 7 - rowTotal);   // 每层宽度上限，避免一行挤爆
                if (maxCount <= 0) break;
                int count = (lv == 0) ? 1 : rnd.Next(1, maxCount + 1);
                rowTotal += count;

                for (int i = 1; i <= count; i++)
                {
                    seq++;
                    list.Add(new Worker
                    {
                        name = "员工" + dept.TrimEnd('部') + seq,
                        sex = sexPool[rnd.Next(sexPool.Length)],
                        age = "23岁-28岁",
                        educational = eduPool[rnd.Next(eduPool.Length)],
                        province = provPool[rnd.Next(provPool.Length)],
                        department = dept,
                        job = dept + "专员" + i,
                        level = level,
                        fund = fundPool[rnd.Next(fundPool.Length)],
                        realFundYearly = 60000,
                        realAge = 25,
                        premiumYearly = premiumPool[rnd.Next(premiumPool.Length)],
                    });
                }
                parts.Add(dept + "×" + count);
            }

            sb.Append(level).Append(": ").Append(string.Join("、", parts.ToArray())).Append(" | ");
        }

        Debug.LogWarning(sb.ToString());
        return list;
    }

    // 压力测试数据（固定 24 人）：二级一行 12 人（≈2000px 宽，远超视口），
    // 专门验证横向溢出：Content 宽度自适应、底部滑条滚动、超宽行上的分配横线是否依然对齐
    public static List<Worker> BuildStressWorkers()
    {
        var list = new List<Worker>();
        int seq = 0;
        void Add(string dept, string level, int count)
        {
            for (int i = 1; i <= count; i++)
            {
                seq++;
                list.Add(new Worker
                {
                    name = "员工" + dept.TrimEnd('部') + seq,
                    sex = seq % 2 == 0 ? "男" : "女",
                    age = "23岁-28岁",
                    educational = "本科",
                    province = "湖北",
                    department = dept,
                    job = dept + "专员" + i,
                    level = level,
                    fund = "5万-8万",
                    realFundYearly = 60000,
                    realAge = 25,
                    premiumYearly = 1202,
                });
            }
        }
        Add("销售部", "一级", 1);
        Add("市场部", "二级", 5);
        Add("生产部", "二级", 4);
        Add("研发部", "二级", 3);    // 二级一行 12 人，最宽行
        Add("财务部", "三级", 2);
        Add("销售部", "三级", 2);
        Add("生产部", "四级", 3);
        Add("研发部", "四级", 2);
        Add("市场部", "五级", 2);
        Debug.LogWarning($"[压力数据] 共 {list.Count} 人 | 最宽行=二级 12 人，预期 Content 宽 ≈ 2000px");
        return list;
    }
#endif

    void ExitAction()
    {
        SceneManager.LoadScene(0);
        Main.UI.UnloadAll();
        Main.UI.ShowOrLoadView<TopButtonView>(ViewLevel.POP);
        Main.UI.ShowOrLoadView<MenuView>();
        Main.MoudleControl.Clear();
    }

    protected override void EndExam()
    {
        base.EndExam();
        ExitAction();
    }

    private List<Transform> characterList = new List<Transform>();

    void DoDialog(List<DialogData> dialogList, Action nextAction, bool firstShowPaper = false)
    {
        specialIndex = 0;
        Main.UI.ShowOrLoadView<DialogView>().SetDialog(dialogList[specialIndex]);
        Transform speaker = characterList.Find(GetCharacter);

        bool GetCharacter(Transform tf)
        {
            return tf.name == dialogList[specialIndex].Speakname;
        }

        if (speaker)
            speaker.GetComponent<Animator>().SetBool("talk", true);

        if (firstShowPaper)
        {
            Main.UI.GetView<DialogView>().SetAction(delegate
            {
                Main.UI.HideView<DialogView>();
                Main.UI.ShowOrLoadView<Moudle2WorkerPaperView>().SetAction("", delegate
                {
                    Main.UI.ShowOrLoadView<DialogView>().SetDialog(dialogList[specialIndex]);
                    speaker = characterList.Find(GetCharacter);

                    if (speaker)
                        speaker.GetComponent<Animator>().SetBool("talk", true);
                });
            });
        }
        else
        {
            Main.UI.GetView<DialogView>().SetAction(delegate
            {
                if (speaker)
                    speaker.GetComponent<Animator>().SetBool("talk", false);

                specialIndex++;

                if (specialIndex >= dialogList.Count)
                {
                    Main.UI.HideView<DialogView>();
                    nextAction?.Invoke();
                }
                else
                {
                    Main.UI.GetView<DialogView>().SetDialog(dialogList[specialIndex]);
                    speaker = characterList.Find(GetCharacter);
                    if (speaker)
                        speaker.GetComponent<Animator>().SetBool("talk", true);
                }
            });
        }

        Main.UI.GetView<DialogView>().SetAudioEndAction(delegate
        {
            if (speaker)
                speaker.GetComponent<Animator>().SetBool("talk", false);
        });
    }

    #region 创业项目选择

    void Action1(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2BackGroundView>(ViewLevel.BOTTOM);
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetAction(nextAction);
        Main.UI.GetView<Moudle2StartView>().SetContent("创业项目选择");
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_0");
    }

    void Action2(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2View1>().SetAction(Action2ButtonEvent);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2View1");
    }

    void Action2ButtonEvent()
    {
        // 企业类型
        //data.enterpriseType = Action2List[Main.UI.GetView<Moudle2View1>().GetChooseNum()];
        NextAction();
    }

    #endregion

    #region 成立企业

    void Action3(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetAction(nextAction);
        Main.UI.GetView<Moudle2StartView>().SetContent("成立企业");
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2View2");
    }

    void Action4(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2View2>().SetAction(Action4ButtonEvent);
    }

    List<string> Action4List = new List<string>
    {
        "个体工商户",
        "个人独资企业",
        "合伙企业",
        "有限责任公司"
    };

    void Action4ButtonEvent()
    {
        data.companyLegalForm = Action4List[Main.UI.GetView<Moudle2View2>().GetChooseNum()];
        Debug.Log("companyLegalForm: " + data.companyLegalForm);
        Main.UI.ShowOrLoadView<Moudle2Action4TipView>(ViewLevel.TOP).SetText(data.companyLegalForm);
        Main.UI.GetView<Moudle2Action4TipView>().SetAction(delegate
         {
             Main.UI.HideView<Moudle2View2>();
             Main.UI.HideView<Moudle2Action4TipView>();
             NextAction();
         });
    }

    void Action5(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetAction(nextAction);
        //Main.AudioControl.PlayAudio("成立企业1", Main.RobotStopTalk);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_0", Main.RobotStopTalk);
    }

    void Action6(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action1View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action1View", Main.RobotStopTalk);
    }

    void Action7(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action2View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action2View", Main.RobotStopTalk);
    }

    void Action8(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action3View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action3View", Main.RobotStopTalk);
    }

    void Action9(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action4View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action4View", Main.RobotStopTalk);
    }

    void Action10(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action5View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action5View", Main.RobotStopTalk);
    }

    void Action11(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action6View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action6View", Main.RobotStopTalk);
    }

    void Action12(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action7View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action7View", Main.RobotStopTalk);
    }

    void Action13(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action8View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action8View", Main.RobotStopTalk);
    }

    void Action14(Action nextAction)
    {
        Main.UI.ShowOrLoadView<TaskView>(ViewLevel.TOP);
        Main.UI.ShowOrLoadView<Moudle2Task1View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Task1View", Main.RobotStopTalk);
    }

    void Action15(Action nextAction)
    {
        Main.UI.GetView<TaskView>().DoNext();
        Main.UI.ShowOrLoadView<Moudle2Task2View>().SetAction(nextAction);
        Main.UI.ShowOrLoadView<Moudle2Talk2View>(ViewLevel.POP).SetContent("\u3000\u3000企业完成名称预先核准后，即可正式提交工商注册登记材料。所需材料包括经营场所证明相关文件，比如房屋房照、租房协议、经营者身份证件复印件等。提交材料时，需按照要求填写申请表格，确保信息真实、完整、准确。");

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk2View_0", Main.RobotStopTalk);

        Main.UI.GetView<Moudle2Talk2View>().SetAction("递 交", delegate
        {
            Main.UI.GetView<Moudle2Task2View>().ShowButton(false);

            // 260620 直接下一步
            Main.UI.GetView<Moudle2Task2View>().DoNextAction();
        });
    }

    void Action16(Action nextAction)
    {
        Main.UI.GetView<TaskView>().DoNext();
        Main.UI.ShowOrLoadView<Moudle2Talk2View>(ViewLevel.POP).SetContent("\u3000\u3000工商部门收到申请后，将对申请材料进行审核。审核通过后，企业将收到准予设立登记通知书，办理人携带准予设立登记通知书、办理人身份证原件，到工商局领取新版五证合一营业执照正、副本。");

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk2View_1", Main.RobotStopTalk);

        Main.UI.GetView<Moudle2Talk2View>().SetAction("前 往", delegate
        {
            Main.UI.ShowOrLoadView<Moudle2Task3View>().SetAction(nextAction);
            Main.UI.GetView<Moudle2Task3View>().ShowButton(true);
        });
    }

    void Action17(Action nextAction)
    {
        Main.UI.GetView<TaskView>().DoNext();
        Main.UI.ShowOrLoadView<Moudle2Talk2View>(ViewLevel.POP).SetContent("\u3000\u3000凭营业执照，到公安局指定刻章点办理：公司公章、财务章、合同章、法人代表章、发票章。");

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk2View_2", Main.RobotStopTalk);

        Main.UI.GetView<Moudle2Talk2View>().SetAction("收 下", nextAction);
    }

    void Action18(Action nextAction)
    {
        Main.UI.HideView<TaskView>();
        Main.UI.ShowOrLoadView<Moudle2Action9View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action9View", Main.RobotStopTalk);
    }

    void Action19(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2FinishView1>().SetAction(nextAction);
        //Main.AudioControl.PlayAudio("成立企业3");
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2FinishView1", Main.RobotStopTalk);
    }

    void Action20(Action nextAction)
    {
        //Main.AudioControl.PlayAudio("成立企业2");
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("\u3000\u3000以上为注册流程及注意事项，接下来我们看一下如何进度查询吧！");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_1", Main.RobotStopTalk);
    }

    void Action21(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action10View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action10View", Main.RobotStopTalk);
    }

    void Action22(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action11View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action11View", Main.RobotStopTalk);
    }

    void Action23(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action12View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action12View", Main.RobotStopTalk);
    }

    void Action24(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action13View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Action13View", Main.RobotStopTalk);
    }

    void Action25(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Action14View>().SetAction(nextAction);
    }

    void Action26(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("\u3000\u3000我们开办企业，企业注册成功后，不要忘记纳税哦<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("成立企业4"); 
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_2", Main.RobotStopTalk);
    }

    void Action27(Action nextAction)
    {
        Transform characters = GameObject.Find("Characters").transform;
        characterList.Clear();
        characterList.Add(characters.Find("人物1"));
        characterList.Add(characters.Find("人物2"));

        DoDialog(Main.DataManager.Dialog.Dialog_Tax, nextAction);
        Main.UI.ShowOrLoadView<Moudle2TaxTalkView>(ViewLevel.BOTTOM).SetAction(nextAction);
    }

    void Action28(Action nextAction)
    {
        Main.UI.HideView<Moudle2TaxTalkView>();
        Main.UI.HideView<DialogView>();

        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("\u3000\u3000你的公司已积极响应国家税收政策，为社会做出应有的贡献。");
        //Main.AudioControl.PlayAudio("成立企业5");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_3", Main.RobotStopTalk);
    }

    #endregion

    #region 产品或服务

    void Action29(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("产品或服务");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_1", Main.RobotStopTalk);
    }

    void Action30(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SellPlanView>().SetAction(delegate
        {
            data.productsList = Main.UI.GetView<Moudle2SellPlanView>().GetTable();
            nextAction();
        });
    }

    void Action31(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("接下来，需要选择咱们的开办地点，请根据所需进行选择~<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("产品或服务1");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);
        Main.UI.GetView<Moudle2BackGroundView>().ChangeSprite(1);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_4", Main.RobotStopTalk);
    }

    void Action32(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SellPlaceView>().SetAction(nextAction);
    }

    void Action33(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SellShowView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2SellShowView");
    }

    #endregion

    #region 促销

    void Action34(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("促销");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_2");
    }

    void Action35(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SteamSellView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2SteamSellView");
    }

    #endregion

    #region 预测销售量

    void Action36(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("预测销售量");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);
    }

    void Action37(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SellMonthView>().SetAction(nextAction);
    }

    void Action38(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("填写表格预测的每个产品销售量，按月份填写，填写时注意区分淡旺季。");
        //Main.AudioControl.PlayAudio("预测销售量1");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);
    }

    void Action39(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SellMonthPlanView>().SetAction(nextAction);
        Main.UI.GetView<Moudle2SellMonthPlanView>().SetTable(data.productsList);
    }

    #endregion

    #region 招聘

    void Action40(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("招聘");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_3");
    }

    void Action41(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2WorkerTableView>().SetAction(delegate
        {
            data.workers = Main.UI.GetView<Moudle2WorkerTableView>().GetTable();
            nextAction();
        });
    }

    void Action42(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("我们发布招聘信息后，抽选了符合要求的人员进行面试，让我们一起了解学习一下面试的相关知识吧<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("招聘1");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_5");
    }

    void Action43(Action nextAction)
    {
        SceneManager.sceneLoaded += LoadSceneAction43;
        SceneManager.LoadScene("Moudle1Scene1");
    }

    void LoadSceneAction43(Scene scene, LoadSceneMode mode)
    {
        Main.UI.HideView<Moudle2BackGroundView>();
        Transform characters = GameObject.Find("Characters").transform;
        characterList.Clear();
        characterList.Add(characters.Find("面试者"));
        characterList.Add(characters.Find("面试官"));
        characterList.Add(characters.Find("男女面试"));

        DoDialog(Main.DataManager.Dialog.Dialog_Work, BeforeAction44);
        SceneManager.sceneLoaded -= LoadSceneAction43;
    }

    void BeforeAction44()
    {
        Main.UI.ShowOrLoadView<MessageBoxView>().SetContent("一般面试完成后需要等待面试公司发布录用通知函，当录用邮件收到后，需要仔细阅读邮件内容，看看录用的标准是否附和预期，决定是否接受offer，如果接受，按照邮件内容准备相关资料和流程进行入职; 不接受按照邮件标准进行拒绝。");
        Main.UI.GetView<MessageBoxView>().SetAction(NextAction);


        Main.AudioControl.PlayAudio("Audio_260619/MessageBoxView");
    }

    void Action44(Action nextAction)
    {
        //Main.UI.ShowOrLoadView<Moudle2WorkerPaperView>().SetAction("接受Offer", NextAction);
    }

    void Action45(Action nextAction)
    {
        GameObject.Find("Characters").transform.Find("机器人111").gameObject.SetActive(false);
        characterList[0].gameObject.SetActive(false);
        characterList[1].gameObject.SetActive(false);
        characterList[2].gameObject.SetActive(true);

        List<DialogData> dialogList = Main.DataManager.Dialog.Dialog_Work1;

        specialIndex = 0;
        Main.UI.ShowOrLoadView<DialogView>().SetDialog(dialogList[specialIndex]);
        Transform speaker = characterList.Find(GetCharacter);
        bool GetCharacter(Transform tf)
        {
            return tf.name == "男女面试";
        }

        Main.UI.GetView<DialogView>().SetAction(delegate
        {
            specialIndex++;
            if (specialIndex == 2)
            {
                Main.UI.HideView<DialogView>();
                Main.UI.ShowOrLoadView<Moudle2WorkerPaperView>().SetAction("", delegate
                {
                    Main.UI.ShowOrLoadView<DialogView>().SetDialog(dialogList[specialIndex]);
                    speaker = characterList.Find(GetCharacter);

                    if (speaker)
                        speaker.GetComponent<Animator>().SetTrigger("doNext");
                });
                return;
            }

            if (specialIndex >= dialogList.Count)
            {
                Main.UI.HideView<DialogView>();
                nextAction?.Invoke();
            }
            else
            {
                Main.UI.GetView<DialogView>().SetDialog(dialogList[specialIndex]);
                speaker = characterList.Find(GetCharacter);
                if (speaker)
                    speaker.GetComponent<Animator>().SetTrigger("doNext");
            }
        });
    }

    void AfterAction45(Action nextAction)
    {
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2WorkerWarnView");
        Main.UI.ShowOrLoadView<Moudle2WorkerWarnView>().SetAction("确 定", nextAction);
    }

    void Action46(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2BackGroundView>(ViewLevel.BOTTOM).ChangeSprite(1);
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("无论作为领导者还是打工人，我们都需要了解员工的合法权益相关知识，一起来学习吧");
        //Main.AudioControl.PlayAudio("招聘2");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);


        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_6");
    }

    void Action47(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2WorkerItemView>().SetAction(nextAction);
    }

    void Action48(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("经过一系列的面试筛选，我们录用的人员如下<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("招聘3");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);


        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_7");
    }

    void Action49(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2WorkerFinalView>().SetAction(nextAction);
        Main.UI.GetView<Moudle2WorkerFinalView>().SetTable(data.workers);
    }

    void Action50(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("根据录用人员情况，公司的组织架构如下<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("招聘4");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_8");
    }

    void Action51(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2WorkerArchitectureView>().SetWorkers(data.workers);
        Main.UI.GetView<Moudle2WorkerArchitectureView>().SetAction(nextAction);
    }

    #endregion

    #region 预测启动资金

    void Action52(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("预测启动资金");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_4");
    }

    void Action53(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("根据企业创办的需求，预测投资金额。");
        //Main.AudioControl.PlayAudio("预测启动资金，购置设备1");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_9");
    }

    void Action54(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2CostTableView>().SetAction(nextAction);
    }

    void Action55(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("根据企业创办的需求，预测流动资金。\n流动资金：企业可以在一年内或者超过一年的一个生产周期内变现或者耗用的资产合计。");
        //Main.AudioControl.PlayAudio("预测启动资金，购置设备2");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_10");
    }

    void Action56(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2CostTableView1>().SetAction(nextAction);
    }

    void Action57(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("接下来我们一起看一下启动资金的来源吧！");
        //Main.AudioControl.PlayAudio("预测启动资金，购置设备4");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_11");
    }

    void Action58(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2CostSourceView>().SetAction(nextAction);
        Main.UI.GetView<Moudle2CostSourceView>().SetTopCost(data.totalWorkingCapital);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2CostSourceView");
    }

    #endregion

    #region 制定利润计划

    void Action59(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("制定利润计划");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_5");
    }

    void Action60(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("制定利润计划，首先我们先完成产品的定价吧<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("制定利润计划1");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_12");
    }

    //需要处理表ui 指定销售价格
    void Action61(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2SetPriceTableView>().SetAction(nextAction);
    }

    void Action62(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("完成产品的定价后，我们来计算一下含税销售收入吧<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("制定利润计划2");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_13");

        StartCoroutine(ShowTalkView());
    }

    IEnumerator ShowTalkView()
    {
        yield return Main.DataManager.waitFixedUpdate;
        Main.UI.ShowOrLoadView<Moudle2Talk1View>();
    }

    void Action63(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2EarnTableView>().SetAction(nextAction);
    }

    void Action64(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("完成产品的定价和含税销售收入计算后，我们来看一下销售与成本的计划表格统计吧<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("制定利润计划3");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_14");
    }

    //需要处理表ui 指定销售与成本计划表
    void Action65(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2EarnTableView1>().SetAction(nextAction);
    }

    void Action66(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2Talk1View>().SetContent("根据以上内容，我们来一起看一下现金流量表的制定吧<voffset=-0.4em>~</voffset>");
        //Main.AudioControl.PlayAudio("制定利润计划4");
        Main.UI.GetView<Moudle2Talk1View>().SetAction(nextAction);

        Main.AudioControl.PlayAudio("Audio_260619/Moudle2Talk1View_15");
    }

    //需要处理表ui 制定现金流量表
    void Action67(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2EarnTableView2>().SetAction(nextAction);
    }

    //指定利润计划最后一个提示
    void Action68(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2EarnTableView3>().SetAction(nextAction);
        //Main.AudioControl.PlayAudio("制定利润计划5");
    }

    #endregion

    #region 随机商业风险

    List<string> quiz1List = new List<string> {
        "处置一些闲置资产，同时尽量在生意往来中现金结算",
        "成立清欠办，加快应收账款催收",
        "设备采用租赁的方式，降低购买设备成本",
        "控制广告投资成本，避免轻产品质量，轻产品销售，重广告投放的偏颇行为",
        "少借贷款，少担保，多存现金"
    };
    List<string> quiz2List = new List<string> {
        "优化管理，降低成本",
        "提供差异化的产品和服务",
        "提供富有竞争力的价格",
        "提升品牌价值",
        "渠道下沉，缩短与目标市场的距离，进行终端拦截",
        "进行目标市场的再次定位，寻找新的细分机会"
    };
    List<string> quiz3List = new List<string> {
        "分析竞争对手的优势和劣势",
        "分析市场环境，把握市场趋势",
        "利用价格、质量、服务、经营理念等积极开展竞争性营销",
        "充分利用网络营销",
        "改善企业管理",
        "注重品牌建设",
        "积极拓展新的市场",
        "及时应对市场变化并调整经营策略"
    };
    List<string> quizTitleList = new List<string> {
        "资金链紧张",
        "供大于求",
        "商业竞争"
    };
    private int randomWarn;

    void Action69(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2StartView>().SetContent("商业风险");
        Main.UI.GetView<Moudle2StartView>().SetAction(nextAction);

        randomWarn = Random.Range(0, 3);
        //Debug.Log("预留资金： " + data.totalWorkingCapital);
        //if(data.totalWorkingCapital < 10000)
        //{
        //    randomWarn = 0;
        //}
        //else
        //{
        //    randomWarn = Random.Range(1, 3);
        //}
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2StartView_6");
    }

    void Action70(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2WarningView>().SetAction(nextAction);
        //Main.UI.GetView<Moudle2WarningView>().SetContent($"企业运行出现：{quizTitleList[randomWarn]}");
        //data.riskFactor = quizTitleList[randomWarn];
        Main.UI.GetView<Moudle2WarningView>().SetContent($"商业风险类型与解决措施");
    }

    void Action71(Action nextAction)
    {
        //switch (randomWarn)
        //{
        //    case 0:
        //        Main.UI.ShowOrLoadView<Moudle2WarningQuizView>().SetQuiz(quiz1List);
        //        break;
        //    case 1:
        //        Main.UI.ShowOrLoadView<Moudle2WarningQuizView>().SetQuiz(quiz2List);
        //        break;
        //    case 2:
        //        Main.UI.ShowOrLoadView<Moudle2WarningQuizView>().SetQuiz(quiz3List);
        //        break;
        //}
        Main.UI.ShowOrLoadView<Moudle2WarningQuizView>();
        Main.UI.GetView<Moudle2WarningQuizView>().SetAction(nextAction);
    }

    #endregion

    // 在表格中显示scrollview
    public void ShowResult(Action nextAction)
    {
        Main.UI.ShowOrLoadView<Moudle2ResultView>().SetData(data);
        Moudle2ResultView resultView = Main.UI.GetView<Moudle2ResultView>();
        resultView.SetAction(nextAction);

        // （制定市场营销计划）产品或服务名称列表
        resultView.SetItem(3, FindChild(Main.UI.GetView<Moudle2SellPlanView>().transform, "Scroll View").gameObject);

        // 招聘人员信息（裁剪掉"操作/删除"列）
        GameObject workerClone = resultView.SetItem(7, FindChild(Main.UI.GetView<Moudle2WorkerTableView>().transform, "Scroll View").gameObject, false, 1);
        resultView.StripWorkerDeleteColumn(workerClone);
        resultView.DisableTableScroll(workerClone);
        // 组织架构图
        GameObject archClone = resultView.SetItem(7, FindChild(Main.UI.GetView<Moudle2WorkerArchitectureView>().transform, "Scroll View").gameObject, false, 2);
        resultView.DisableTableScroll(archClone);

        // 投资与月折旧额(投资成本表)
        GameObject costClone = resultView.SetItem(8, FindChild(Main.UI.GetView<Moudle2CostTableView>().transform, "Scroll View").gameObject, false, 1);
        resultView.DisableTableScroll(costClone);
        // 流动资金表
        GameObject cost1Clone = resultView.SetItem(8, FindChild(Main.UI.GetView<Moudle2CostTableView1>().transform, "Scroll View").gameObject, false, 2);
        resultView.DisableTableScroll(cost1Clone);

        // 产品定价表（裁剪掉"定价过程"两列，加宽最终定价）
        GameObject priceClone = resultView.SetItem(9, FindChild(Main.UI.GetView<Moudle2SetPriceTableView>().transform, "Scroll View").gameObject, false, 1);
        Moudle2ResultView.StripPricingProcessColumn(priceClone);
        resultView.DisableTableScroll(priceClone);
        // 产品月销量数据
        GameObject earnClone = resultView.SetItem(9, FindChild(Main.UI.GetView<Moudle2EarnTableView>().transform, "Scroll View").gameObject, false, 2);
        resultView.DisableTableScroll(earnClone);
        // 销售成本表
        GameObject earn1Clone = resultView.SetItem(9, FindChild(Main.UI.GetView<Moudle2EarnTableView1>().transform, "Scroll View").gameObject, false, 3);
        resultView.DisableTableScroll(earn1Clone);
        // 现金流表
        GameObject earn2Clone = resultView.SetItem(9, FindChild(Main.UI.GetView<Moudle2EarnTableView2>().transform, "Scroll View").gameObject, false, 4);
        resultView.DisableTableScroll(earn2Clone);

        // 收尾：去掉多余文字、修复整体滚动条、按表格高度自适应间隔
        resultView.PostProcessOverview();
    }

    public void PrepareReportData()
    {
        Debug.Log("准备实验报告数据 PrepareReportData()");
        List<Model> modelLi = new List<Model>();
        // 上传的实验报告内容
        Model model_0 = new Model("一、创业项目选择", new Content("创业企业名称", data.startupProjectName));
        modelLi.Add(model_0);

        Content[] contentsArr_1 = new Content[2];
        contentsArr_1[0] = new Content("企业法律形态", data.companyLegalForm);
        contentsArr_1[1] = new Content("企业类型", data.enterpriseType);
        Model model_1 = new Model("二、成立企业", contentsArr_1);
        modelLi.Add(model_1);

        Model model_2 = new Model("三、产品或服务", new Content("产品或服务名称列表", Moudle2Data.tableImgUrlsArr[0]));
        modelLi.Add(model_2);

        Content[] contentsArr_3 = new Content[4];
        contentsArr_3[0] = new Content("所选地址", data.companyAddress);
        contentsArr_3[1] = new Content("具体地点", data.companyAddressDetail);
        contentsArr_3[2] = new Content("占地面积", data.companyArea);
        contentsArr_3[3] = new Content("年租金", data.companyRent + "元");
        Model model_3 = new Model("四、公司地址", contentsArr_3);
        modelLi.Add(model_3);

        //Model model_4 = new Model("五、预测销售量", new Content("销售量预测表", data.tableImgUrlsLi[1]));
        //modelLi.Add(model_4);

        Content[] contentsArr_4 = new Content[4];
        contentsArr_4[0] = new Content("个人姓名", data.selfName);
        contentsArr_4[1] = new Content("个人年度工资", data.selfSalaryYearly.ToString("F2") + "元");
        contentsArr_4[2] = new Content("人员信息表", Moudle2Data.tableImgUrlsArr[1]);
        contentsArr_4[3] = new Content("组织架构图", Moudle2Data.tableImgUrlsArr[2]);
        Model model_4 = new Model("五、人员信息", contentsArr_4);
        modelLi.Add(model_4);

        // 修复：原来声明 new Content[3] 但 [2] 未赋值（购买原材料费用表被注释），
        // 导致 Report.Create 遍历 contentBuilders 时遇到 null 空引用，提交报告闪回首页。
        // 改为长度 2，只保留投资成本表 + 流动资金表。
        Content[] contentsArr_5 = new Content[2];
        contentsArr_5[0] = new Content("投资成本表", Moudle2Data.tableImgUrlsArr[3]);
        contentsArr_5[1] = new Content("流动资金表", Moudle2Data.tableImgUrlsArr[4]);
        Model model_5 = new Model("六、投资成本与流动资金", contentsArr_5);
        modelLi.Add(model_5);

        Content[] contentsArr_6 = new Content[9];
        contentsArr_6[0] = new Content("投资总额", "（为做教学，此处投资总额为固定资产+无形资产+开办费+其他投资的总和。）\n"
                                                    + data.totalInvestAmount.ToString("F2") + "元");

        contentsArr_6[1] = new Content("预测销售收入", data.vAT.ToString("F2") + "元");

        contentsArr_6[2] = new Content("月折旧与摊销总金额", data.totalAmortizationMonthly.ToString("F2") + "元");

        contentsArr_6[3] = new Content("需要预留的流动资金", "（为做教学，此处默认预留三个月的流动资金，其中包括默认一次性支付的年度租金。）\n"
                                                    + data.totalWorkingCapital.ToString("F2") + "元");

        contentsArr_6[4] = new Content("预计启动资金总额暨股东投入资金", "（为做教学，此处金额默认为预留流动资金额总额 + 投资总额。 ）\n"
                                                    + data.totalStartMoney.ToString("F2") + "元");

        contentsArr_6[5] = new Content("产品定价表", Moudle2Data.tableImgUrlsArr[5 + data.productsList.Count]);
        contentsArr_6[6] = new Content("预测销售收入表", Moudle2Data.tableImgUrlsArr[6 + data.productsList.Count]);
        contentsArr_6[7] = new Content("销售与成本计划表", Moudle2Data.tableImgUrlsArr[7 + data.productsList.Count]);
        contentsArr_6[8] = new Content("现金流量表", Moudle2Data.tableImgUrlsArr[8 + data.productsList.Count]);
        Model model_6 = new Model("七、制定利润计划", contentsArr_6);
        modelLi.Add(model_6);

        //Content[] contentsArr_7 = new Content[2];
        //contentsArr_7[0] = new Content("突发风险因素", data.riskFactor);
        //contentsArr_7[1] = new Content("突发风险的处理方案", data.riskResolveSolution);
        //Model model_7 = new Model("八、随机商业风险", contentsArr_7);
        //modelLi.Add(model_7);

        Model model_8 = new Model("八、项目补充说明", new Content("补充说明", data.postscript));
        modelLi.Add(model_8);

        Main.LabReport.SetScore(1, modelLi);

        // 上传报告（结果页提交：上传成功后先弹提示框，点掉按钮才回首页）
        Main.LabReport.DoReport(true);

        //StringBuilder reportStr = new StringBuilder();
        //reportStr.Append("一、创业项目选择");
        //reportStr.Append($"\n创业项目名：{data.startupProjectName}");

        //reportStr.Append("\n");
        //reportStr.Append("\n二、成立企业");
        //reportStr.Append($"\n企业法律形态：{data.companyLegalForm}");
        //reportStr.Append($"\n企业类型：{data.enterpriseType}");

        //reportStr.Append("\n");
        //reportStr.Append("\n三、产品或服务");
        //// 标题行 序号 产品或服务名称
        //reportStr.Append("\n" + "序号" + "      " + "产品或服务名称");
        //for (int i = 0; i < data.productsList.Count; i++)
        //{
        //    reportStr.Append("\n");
        //    reportStr.Append("  " + (i + 1) + "                  " + data.productsList[i]);
        //}
        //reportStr.Append("\n" + "产品或服务名称列表，截图链接：" + data.tableImgUrlsLi[0]);

        //reportStr.Append("\n");
        //reportStr.Append("\n四、公司地址");
        //reportStr.Append($"\n所选地址：{data.companyAddress}");
        //reportStr.Append($"\n占地面积：{data.companyArea}");
        //reportStr.Append($"\n年租金：{data.companyRent}元");

        //reportStr.Append("\n");
        //reportStr.Append("\n五、促销");
        //reportStr.Append($"\n选择合适的促销方式：{data.promotionWay}");

        //reportStr.Append("\n");
        //reportStr.Append("\n六、预测销售量");
        //// 各产品月销量
        //for (int monthIdx = 0; monthIdx < 12; monthIdx++)
        //{
        //    string salesAmountLine = "\n" + (monthIdx + 1) + "月销售量";
        //    for (int productIdx = 0; productIdx < data.productsList.Count; productIdx++)
        //    {
        //        // 10、11、12月的三行, 第一个间距小一点
        //        if ((monthIdx == 9 || monthIdx == 10 || monthIdx == 11) && productIdx == 0)
        //        {
        //            salesAmountLine += "                ";
        //        }
        //        else
        //        {
        //            salesAmountLine += "                  ";
        //        }
        //        salesAmountLine += data.monthlySalesVolumeDic[productIdx][monthIdx];
        //    }
        //    reportStr.Append(salesAmountLine);
        //}
        //reportStr.Append("\n" + "预测销售量表，截图链接：" + data.tableImgUrlsLi[1]);

        //reportStr.Append("\n");
        //reportStr.Append("\n七、人员信息");
        //reportStr.Append("\n个人姓名：" + data.selfName);
        //reportStr.Append("\n个人年度工资：" + data.selfSalaryYearly.ToString("F2") + "元");
        //reportStr.Append("\n");
        //for (int i = 0; i < data.workers.Count; i++)
        //{
        //    Debug.Log("data.workers[i].level:" + data.workers[i].level);
        //    Debug.Log("data.workers[i].job:" + data.workers[i].job);
        //    Debug.Log("data.workers[i].realFund:" + data.workers[i].realFundYearly);

        //    string line = "\n姓名：" + data.workers[i].name + "；层级：" + data.workers[i].level
        //        + "；岗位：" + data.workers[i].job
        //        + "；年薪：" + data.workers[i].realFundYearly;
        //    reportStr.Append(line);
        //}
        //reportStr.Append("\n" + "人员信息表，截图链接：" + data.tableImgUrlsLi[2]);

        //reportStr.Append("\n");
        //reportStr.Append("\n八、投资成本");
        //reportStr.Append("\n" + "投资成本表，截图链接：" + data.tableImgUrlsLi[3]);

        //reportStr.Append("\n");
        //reportStr.Append("\n九、制定利润计划");
        //reportStr.Append($"\n1.投资总额: {data.totalInvestAmount}");
        //reportStr.Append($"\n2.预测销售收入: {data.totalAmortizationMonthly}");
        //reportStr.Append($"\n3.需要预留的流动资金: {data.totalWorkingCapital}");
        //reportStr.Append($"\n4.月需求资金: {data.workingCapitalMonthly}");
        //reportStr.Append($"\n5.商品售价: {data.workingCapitalMonthly}");
        //reportStr.Append("\n" + "指定销售价格，截图链接：" + data.tableImgUrlsLi[4]);
        //reportStr.Append("\n" + "预测销售收入，截图链接：" + data.tableImgUrlsLi[5]);
        //reportStr.Append("\n" + "销售与成本计划表，截图链接：" + data.tableImgUrlsLi[6]);
        //reportStr.Append("\n" + "现金流量表，截图链接：" + data.tableImgUrlsLi[7]);

        //reportStr.Append("\n");
        //reportStr.Append("\n十、随机商业风险");
        //reportStr.Append($"\n1.突发风险因素：{data.riskFactor}");
        //reportStr.Append($"\n2.突发风险的处理方案：{data.riskResolveSolution}");

        //reportStr.Append("\n");
        //reportStr.Append("\n十一、项目补充说明");
        //reportStr.Append(data.postscript);

        //Main.LabReport.SetScore(1, reportStr.ToString());
    }
}

/// <summary>
/// 担任数据类的结构体 记录流程中学生的操作和输入数据 最终将作为总结使用
/// </summary>
public class Moudle2Data
{
    /// <summary>
    /// 想要成立的创业项目/公司名
    /// </summary>
    public string startupProjectName;

    /// <summary>
    /// 公司名称链表
    /// </summary>
    public List<string> companyNameLi = new List<string>();

    /// <summary>
    /// 选择企业的法律形态
    /// </summary>
    public string companyLegalForm;

    /// <summary>
    /// 企业类型
    /// </summary>
    public string enterpriseType = "个体工商户";

    /// <summary>
    /// 登记注册
    /// </summary>
    public string register;

    /// <summary>
    /// 企业纳税义务
    /// </summary>
    public string nashui;

    /// <summary>
    /// 产品或者服务类型表
    /// </summary>
    public List<string> productsList = new List<string>() { "测试商品_0", "测试商品_1", "测试商品_2" };

    /// <summary>
    /// 各产品月销售量，key【产品序列】，value【各月数据】 
    /// </summary>
    public Dictionary<int, List<int>> monthlySalesVolumeDic = new Dictionary<int, List<int>>(){
        { 0, new List<int> { 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 } },
        { 1, new List<int> { 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20 } },
        { 2, new List<int> { 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 } }
    };

    /// <summary>
    /// 各产品月总成本，key【产品序列】，value【各月数据】 
    /// </summary>
    public Dictionary<int, List<double>> monthlyTotalCostDic = new Dictionary<int, List<double>>() {
        { 0, new List<double> { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 } },
        { 1, new List<double> { 200, 200, 200, 200, 200, 200, 200, 200, 200, 200, 200, 200 } },
        { 2, new List<double> { 300, 300, 300, 300, 300, 300, 300, 300, 300, 300, 300, 300 } }
    };

    /// <summary>
    /// 各产品月单位成本，key【产品序列】，value【各月数据】 
    /// </summary>
    public Dictionary<int, List<double>> monthlyUnitCostDic = new Dictionary<int, List<double>>() {
        { 0, new List<double> { 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 } },
        { 1, new List<double> { 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 } },
        { 2, new List<double> { 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 } }
    };

    /// <summary>
    /// 各产品单价（最终定价）,下标是产品次序
    /// </summary>
    public List<double> productUnitPriceLi = new List<double>() { 10, 20, 30 };

    /// <summary>
    /// 各产品对应的特征,下标是产品次序
    /// </summary>
    public List<string> sellDescriptList = new List<string>() { "这是产品0，不少于10个字", "这是产品1，不少于10个字", "这是产品2，不少于10个字" };

    /// <summary>
    /// 选择的位置
    /// </summary>
    public string companyAddress;

    /// <summary>
    /// 租赁地址的占地面积
    /// </summary>
    public string companyArea;

    /// <summary>
    /// 具体开办地点
    /// </summary>
    public string companyAddressDetail = "天玄之地";

    /// <summary>
    /// 选择合适的促销方式
    /// </summary>
    public string promotionWay = "广告";

    /// <summary>
    /// 促销方式下的花费
    /// </summary>
    public double promotionFeeYearly = 20000;

    /// <summary>
    /// 用户姓名
    /// </summary>
    public string selfName;

    /// <summary>
    /// 用户年度工资
    /// </summary>
    public double selfSalaryYearly = 100000;

    /// <summary>
    /// 应聘人员
    /// </summary>
    public List<Worker> workers = new List<Worker>();

    /// <summary>
    /// 员工平均保险费（月）
    /// </summary>
    public double averageStuffInsuranceMonthly;

    /// <summary>
    /// 总保险费（月）= 公司保险费 + 员工保险费
    /// </summary>
    public double totalInsuranceMonthly = 1000;

    /// <summary>
    /// 总固定资产费
    /// </summary>
    public double totalFixedAssetsCosts;

    /// <summary>
    /// 办公用品购置费（月）
    /// </summary>
    public double officeSuppliesCostMonthly = 350;

    /// <summary>
    /// 总开办费
    /// </summary>
    public double totalStartUpCosts = 2000;

    /// <summary>
    /// 总无形资产费
    /// </summary>
    public double totalIntangibleAssetsCosts;

    /// <summary>
    /// 总其他投资费
    /// </summary>
    public double totalOtherInvestmentCosts;

    /// <summary>
    /// 投资总额 = 固定资产 + 无形资产 + 开办费 + 其他投资的总和
    /// </summary>
    public double totalInvestAmount;

    /// <summary>
    /// 月折旧或摊销额总计
    /// </summary>
    public double totalAmortizationMonthly = 300;

    /// <summary>
    /// 租金消费
    /// </summary>
    public double companyRent = 30000;

    /// <summary>
    /// 宽带费（月）
    /// </summary>
    public double broadbandFeeMonthly = 180;

    /// <summary>
    /// 维修费（月）
    /// </summary>
    public double repairCostMonthly = 200;

    /// <summary>
    /// 水电费（月）
    /// </summary>
    public double utilityBillMonthly = 210;

    /// <summary>
    /// 电话费（月）
    /// </summary>
    public double phoneBillMonthly = 220;

    /// <summary>
    /// 其他费用（交通费等，请注明）（月）
    /// </summary>
    public double otherCostMonthly = 230;

    /// <summary>
    /// 一次性装修费
    /// </summary>
    public double totalOneTimeDecorationCost = 5000;

    /// <summary>
    /// 需要留资的月数 (3~6个月) 250905 固定位3个月
    /// </summary>
    public int wCNeededMonth = 3;

    /// <summary>
    /// 月流动资金(总流动资金 / 3)
    /// </summary>
    public double workingCapitalMonthly;

    /// <summary>
    /// 需要预留的，总流动资金(3个月, 包括默认一次性支付的年度租金)
    /// </summary>
    public double totalWorkingCapital;

    /// <summary>
    ///  预计启动资金总额暨股东投入资金 = 预留流动资金额总额 + 投资总额
    /// </summary>
    public double totalStartMoney;

    /// <summary>
    /// 成本加成定价金额
    /// </summary>
    public List<float> sellPrice1 = new List<float>();

    /// <summary>
    /// 竞争参照定价金额
    /// </summary>
    public List<float> sellPrice2 = new List<float>();

    /// <summary>
    /// 每月增值税
    /// </summary>
    public double[] vATMonthlyArr = new double[12];

    /// <summary>
    /// 附加税费
    /// </summary>
    public double[] surTaxMonthlyArr = new double[12];

    /// <summary>
    /// 企业所得税
    /// </summary>
    public double enterpriseIncomeTax = 0;

    /// <summary>
    /// 含增值税定价金额
    /// </summary>
    public List<float> sellPrice3 = new List<float>();

    /// <summary>
    /// （各产品）总销售收入，各月
    /// </summary>
    public double[] eachProductSalesIncomeMonthlyArr = new double[12];

    /// <summary>
    /// （所有产品）总销售收入，各月
    /// 第一个月是去年12月，为0
    /// </summary>
    public double[] totalSalesIncomeMonthlyArr = new double[12];

    /// <summary>
    /// 含税销售收入, VAT
    /// </summary>
    public double vAT = 0;

    /// <summary>
    /// 月净销售收入
    /// </summary>
    public double[] netSalesIncomeMonthlyArr = new double[12];

    /// <summary>
    /// 出现的风险名称
    /// </summary>
    public string riskFactor;
    public string riskResolveSolution;

    /// <summary>
    /// 项目补充说明
    /// </summary>
    public string postscript;

    /// <summary>
    /// 表格截图
    /// </summary>
    public static Texture2D[] tableImgUrlsArr = null;
}

public class Worker
{
    public string name;
    public string sex;
    public string age;
    public string educational;
    public string province;
    public string department;
    public string job;
    public string level;
    public string fund;

    public double premiumYearly;
    public float realFundYearly;
    public float realAge;
}