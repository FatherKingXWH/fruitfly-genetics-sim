using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle1GuidanceView : UIView
{
    public Transform guidancePanel;
    public Sprite[] guidanceSpritesArr;
    public Transform nextBtnsArr;
    public GameObject confirmBtnBg;

    private Action nextAction;
    protected override void OnInit(IViewData data)
    {
        intro_0.SetActive(true);
        intro_1.SetActive(false);
        introducePanel.SetActive(true);
        guidancePanel.SetActive(false);

        nextBtnsArr.GetChild(0).SetActive(true);
        nextBtnsArr.SetActive(true);
        confirmBtnBg.SetActive(false);
    }
    //private Action backAction;
    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    //public void SetBackAction(Action action = null)
    //{
    //    backAction = action;
    //}

    public GameObject introducePanel;
    public GameObject intro_0;
    public GameObject intro_1;
    public void OnNextIntroBtnClick()
    {
        intro_1.SetActive(true);
        intro_0.SetActive(false);
    }
    public void OnFinishIntroBtnClick()
    {
        guidancePanel.SetActive(true);
        introducePanel.SetActive(false);
    }

    public void OnNextGuidanceBtnClick(int nextIdx)
    {
        if (nextIdx < 8)
        {
            nextBtnsArr.GetChild(nextIdx).SetActive(true);
        }
        else
        {
            nextBtnsArr.SetActive(true);
            confirmBtnBg.SetActive(true);
        }

        guidancePanel.GetComponent<Image>().sprite = guidanceSpritesArr[nextIdx];
        nextBtnsArr.GetChild(nextIdx - 1).SetActive(false);

    }

    public void OnConfirmBtnClick()
    {
        nextAction?.Invoke();
    }
}
