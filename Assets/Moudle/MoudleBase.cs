using SK.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using WisdomTree.Xuxiaohao.Function;

/// <summary>
/// 模块流程控制的基类
/// </summary>
public class MoudleBase : MonoBehaviour
{
    protected List<VirtualActionTree> actionTreeList = new List<VirtualActionTree>();
    protected int index;
    protected int talkIndex;
    protected Action updateAction;

    protected virtual void Start()
    {
        StartLab();
    }

    protected virtual void Update()
    {
        updateAction?.Invoke();
    }

    /// <summary>
    /// 调试跳步起始 index。基类保持 0 —— Module1 只有 3 个 Action，
    /// 任何跳步值都会让它第一次 NextAction 就直接 EndExam 跳回菜单。
    /// 只有 Moudle2 override 这个值（编辑器专用），打包后恒 0。
    /// </summary>
    protected virtual int DebugStartIndex => 0;

#if UNITY_EDITOR
    /// <summary>
    /// 调试后门：编辑器里勾上后，Module1 未完成也能直接点 Module2，方便跳步测试。
    /// 打包后此字段不存在，闸门必然生效。
    /// </summary>
    public static bool debugBypassMoudle1Gate = false;
#endif

    /// <summary>
    /// Module2 准入判定。打包只看 Module1 完成状态；编辑器里后门可绕过。
    /// </summary>
    public static bool CanEnterMoudle2()
    {
#if UNITY_EDITOR
        if (debugBypassMoudle1Gate) return true;
#endif
        return Main.LabReport != null && Main.LabReport.module1Completed;
    }

    public void StartLab()
    {
        // 发布设置：跳步值必须夹在合法范围内，否则 NextAction 会判越界直接 EndExam。
        // StartLab 先执行 [0]，第一次「下一步」才走到 [index+1]，所以上界留一格 Count-2。
        int maxStart = Mathf.Max(0, actionTreeList.Count - 2);
        index = Mathf.Clamp(DebugStartIndex, 0, maxStart);

        talkIndex = 0;
        actionTreeList[0].onExecute(NextAction);
        Debug.Log("实验开始");
    }

    /// <summary>
    /// 流程走下一步 或者结束
    /// </summary>
    protected virtual void NextAction()
    {
        Main.AudioControl.StopAudio();
        if (index < actionTreeList.Count - 1)
        {
            index++;
            Debug.LogWarning(string.Format("现在是第{0}步:" + actionTreeList[index].onExecute.Method.Name, index + 1));
            actionTreeList[index].onExecute(NextAction);
        }
        else
        {
            EndExam();
        }
    }

    /// <summary>
    /// 用于上一步
    /// </summary>
    protected virtual void BackAction()
    {
        if (index > 0)
        {
            index--;
            Debug.LogWarning(string.Format("现在是第{0}步:" + actionTreeList[index].onExecute.Method.Name, index + 1));
            actionTreeList[index].onExecute(NextAction);
        }
    }

    /// <summary>
    /// 结束事件
    /// </summary>
    protected virtual void EndExam()
    {
        Main.Log.Info(GetType().Name + "结束");
    }

    /// <summary>
    /// 查找物体下该名称的物体 请注意有同名物体谁层级靠前则返回谁
    /// </summary>
    protected Transform FindChild(Transform tf, string name)
    {
        foreach (var temp in tf.GetComponentsInChildren<Transform>(true))
        {
            if (temp.name == name)
            {
                return temp;
            }
        }
        return null;
    }

    /// <summary>
    /// 监听事件 高亮并点击
    /// </summary>
    protected virtual void CheckClick(Transform tf, Action action, bool isHighLight = true)
    {
        if (isHighLight)
        {
            HighlighterManager.Instance.OpenHighlighterConstant(tf.gameObject);
        }
        tf.gameObject.SetClick(delegate
        {
            HighlighterManager.Instance.CloseHighlighterConstant(tf.gameObject);
            action?.Invoke();
            tf.gameObject.SetClick(null);
        });
    }
}
