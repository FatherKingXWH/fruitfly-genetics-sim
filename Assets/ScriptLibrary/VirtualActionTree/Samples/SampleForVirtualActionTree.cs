
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：SampleForVirtualActionTree.cs
* 文件版本：1.0
* 创建时间：2021/05/28 11:20:30
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
//using DG.Tweening;

namespace WisdomTree.Xuxiaohao.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class SampleForVirtualActionTree : MonoBehaviour
    {
        private void OnGUI()
        {
            if (GUILayout.Button("Test"))
            {
                Test();
            }
            if (GUILayout.Button("WhenAll"))
            {
                WhenAll();
            }
        }
       

        void WhenAll()
        {
            VirtualActionTree one = new VirtualActionTree("1",
                (execute) => { Delay(1, execute, "1执行"); },
                (enter) => { Delay(0, enter, "1进入"); },
                (exit) => { Delay(1, exit, "1离开"); }
                );
            VirtualActionTree two = new VirtualActionTree("2", (execute) => { Delay(2, execute, "2执行"); });

            VirtualActionTree three = new VirtualActionTree("3");
            three.SetExecuteAction(DelayExecute);
            three.SetEnterAction((enter) => { Delay(0, enter, "3进入"); });
            three.SetExitAction((exit) => { Delay(3, exit, "3退出"); });
            VirtualActionTree four = new VirtualActionTree("4", null, (enter) => { Delay(0, enter, "4进入"); }, null);
            VirtualActionTree five = new VirtualActionTree("5", null, (enter) => { Delay(0, enter, "5进入"); }, (exit) => { Delay(5, exit, "5离开"); });

            VirtualActionTree whenAll = VirtualActionTree.WhenAll("sss", one, two, three, four, five);
            whenAll.onExit = (exit) => { Debug.LogError("WhenAllExit"); exit?.Invoke(); };
            whenAll.Enter();
        }

        void Test()
        {
            VirtualActionTree root = new VirtualActionTree("root",
                (execute) => { Delay(1, execute, "root执行"); },
                (enter) => { Delay(0, enter, "root执行"); },
                (exit) => { Delay(1, exit, "root离开"); });

            VirtualActionTree one = VirtualActionTree.Creat("1",
                (execute) => { Delay(1, execute, "1执行"); },
                (enter) => { Delay(1, enter, "1进入"); },
                (exit) => { Delay(1, exit, "1离开"); }
                );
            VirtualActionTree two = VirtualActionTree.Creat("2", (execute) => { Delay(2, execute, "2执行"); });

            VirtualActionTree three = new VirtualActionTree("3");
            three.SetExecuteAction((execute) => { Delay(3, execute, "3执行"); });
            three.SetEnterAction((enter) => { Delay(3, enter, "3进入"); });
            three.SetExitAction((exit) => { Delay(3, exit, "3退出"); });
            VirtualActionTree four = new VirtualActionTree("4", null, (enter) => { Delay(4, enter, "4进入"); }, null);
            VirtualActionTree five = new VirtualActionTree("5", null, null, (exit) => { Delay(5, exit, "5离开"); });
            VirtualActionTree six = new VirtualActionTree("6");

            VirtualActionTree virtualActionTree = new VirtualActionTree("virtualActionTree");
            virtualActionTree.onExecute = (execute) => { Delay(1, execute, "virtualActionTree执行"); };
            virtualActionTree.onEnter = (enter) => { Delay(0, enter, "virtualActionTree进入"); };
            virtualActionTree.onExit = (exit) => { Delay(1, exit, "virtualActionTree离开"); };
            virtualActionTree.Add(one);
            virtualActionTree.Add(two);
            virtualActionTree.Add(three);
            virtualActionTree.Add(four);
            virtualActionTree.Add(five);
            virtualActionTree.Add(six);

            //root.Add(one);
            //root.Add(two);
            //root.Add(three);
            //root.Add(VirtualActionTree);//这样调用子节点内的父节点会变化，最终效果不对，有重复事件时 需要重新实例化 
            //root.Add(one);

            root.Add(new VirtualActionTree(one));
            root.Add(new VirtualActionTree(two));
            root.Add(new VirtualActionTree(three));
            root.Add(virtualActionTree);
            root.Add(new VirtualActionTree(one));
            root.Enter();

        }
        void Delay(float time, Action next, string info)
        {
            DelayedCall(time, () =>
            {
                Debug.Log(info + Time.time);
                next?.Invoke();
            });
        }
        void DelayExecute(Action next)
        {
            DelayedCall(3, () =>
            {
                Debug.Log("3执行" + Time.time);
                next?.Invoke();
            });
        }
        void DelayedCall(float time, Action action)
        {
            // DOVirtual.DelayedCall(time,new TweenCallback( action));
            StartCoroutine(Wait(time, action));

        }
        IEnumerator Wait(float time, Action action)
        {
            yield return new WaitForSeconds(time);
            action?.Invoke();
        }
    }

}