using SK.Framework.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TaskView : UIView
{
    private List<Toggle> TaskList = new List<Toggle>();
    public Transform ToggleParent;
    private int index = 0;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        for (int i = 0; i < ToggleParent.childCount; i++)
        {
            Toggle toggle = ToggleParent.GetChild(i).GetComponent<Toggle>();
            if (toggle)
            {
                TaskList.Add(toggle);
            }
        }
    }

    public void DoNext()
    {
        index++;
        if (index < TaskList.Count)
        {
            TaskList[index].isOn = true;
        }
        else
        {
            index = TaskList.Count - 1;
        }
    }

    public void DoBack()
    {
        index--;
        if (index >= 0)
        {
            TaskList[index].isOn = true;
        }
        else
        {
            index = 0;
        }
    }

    public void SetIndex(int index)
    {
        TaskList[index].isOn = true;
    }
}
