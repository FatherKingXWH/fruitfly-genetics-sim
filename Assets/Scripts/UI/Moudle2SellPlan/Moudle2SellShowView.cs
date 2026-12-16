using DG.Tweening;
using SK.Framework;
using SK.Framework.UI;
using System;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2SellShowView : UIView
{
    Moudle2 moudle2;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);

        moudle2 = (Moudle2)Main.MoudleControl.moudle;
        nextButton.onClick.AddListener(ButtonEvent);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
    }

    public InputField inputField_AddressDetail;
    public void OnInputFieldEndEdit_AddressDetail()
    {
        if (inputField_AddressDetail.text.Length > 0)
        {
            moudle2.data.companyAddressDetail = inputField_AddressDetail.text;
        }
    }
    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    public Button nextButton;
    private Action nextAction;
    protected virtual void ButtonEvent()
    {
        bool hasEmpty = false;

        if (string.IsNullOrEmpty(inputField_AddressDetail.text))
        {
            hasEmpty = true;
            nextButton.enabled = false;
            Vector3 tempPos = inputField_AddressDetail.transform.position;
            inputField_AddressDetail.transform.DOShakePosition(0.8f, 15).OnComplete(delegate
            {
                inputField_AddressDetail.transform.position = tempPos;
                nextButton.enabled = true;
            });
        }

        if (hasEmpty == false)
        {
            moudle2.data.companyAddressDetail = inputField_AddressDetail.text;
            nextAction?.Invoke();
            Hide();
        }
    }
}
