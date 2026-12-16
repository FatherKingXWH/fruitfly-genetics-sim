using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using WisdomTree.Common.Function;

public class LabReport : MonoBehaviour
{
    /// <summary>
    /// 上传实验报告信息表内容
    /// </summary>
    #region 上传实验报告信息表内容
    private List<string> module1ExamTable = new List<string>
    {
        "1.创新设计",
        "2.创业设计"
    };
    public List<int> module1ExamScore = new List<int> { 0, 0 };
    private List<int> module1ExamMaxScore = new List<int> { 40, 60 };
    public List<string> reportAnswer = new List<string> { "", "" };

    /// <summary>
    /// Module1 是否完成。MenuView 用它决定 Module2 按钮是否放行；
    /// 在 Moudle1.ShowFinish 提交时置 true，ClearReport（回首页/报告收尾）时重置。
    /// </summary>
    public bool module1Completed = false;

     List<Model> reportModelsLi = new List<Model>();
    public Model[] reportModels;

    // 模块1组装完成截图：模块1完成时先本地缓存（本类挂在 DontDestroyOnLoad 的 Main 下，
    // 跨场景不丢），等模块2完成统一上传时再拼进报告，复用模块2的 Content.ToContent 上传链路。
    private static Texture2D module1AssemblyShot;
    #endregion

    public void SetModule1Shot(Texture2D shot)
    {
        module1AssemblyShot = shot;
    }

    public Texture2D GetModule1Shot()
    {
        return module1AssemblyShot;
    }

    void Awake()
    {
        reportModels = new Model[1];
        reportModels[0] = new Model("实验报告");
        reportModels[0].contentBuilders = new Content[1];//module1PracticeTable.Count + module1ExamTable.Count
        reportModels[0].contentBuilders[0] = new Content("创新设计", "");
        for (int i = 0; i < module1ExamTable.Count; i++)
        {
            string answer = string.IsNullOrEmpty(reportAnswer[i]) ? "" : reportAnswer[i] + "\n";
            // 不再拼接“1.创新设计 / 2.创业设计”小标题，只保留答案正文
            reportModels[0].contentBuilders[0].script += answer;
            //+ "\n您的得分:" + module1ExamScore[i] + "\n满分:" + module1ExamMaxScore[i] + "\n"
        }
    }

    void AdjustReportModel()
    {
        //reportModels[0].contentBuilders[0].script = "";
        //string answer = "";
        //for (int i = 0; i < module1ExamTable.Count; i++)
        //{
        //    answer = string.IsNullOrEmpty(reportAnswer[i]) ? "" : reportAnswer[i] + "\n";
        //    reportModels[0].contentBuilders[0].script += module1ExamTable[i] + "\n" + answer;
        //    // + "\n您的得分:" + module1ExamScore[i] + "\n满分:" + module1ExamMaxScore[i] + "\n"

        //    Debug.Log("AdjustReportModel() answer: " + answer);
        //}
        //Debug.Log("AdjustReportModel() script: " + reportModels[0].contentBuilders[0].script);

        //Model[] modelsArr = new Model[reportModelLi.Count];
        //for (int i = 0; i < modelsArr.Length; i++)
        //{
        //    modelsArr[i] = reportModelLi[i];
        //}
        //if (reportModelsLi != null)
        //{
        //    Content[] contentsArr = new Content[reportModelsLi.Count];
        //    for (int i = 0; i < reportModelsLi.Count; i++)
        //    {
        //        contentsArr[i] = (Content)reportModelsLi[i];
        //    }

        //    Model reportModel;
        //    reportModel = new Model("实验报告",
        //        new Content("", "")
        //            ), 
        //            contentsArr
        //);
        //}

        // 修复：原实现把 reportModels[0] 重建为无 Content 的空壳，模块1的文字答案与
        // 组装截图全被丢弃。这里按 Awake() 的原逻辑把 reportAnswer 拼回，
        // 并把模块1本地缓存的组装截图作为独立 Content 追加。
        // Content(string, Texture2D) 会置 imageType=Static，ToContent() 会走
        // Communication.UploadImage 上传，和模块2表格图完全同一条链路。
        List<Content> module1Contents = new List<Content>();

        string script = "";
        for (int i = 0; i < module1ExamTable.Count; i++)
        {
            string answer = string.IsNullOrEmpty(reportAnswer[i]) ? "" : reportAnswer[i] + "\n";
            // 不再拼接“1.创新设计 / 2.创业设计”小标题，只保留答案正文
            script += answer;
        }
        module1Contents.Add(new Content("创新设计", script));

        if (module1AssemblyShot != null)
            module1Contents.Add(new Content("组装完成截图", module1AssemblyShot));

        reportModels = new Model[reportModelsLi.Count + 1];
        reportModels[0] = new Model("实验报告", module1Contents.ToArray());
        for (int i = 0; i < reportModelsLi.Count; i++)
        {
            reportModels[i + 1] = reportModelsLi[i];
        }
    }

