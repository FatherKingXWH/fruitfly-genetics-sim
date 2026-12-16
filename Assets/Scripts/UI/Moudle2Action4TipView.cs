using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2Action4TipView : UIView
{
    public Button button;
    public InputField input;
    private Action nextAction;
    public Text itemText;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(StartLab);
    }

    void StartLab()
    {
        button.enabled = false;

        Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        if (moudle)
        {
            Vector3 inputPos = input.transform.position;
            if (string.IsNullOrEmpty(input.text) == true)
            {
                input.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
                {
                    input.transform.position = inputPos;
                    button.enabled = true;
                });
                return;
            }
            else
            {
                // 创业项目名
                moudle.data.startupProjectName = input.text;
            }
        }
        button.enabled = true;

        nextAction?.Invoke();
        Hide();
    }

    public void SetText(string str)
    {
        itemText.text = str;
    }

    public GameObject panel_Policy;
    public void OnBtnClick_ShowPanel_Policy()
    {
        StartCoroutine(Countdown_Policy());
        panel_Policy.SetActive(true);
    }

    // 倒计时相关
    public GameObject text_Countdown;
    public Text text_Countdown_Num;

    public GameObject btn_ClosePanel;

    // 政策文件
    IEnumerator Countdown_Policy()
    {
        text_Countdown.SetActive(true);
        btn_ClosePanel.gameObject.SetActive(false);

        int countdown;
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

        text_Countdown.SetActive(false);
        btn_ClosePanel.gameObject.SetActive(true);
        yield return null;
    }

    public void SetAction(Action nextAction)
    {
        this.nextAction = nextAction;
    }
}
