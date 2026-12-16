using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class Moudle2WarningQuizView : UIView
{
    public Button confirmButton;
    public Transform table;
    public Transform choice;
    private Action nextAction;
    private List<WarningChoices> Choices = new List<WarningChoices>();
    List<Transform> choicesList = new List<Transform>();


    // 顺序不对时，出现弹窗
    public GameObject warningBox;
    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        confirmButton.onClick.AddListener(ButtonEvent);

        warningBox.SetActive(false);
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }


    private void ButtonEvent()
    {
        //string logInfo = "";
        //bool isPass = true;
        //for (int i = 0; i < Choices.Count; i++)
        //{
        //    logInfo += $"{Choices[i].num}-";
        //    if (Choices[i].num != i)
        //    {
        //        //Debug.LogWarning("Moudle2WarningQuizView ButtonEvent(), Choices idx is wrong, need to check the order");

        //        // 让对应的字符变红
        //        choicesList[i].GetChild(0).Find("Content").GetComponent<Text>().color = new Color(1, 216f / 255f, 0, 1);
        //        isPass = false;
        //    }
        //    else
        //    {
        //        choicesList[i].GetChild(0).Find("Content").GetComponent<Text>().color = Color.white;
        //    }
        //}
        //if (isPass == false)
        //{
        //    warningBox.SetActive(true);
        //    return;
        //}

        //Main.Log.Info(logInfo);

        //Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        //moudle.data.riskResolveSolution = "";
        //for (int i = 1; i < table.childCount; i++)
        //{
        //    moudle.data.riskResolveSolution += table.GetChild(i).GetChild(0).Find("Content").GetComponent<Text>().text + "\n";
        //}
        nextAction?.Invoke();
        Hide();
    }

    public void OnCloseWarningBoxBtnClick()
    {
        warningBox.SetActive(false);
    }

    public void SetQuiz(List<string> choiceList)
    {
        Choices.Clear();
        if (table.childCount > 1)
        {
            for (int i = 1; i < table.childCount; i++)
            {
                Destroy(table.GetChild(i).gameObject);
            }
        }


        List<WarningChoices> tempList = new List<WarningChoices>();
        for (int i = 0; i < choiceList.Count; i++)
        {
            tempList.Add(new WarningChoices(i, choiceList[i]));
        }

        List<int> tempNumList = new List<int>();
        while (tempNumList.Count < choiceList.Count)
        {
            int num = Random.Range(0, choiceList.Count);
            if (!tempNumList.Contains(num))
                tempNumList.Add(num);
        }

        choicesList.Clear();
        for (int i = 0; i < tempNumList.Count; i++)
        {
            Choices.Add(tempList[tempNumList[i]]);

            GameObject choiceObj = Instantiate(choice.gameObject);
            choiceObj.SetActive(true);
            choiceObj.transform.SetParent(table);
            choiceObj.transform.SetLocalPositionZ(0);
            choiceObj.transform.localScale = Vector3.one;
            choiceObj.transform.GetChild(0).Find("Content").GetComponent<Text>().text = tempList[tempNumList[i]].content;

            //Choices[i].SetChoice(Choices[i].num, Choices[i].content, choiceObj.transform.GetChild(0).Find("Content").GetComponent<Text>());

            choiceObj.transform.GetChild(0).Find("Num").GetComponent<Text>().text = (i + 1).ToString();
            choiceObj.transform.GetChild(0).Find("Up").gameObject.SetClick(UpAction);
            choiceObj.transform.GetChild(0).Find("Down").gameObject.SetClick(DownAction);

            choicesList.Add(choiceObj.transform);
        }
    }

    void UpAction(GameObject obj)
    {
        int num = 1;
        Transform choice = obj.transform.parent.parent;
        for (int i = 1; i < choice.parent.childCount; i++)
        {
            if (choice.parent.GetChild(i) == choice)
            {
                num = i;
                break;
            }
        }

        if (num <= 1)
        {
            return;
        }
        else
        {
            int tempNum = Choices[num - 2].num;
            string tempContent = Choices[num - 2].content;
            Color tempColor = choice.parent.GetChild(num - 1).GetChild(0).Find("Content").GetComponent<Text>().color;

            Choices[num - 2] = new WarningChoices(Choices[num - 1].num, Choices[num - 1].content);
            Choices[num - 1] = new WarningChoices(tempNum, tempContent);
            //Choices[num - 2].SetChoice(Choices[num - 1].num, Choices[num - 1].content);
            //Choices[num - 1].SetChoice(tempNum, tempContent);
            //Choices[num - 2].SetChoice(tempNum, tempContent);

            // 当前的
            choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().text = Choices[num - 1].content;

            // 上一个
            choice.parent.GetChild(num - 1).GetChild(0).Find("Content").GetComponent<Text>().text = Choices[num - 2].content;

            // 变色
            choice.parent.GetChild(num - 1).GetChild(0).Find("Content").GetComponent<Text>().color =
                choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().color;
            choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().color = tempColor;

            string logInfo = "";
            for (int i = 0; i < Choices.Count; i++)
            {
                logInfo += $"{Choices[i].num}-";
            }
            Main.Log.Info(logInfo);
        }
    }

    void DownAction(GameObject obj)
    {
        int num = 1;
        Transform choice = obj.transform.parent.parent;
        for (int i = 0; i < choice.parent.childCount; i++)
        {
            if (choice.parent.GetChild(i) == choice)
            {
                num = i;
                break;
            }
        }

        if (num == Choices.Count)
        {
            return;
        }
        else
        {
            int tempNum = Choices[num].num;
            string tempContent = Choices[num].content;
            Color tempColor = choice.parent.GetChild(num + 1).GetChild(0).Find("Content").GetComponent<Text>().color;

            Choices[num] = new WarningChoices(Choices[num - 1].num, Choices[num - 1].content);
            Choices[num - 1] = new WarningChoices(tempNum, tempContent);
            //Choices[num].SetChoice(Choices[num - 1].num, Choices[num - 1].content);
            //Choices[num].SetChoice(tempNum, tempContent);
            //Choices[num - 1].SetChoice(tempNum, tempContent);

            choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().text = Choices[num - 1].content;
            choice.parent.GetChild(num + 1).GetChild(0).Find("Content").GetComponent<Text>().text = Choices[num].content;

            // 变色
            choice.parent.GetChild(num + 1).GetChild(0).Find("Content").GetComponent<Text>().color =
                choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().color;
            choice.parent.GetChild(num).GetChild(0).Find("Content").GetComponent<Text>().color = tempColor;

            string logInfo = "";
            for (int i = 0; i < Choices.Count; i++)
            {
                logInfo += $"{Choices[i].num}-";
            }
            Main.Log.Info(logInfo);
        }
    }

    private struct WarningChoices
    {
        public int num;
        public string content;

        public WarningChoices(int num, string content)
        {
            this.num = num;
            this.content = content;
        }

        public void SetChoice(int num, string content)
        {
            this.num = num;
            this.content = content;
        }
    }
}
