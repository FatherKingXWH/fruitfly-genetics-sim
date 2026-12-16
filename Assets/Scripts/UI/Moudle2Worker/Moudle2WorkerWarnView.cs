using SK.Framework.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2WorkerWarnView : UIView
{
    public Text content;
    public Button button;
    private Action nextAction;
    public GameObject text_Countdown;
    public Text text_Countdown_Num;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
        StartCoroutine(Countdown());
    }

    
    IEnumerator Countdown()
    {
        text_Countdown.SetActive(true);
        button.gameObject.SetActive(false);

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
        button.gameObject.SetActive(true);
        yield return null;
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    public void SetAction(string buttonStr, Action action = null)
    {
        button.transform.GetChild(0).GetComponent<Text>().text = buttonStr;
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        nextAction = null;
        Hide();
    }
}
