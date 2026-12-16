using SK.Framework;
using SK.Framework.UI;
using System;
using TMPro;
using UnityEngine.UI;

public class Moudle2WorkerPaperView : UIView
{
    public Text content;
    public Button button;
    private Action nextAction;
    public TMP_Text tMP_CompanyName;


    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);

        // 使用学生填写的公司名
        Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        tMP_CompanyName.text = moudle.data.startupProjectName;
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    public void SetAction(string buttonStr, Action action = null)
    {
        //button.transform.GetChild(0).GetComponent<Text>().text = buttonStr;
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
        nextAction = null;
        Hide();
    }
}
