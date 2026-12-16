using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2WorkerFinalView : UIView
{
    public Button nextButton;
    public GameObject person;
    public Transform table;
    private Action nextAction;
    public Button upButton;
    public Button downButton;

    string[] surnames = new string[]
    {
        "赵", "钱", "孙", "李", "周", "吴", "郑", "王",
        "冯", "陈", "褚", "卫", "蒋", "沈", "韩", "杨",
        "朱", "秦", "尤", "许"
    };

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
        {
            nextButton = GetComponentInChildren<Button>();
        }

        nextButton.onClick.AddListener(ButtonEvent);
        upButton.gameObject.SetClick(DoShowWorker);
        downButton.gameObject.SetClick(DoShowWorker);
    }

    private int pageIdx = 0;
    void DoShowWorker(GameObject obj)
    {
        if (obj.name == "Add")
        {
            if (pageIdx + 1 > (workers.Count - 1) / 4)
            {
                Debug.LogWarning("页数已达最大值");
                return;
            }

            pageIdx++;
        }
        else
        {
            if (pageIdx - 1 < 0)
            {
                Debug.LogWarning("页数已达最小值");
                return;
            }

            pageIdx--;
        }

        //if (pageIdx > workers.Count / 4)
        //{
        //    pageIdx = workers.Count / 4 - 1;
        //}

        //if (pageIdx < 0)
        //{
        //    pageIdx = 0;
        //}

        ShowWorker();
    }

    protected virtual void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    private List<Worker> workers;
    public void SetTable(List<Worker> workers)
    {
        this.workers = workers;
        int count = workers.Count <= 4 ? workers.Count : 4;

        // 修复：清空 table 旧内容，防止重复调用 SetTable 时卡片累积溢出（超过4张）
        for (int i = 0; i < table.childCount; i++)
        {
            Destroy(table.GetChild(i).gameObject);
        }

        for (int i = 0; i < count; i++)
        {
            GameObject worker = Instantiate(person);
            worker.SetActive(true);
            worker.transform.SetParent(table);
            worker.transform.SetLocalPositionZ(0);
            worker.transform.localScale = Vector3.one;

            worker.transform.Find("Name").GetComponent<Text>().text = workers[i].name;
            worker.transform.Find("Head").GetComponent<Image>().sprite = Main.DataManager.specialAtlas.GetSprite($"{workers[i].sex}{workers[i].age[0]}{workers[i].age[1]}");

            // 计算保险费（反馈第27条：保险金额为月保险金额）
            workers[i].premiumYearly = CaculatePremiumYearly(workers[i].realFundYearly);
            worker.transform.Find("Content").GetComponent<Text>().text = $"年龄：{workers[i].realAge}\n学历：{workers[i].educational}\n税前工资(年)：{workers[i].realFundYearly}\n保险金额(月)：{workers[i].premiumYearly}";
        }
    }

    /// <summary>
    /// 根据年收入计算年保险费（单位：元）
    /// </summary>
    /// <param name="_realFundYearly">年收入（元）</param>
    /// <returns>年保险费（元）</returns>
    public double CaculatePremiumYearly(float _realFundYearly)
    {
        // 低于2万的情况（表格未涵盖，返回0）
        if (_realFundYearly < 20000f)
            return 0f;

        // 2万（含）~ 5万（不含）
        if (_realFundYearly >= 20000f && _realFundYearly < 50000f)
            return 1202f;

        // 5万（含）~ 8万（不含）
        if (_realFundYearly >= 50000f && _realFundYearly < 80000f)
            return 1566f;

        // 8万（含）~ 12万（不含）
        if (_realFundYearly >= 80000f && _realFundYearly < 120000f)
            return 2350f;

        // 12万（含）~ 30万（不含）
        if (_realFundYearly >= 120000f && _realFundYearly < 300000f)
            return 5059f;

        // 30万（含）~ 50万（不含）
        if (_realFundYearly >= 300000f && _realFundYearly < 500000f)
            return 5059f;

        // 50万（含）及以上
        if (_realFundYearly >= 500000f)
            return 5059f;

        // 理论上不会走到这里，但为了编译通过，返回0
        return 0f;
    }

    void ShowWorker()
    {
        if (workers.Count <= 4)
        {
            return;
        }
        else
        {
            // 老写法
            //workers.Count <= num * 4 + 4 ? workers.Count : num * 4 + 4;

            Debug.Log("ShowWorker() pageIdx: " + pageIdx);
            int count = 1;
            if (workers.Count <= pageIdx * 4 + 4)
            {
                count = workers.Count;
            }
            else
            {
                count = pageIdx * 4 + 4;
            }

            for (int i = 0; i < table.childCount; i++)
            {
                Destroy(table.GetChild(i).gameObject);
            }

            for (int i = pageIdx * 4; i < count; i++)
            {
                GameObject worker = Instantiate(person);
                worker.SetActive(true);
                worker.transform.SetParent(table);
                worker.transform.SetLocalPositionZ(0);
                worker.transform.localScale = Vector3.one;

                worker.transform.Find("Name").GetComponent<Text>().text = workers[i].name;
                worker.transform.Find("Head").GetComponent<Image>().sprite = Main.DataManager.specialAtlas.GetSprite($"{workers[i].sex}{workers[i].age[0]}{workers[i].age[1]}");
                // 计算保险费（反馈第27条：保险金额为月保险金额）
                workers[i].premiumYearly = CaculatePremiumYearly(workers[i].realFundYearly);
                worker.transform.Find("Content").GetComponent<Text>().text = $"年龄：{workers[i].realAge}\n学历：{workers[i].educational}\n税前工资(年)：{workers[i].realFundYearly}\n保险金额(月)：{workers[i].premiumYearly}";
            }
        }
    }
}