    public void ClearReport()
    {
        reportAnswer = new List<string> { "", "" };
        module1AssemblyShot = null;
        module1Completed = false;
    }

    /// <summary>
    /// 设置步骤分数用的方法 默认为满分
    /// </summary>
    /// <param name="index"></param>
    /// <param name="score"></param>
    public void SetScore(int index, string answer, int score = 0)
    {
        if (score < 0)
        {
            module1ExamScore[index] = module1ExamMaxScore[index];
        }
        else
        {
            module1ExamScore[index] = score;
        }
        reportAnswer[index] = answer;
    }

    /// <summary>
    /// 设置步骤分数用的方法 默认为满分
    /// </summary>
    /// <param name="index"></param>
    /// <param name="score"></param>
    public void SetScore(int index, List<Model> _modelLi, int score = 0)
    {
        if (score < 0)
        {
            module1ExamScore[index] = module1ExamMaxScore[index];
        }
        else
        {
            module1ExamScore[index] = score;
        }
        //reportAnswer[index] = answer;

        reportModelsLi = _modelLi;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern int Report_PreparePopup();

    [DllImport("__Internal")]
    private static extern int Report_NavigatePopup(string url);

    [DllImport("__Internal")]
    private static extern int Report_CopyText(string text);
#endif

    // 提交点击时（用户手势栈内）是否已拿到空白窗口句柄。
    private bool popupPrepared;

#if UNITY_EDITOR
    /// <summary>
    /// Editor 调试开关：模拟报告跳转失败。只影响【日志区分】，不影响 UI —— UI 始终弹【复制并关闭】。
    /// 用 Tools/Debug/报告跳转/模拟跳转失败（仅日志） 切换。打包后此字段不存在。
    /// </summary>
    public static bool debugSimulateReportJumpFail = false;
#endif

    /// <summary>
    /// 提交点击瞬间（用户手势栈内）先开空白窗口拿句柄。
    /// 浏览器的弹窗拦截只允许手势栈内的 window.open；上传回调是异步的，
    /// 在那里再开窗口基本必被拦截，所以把「开窗口」和「设置地址」拆成两步。
    /// </summary>
    private void PrepareReportPopup()
    {
        popupPrepared = false;
#if UNITY_WEBGL && !UNITY_EDITOR
        popupPrepared = Report_PreparePopup() == 1;
#endif
    }

    /// <summary>
    /// 上传回调里把手势栈内已打开的窗口导航到报告地址。
    /// 产品需求：无论跳转成功与否，结果提示一律显示【复制并关闭】弹窗，
    /// 保证用户总能拿到报告地址。所以返回值固定 false 让 UI 统一走复制兜底；
    /// 但跳转成败会打日志区分，方便排查（Editor 用 debugSimulateReportJumpFail 模拟失败）。
    /// </summary>
    private bool TryOpenReportUrl(string url)
    {
        bool opened;
#if UNITY_WEBGL && !UNITY_EDITOR
        opened = popupPrepared && Report_NavigatePopup(url) == 1;
#else
        Application.OpenURL(url);
#if UNITY_EDITOR
        opened = !debugSimulateReportJumpFail;
#else
        opened = true;
#endif
#endif
        Debug.Log("[报告跳转] " + (opened ? "成功：网页已正常打开" : "失败：网页未打开/被拦截") +
                  "（UI 统一显示【复制并关闭】，便于手动复制地址）");
        return false; // 产品需求：成功失败 UI 一致，不区分【好 的】/【复制并关闭】
    }

    /// <summary>
    /// 复制报告地址：Editor 用系统剪贴板；WebGL 走 jslib
    /// （同步 execCommand + clipboard API 双通道，兼容 iframe）。
    /// 返回 true 表示至少一条通道复制成功。
    /// </summary>
    private static bool CopyReportUrl(string url)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return Report_CopyText(url) == 1;
#else
        GUIUtility.systemCopyBuffer = url;
        return true;
#endif
    }

