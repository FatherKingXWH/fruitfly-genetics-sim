using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2Task1View : Moudle2Action1View
{

    Moudle2 moudle;
    public Text text_CompanyName;
    private void Start()
    {
        moudle = (Moudle2)Main.MoudleControl.moudle;
        text_CompanyName.text = moudle.data.startupProjectName;
    }

    //protected override void OnInit(IViewData data)
    //{
    //}

    protected override void ButtonEvent()
    {
        //bool hasEmpty = false;

        //foreach (var input in GetComponentsInChildren<InputField>())
        //{
        //    Vector3 temp = input.transform.position;
        //    if (string.IsNullOrEmpty(input.text))
        //    {
        //        input.transform.parent.GetComponent<GridLayoutGroup>().enabled = false;

        //        hasEmpty = true;

        //        nextButton.enabled = false;
        //        input.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
        //        {
        //            input.transform.position = temp;
        //            input.transform.parent.GetComponent<GridLayoutGroup>().enabled = true;
        //            nextButton.enabled = true;
        //        });
        //    }
        //}

        //if (!hasEmpty)
        //{
        //    // 初始化
        //    moudle.data.companyNameLi.Clear();
        //    foreach (var input in GetComponentsInChildren<InputField>())
        //    {
        //        // 登记公司名
        //        moudle.data.companyNameLi.Add(input.text);
        //    }
        //    base.ButtonEvent();
        //}

        // 260620 固定企业名称
        base.ButtonEvent();
    }
}
