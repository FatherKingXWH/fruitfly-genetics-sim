using SK.Framework;
using SK.Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public class MenuView : UIView
{
    public Button button1;
    public Button button2;
    public Button reportButton;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button1.onClick.AddListener(StartLab1);
        button2.onClick.AddListener(StartLab2);
        reportButton.onClick.AddListener(Report);

        Main.UI.GetView<TopButtonView>().SetExitAction(BackAction);
        RefreshMoudle2Gate();
        RefreshTipContent();
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);

        Main.UI.GetView<TopButtonView>().SetExitAction(BackAction);
        RefreshMoudle2Gate();
        RefreshTipContent();
    }

    /// <summary>
    /// Module2 闸门：Module1 未完成则按钮置灰，不给出点击入口。
    /// 编辑器里 MoudleBase.debugBypassMoudle1Gate=true 可直接放行（跳步调试用）。
    /// ShowOrLoadView 首次加载走 OnInit、再次显示走 OnShow，两处都要刷，否则首次进入闸门不生效。
    /// </summary>
    void RefreshMoudle2Gate()
    {
        bool canEnter = MoudleBase.CanEnterMoudle2();

        // Button2 用 ColorTint：interactable 切换时 Unity 会用 ColorBlock 刷色。
        // 把 disabledColor/normalColor 也设成下面的白+alpha，避免 ColorTint 把 image.color
        // 覆盖回 prefab 默认的灰(0.784,0.784,0.784,a=0.5)。
        ColorBlock cb = button2.colors;
        cb.disabledColor = new Color(1f, 1f, 1f, 0.6f);
        cb.normalColor = new Color(1f, 1f, 1f, 1f);
        button2.colors = cb;

        // 不可点击 1,1,1,0.6；可点击 1,1,1,1
        button2.GetComponent<Image>().color = canEnter ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.6f);
        button2.interactable = canEnter;
    }

    void BackAction()
    {
        Hide();
        Main.UI.ShowOrLoadView<MainView>();
    }

    void StartLab1()
    {
        Hide();
        Main.MoudleControl.SetMoudle<Moudle1>();
    }

    void StartLab2()
    {
        // 兜底：按钮虽已置灰，仍防脚本/桥绕路径误触发。
        if (!MoudleBase.CanEnterMoudle2())
        {
            Main.UI.ShowOrLoadView<MessageBoxView>(ViewLevel.TOP)
                .SetResult("请先完成『创新设计』（模块1），再进入『逐梦之路』（模块2）。", null, "知 道 了");
            return;
        }
        Hide();
        Main.MoudleControl.SetMoudle<Moudle2>();
    }

    public GameObject panel_Tip;
    public void OnBtnClick_GotIt()
    {
        panel_Tip.SetActive(false);
        Main.AudioControl.StopAudio();
    }

    // 引导弹窗文案：module1 完成后回菜单弹出时换成“创业之旅”引导 +【好 的】，
    // 其他情况保持 prefab 原文案 +【我已了解】。首次读一次原文缓存，避免硬编码偏差。
    Text tipContentText;
    Text tipGotItText;
    string tipOriginalContent;
    string tipOriginalGotIt;
    bool tipTextsCached;

    void RefreshTipContent()
    {
        if (panel_Tip == null) return;
        if (!tipTextsCached)
        {
            Transform tc = panel_Tip.transform.Find("Intro_0/Text_Content");
            Transform tg = panel_Tip.transform.Find("Intro_0/Btn_GotIt/Text");
            tipContentText = tc != null ? tc.GetComponent<Text>() : null;
            tipGotItText = tg != null ? tg.GetComponent<Text>() : null;
            if (tipContentText != null) tipOriginalContent = tipContentText.text;
            if (tipGotItText != null) tipOriginalGotIt = tipGotItText.text;
            tipTextsCached = true;
        }

        bool m1Done = Main.LabReport != null && Main.LabReport.module1Completed;
        if (tipContentText != null)
            tipContentText.text = m1Done ? "接下来请点击右边的按钮，开始创业之旅吧" : tipOriginalContent;
        if (tipGotItText != null)
            tipGotItText.text = m1Done ? "好 的" : tipOriginalGotIt;
    }

    void Report()
    {
        Main.LabReport.DoReport();
    }
}