    /// <summary>
    /// 成绩上传的方法。showPopup=true 时上传成功后先弹提示框，
    /// 等用户点掉弹窗按钮才回首页；菜单入口仍走原来的立即回首页。
    /// </summary>
    public void DoReport(bool showPopup = false)
    {
        int score = module1ExamScore.Sum();

        AdjustReportModel();

        //校级平台上传
        Communication.UploadReport(score, "", delegate (string url)
        {
            if (!showPopup)
            {
                Communication.OpenWebReport(url);
                BackToHome();
                return;
            }

            bool opened = TryOpenReportUrl(url);
            MessageBoxView box = Main.UI.GetView<MessageBoxView>();
            if (box == null)
                box = Main.UI.ShowOrLoadView<MessageBoxView>(ViewLevel.POP);
            if (opened)
            {
                box.SetResult("实验报告已生成，并已正常跳转打开网页。",
                    () => BackToHomeNextFrame(), "好 的");
            }
            else if (CopyReportUrl(url))
            {
                // 回调里先探一次剪贴板是否可用，用来决定文案；
                // 按钮点击时（用户手势栈内）再复制一次，保证 execCommand 成功。
                box.SetResult("实验报告已生成，若浏览器未自动打开，请点击复制按钮，前往浏览器粘贴地址浏览",
                    () =>
                    {
                        CopyReportUrl(url);
                        BackToHomeNextFrame();
                    }, "复制并关闭");
            }
            else
            {
                // 复制不可用：把地址直接写进现有文本框，提示用户手动复制。
                // 不新增 UI 元素、不动 prefab 尺寸；URL 过长时自然溢出，按项目铁律不自行缩放。
                box.SetResult("复制失败，请手动复制以下报告地址：\n" + url,
                    () => BackToHomeNextFrame(), "知道了");
            }
        }, "创新创业指导", reportModels);
    }

    private Action reportCompleteAction;

    /// <summary>
    /// 结果页提交时把 nextAction 交过来（EndExam -> ExitAction -> 回菜单首页），
    /// 由本类在提示框按钮点击后才执行。菜单入口不调，保持原样。
    /// </summary>
    public void SetReportCompleteAction(Action action)
    {
        reportCompleteAction = action;
    }

    /// <summary>
    /// 提交后立刻弹带遮罩的 loading 弹窗（复用 MessageBoxView，不改 prefab）。
    /// 上传回调里再用 SetResult 换成结果提示。
    /// </summary>
    public void ShowReportLoading()
    {
        // 必须在这里（用户点击手势栈内）先开空白窗口拿句柄，
        // 异步上传回调里再开会被浏览器拦截。
        PrepareReportPopup();
        MessageBoxView box = Main.UI.ShowOrLoadView<MessageBoxView>(ViewLevel.POP);
        box.SetLoading("正在生成报告，请稍后...");
    }

    private void BackToHome()
    {
        ClearReport();
        Main.UI.UnloadAll();
        Main.UI.ShowOrLoadView<MainView>();
    }

    /// <summary>
    /// MessageBoxView.ButtonEvent 是「先 Invoke action，再 Hide()」。
    /// action 里若直接 UnloadAll 会先销毁弹窗再 Hide，故延后一帧。
    /// 结果页提交走 EndExam 的完整收尾（ExitAction）；菜单入口走 BackToHome。
    /// </summary>
    private void BackToHomeNextFrame()
    {
        StartCoroutine(BackToHomeNextFrameRoutine());
    }

    private IEnumerator BackToHomeNextFrameRoutine()
    {
        yield return null;
        ClearReport();
        if (reportCompleteAction != null)
        {
            Action action = reportCompleteAction;
            reportCompleteAction = null;
            action.Invoke();
        }
        else
        {
            BackToHome();
        }
    }
}