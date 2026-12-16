
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：VirtualActionTree.cs
* 文件版本：1.0.2
* 创建时间：2021/05/28 11:19:08
* 作者名称：Xuxiaohao
* 文件描述：虚拟树结构调用事件，便于链式触发顺序逻辑，是对ActionBase（WanJianFei）的修改，放弃部分功能，相当于异步调用版本，可自己控制Next和Exit的时机
* 1.0.2:增加WhenAll方法
* 1.0.3:增加onExecute事件，方便用onEnter在事件执行前做一些类似同步事件的操作
* 目前问题：缺少cancel, 节点复制时不是递归子节点复制，只支持单级复制
*****************************************************/

using UnityEngine;
using System.Collections.Generic;
using System;

namespace WisdomTree.Xuxiaohao.Function
{
    /// <summary>
    /// 虚拟树结构调用事件，便于链式触发顺序逻辑,执行顺序为： onEnter=>onExecute=>子节点执行完毕=>onExit
    /// </summary>
    public class VirtualActionTree
    {
        /// <summary>
        /// 标识，查找用
        /// </summary>
        public string ID { set; get; }
        /// <summary>
        /// 概述
        /// </summary>
        public string summay;
        /// <summary>
        /// 子节点列表，顺序存储
        /// </summary>
        private List<VirtualActionTree> children = new List<VirtualActionTree>();
        /// <summary>
        /// 父节点
        /// </summary>
        public VirtualActionTree parent { get; protected set; }
        private int currentIndex;//当前指向的子事件索引
        /// <summary>
        /// 进入执行时的事件，Next触发
        /// </summary>
        public Action<Action> onEnter;
        /// <summary>
        /// 执行时的事件，Next触发
        /// </summary>
        public Action<Action> onExecute;
        /// <summary>
        /// 离开时执行事件，事件链下一步的触发
        /// </summary>
        public Action<Action> onExit;

        public static VirtualActionTree None
        {
            get => new VirtualActionTree("", null, null,null);
        }
        #region 构造函数
        /// <summary>
        /// 构造函数
        /// </summary>
        public VirtualActionTree(string id, string summay = "")
        {
            ID = id;
            this.summay = summay;
            parent = null;

        }
        //public Action<Action> AsAction()
        //{ 
        
        //}
        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="id">id</param>
        /// <param name="onEnter">进入事件并最后启动下一步,null时会立刻执行触发</param>
        /// <param name="onExit">离开事件并推进父节点的下一步，null时会立刻执行触发</param>
        /// <param name="summay">概述</param>
        public VirtualActionTree(string id, Action<Action> onExecute, Action<Action> onEnter, Action<Action> onExit, string summay = "")
        {
            this.ID = id;
            this.onEnter = onEnter;
            this.onExecute = onExecute;
            this.onExit = onExit;
            this.summay = summay;
        }
        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="id">id</param>
        /// <param name="onEnter">进入事件并最后启动下一步,null时会立刻执行触发</param>
        /// <param name="onExit">离开事件并推进父节点的下一步，null时会立刻执行触发</param>
        /// <param name="summay">概述</param>
        public VirtualActionTree(string id, Action<Action> onExecute, string summay = "")
        {
            this.ID = id;
            this.onExecute = onExecute;
            this.summay = summay;
        }
        /// <summary>
        /// 复制一个节点
        /// </summary>
        /// <param name="virtualAction"></param>
        public VirtualActionTree(VirtualActionTree virtualAction)
        {
            this.ID = virtualAction.ID;
            this.summay = virtualAction.summay;
            this.onEnter = virtualAction.onEnter;
            this.onExecute = virtualAction.onExecute;
            this.onExit = virtualAction.onExit;
        }
        /// <summary>
        /// 复制一个节点并重写id
        /// </summary>
        /// <param name="id"></param>
        /// <param name="virtualAction"></param>
        public VirtualActionTree(string id, VirtualActionTree virtualAction)
        {
            this.ID = id;
            this.onEnter = virtualAction.onEnter;
            this.onExecute = virtualAction.onExecute;
            this.onExit = virtualAction.onExit;
        }
       
        #endregion

        #region 创建与复制
        /// <summary>
        /// 创建一个新的事件节点
        /// </summary>
        /// <param name="id"></param>
        /// <param name="onExecute">事件执行，,null时会立刻执行触发</param>
        /// <param name="onEnter">进入事件开始时事件并最后启动下一步,null时会立刻执行触发</param>
        /// <param name="onExit">离开时事件并推进父节点的下一步，null时会立刻执行触发</param>
        /// <param name="summay">概述</param>
        /// <returns></returns>       
        public static VirtualActionTree Creat(string id, Action<Action> onExecute, Action<Action> onEnter=null, Action<Action> onExit=null, string summay = "")
        {
            return new VirtualActionTree(id, onEnter, onExecute, onExit, summay);
        }
        public static VirtualActionTree CopyWithoutchildren(VirtualActionTree virtualAction)
        {
            return new VirtualActionTree(virtualAction);
        }
        #endregion

        #region 外部触发调用
        public VirtualActionTree SetEnterAction(Action<Action> onEnter)
        {
            this.onEnter = onEnter;
            return this;
        }
        public VirtualActionTree SetExitAction(Action<Action> onExit)
        {
            this.onExit = onExit;
            return this;
        }
        public VirtualActionTree SetExecuteAction(Action<Action> onExecute)
        {
            this.onExecute = onExecute;
            return this;
        }

        public VirtualActionTree SetEvent(Action<Action> onExecute,Action<Action> onEnter, Action<Action> onExit)
        {
            this.onEnter = onEnter;
            this.onExecute = onExecute;
            this.onExit = onExit;
            return this;
        }

        /// <summary>
        /// 注册事件
        /// </summary>
        /// <param name="action"></param>
        public void Add(VirtualActionTree action)
        {
            children.Add(action);
            action.parent = this;
        }
        /// <summary>
        /// 添加到父节点
        /// </summary>
        /// <param name="action"></param>
        public VirtualActionTree AppendToParent(VirtualActionTree parentAction)
        {
            parentAction.children.Add(this);
            this.parent = parentAction;
            return this;
        }
        /// <summary>
        /// 进入事件
        /// </summary>
        public virtual void Enter()
        {
            currentIndex = -1;
            OnExecute();
        }
        #endregion

        #region 内部

        protected virtual void OnExecute()
        {
            if (onEnter == null)
            {
                Execute();
            }
            else if (onEnter != null)
            {
                this.onEnter(this.Execute);
            }
           
        }
        /// <summary>
        /// 执行
        /// </summary>
        void Execute()
        {
            if (onExecute == null)
            {
                Next();
            }
            else if (onExecute != null)
            {
                this.onExecute(this.Next);
            }
            isExecuted = true;
        }

        /// <summary>
        /// 进行下一步
        /// </summary>
        protected void Next()
        {
            if (parent != null)
            {
                if (parent.children.Count > 0)
                {
                    int idx = parent.children.IndexOf(this);
                    parent.currentIndex = idx;
                }
                //  parent.stack.Push(this);
            }

            if (currentIndex < children.Count - 1)
            {
                currentIndex++;
                ExecuteChild();
            }
            else
            {
                Exit();
            }
        }
        /// <summary>
        /// 执行当前指向的子事件
        /// </summary>
        protected void ExecuteChild()
        {
            var cur = children[currentIndex];
            int idx = children.IndexOf(cur);
            currentIndex = idx;
            cur.Enter();

        }
        /// <summary>
        /// 退出事件
        /// </summary>
        public void Exit()
        {
            OnExit(ParentNext);
        }
        protected virtual void OnExit(Action action)
        {
            if (onExit != null)
            {
                onExit(action);
            }
            else
            {
                action?.Invoke();
            }
        }
        protected virtual void OnUndo(Action action)
        {
        }

        void ParentNext()
        {
            if (parent != null)
                parent.Next();
        }

        public void ClearStateAndEnter()
        {
            currentIndex = -1;
        }

        #endregion

        #region 查找
        /// <summary>
        /// 获得根事件
        /// </summary>
        /// <returns></returns>
        public VirtualActionTree GetRoot()
        {
            VirtualActionTree tempParent = this;

            while (tempParent.parent != null)
            {
                tempParent = tempParent.parent;
            }

            return tempParent;
        }

        /// <summary>
        /// 获取指定父事件
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public VirtualActionTree GetParent(string id)
        {
            if (parent == null)
            {
                return null;
            }

            if (parent.ID == id)
            {
                return parent;
            }
            else
            {
                return parent.GetParent(id);
            }
        }

        /// <summary>
        /// 根据序号获取兄弟事件
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public VirtualActionTree GetBrother(int index)
        {
            if (index < 0 || index > parent.children.Count - 1)
                return null;

            return parent.children[index];
        }

        /// <summary>
        /// 根据ID获取兄弟事件
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public VirtualActionTree GetBrother(string id)
        {
            foreach (var brother in parent.children)
            {
                if (brother != this && brother.ID == id)
                    return brother;
            }

            return null;
        }

        /// <summary>
        /// 获取该事件在父事件中的索引，若没有父物体则返回-1
        /// </summary>
        /// <returns></returns>
        public int GetIndexOfParent()
        {
            if (parent == null)
                return -1;

            return parent.children.IndexOf(this);
        }

        /// <summary>
        /// 获取指定子事件
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public VirtualActionTree GetChild(string id)
        {
            foreach (var sub in children)
            {
                if (sub.ID == id)
                {
                    return sub;
                }
                else if (sub.children.Count > 0)
                {
                    VirtualActionTree temp = sub.GetChild(id);
                    if (temp != null)
                        return temp;
                }
            }
            return null;
        }

        #endregion

        #region 撤销功能
        // public Stack<VirtualActionTree> stack = new Stack<VirtualActionTree>();
        public bool isExecuted = false;
        public Action onReset;
        public void ResetAll()
        {
            List<VirtualActionTree> needToReset = PreorderTraversalExecuted(this);
            for (int i = 0; i < needToReset.Count; i++)
            {
                needToReset[i].ResetMe();
            }
        }
        public void ResetMe()
        {
            onReset?.Invoke();
            isExecuted = false;
        }

        /// <summary>
        /// 深度遍历
        /// </summary>
        /// <param name="root"></param>
        /// <returns></returns>
        public static List<VirtualActionTree> PreorderTraversal(VirtualActionTree root)
        {
            //返回的list
            List<VirtualActionTree> forReturn = new List<VirtualActionTree>();
            if (root == null) return forReturn;
            //定义一个栈
            var stackTemp = new Stack<VirtualActionTree>();
            //在栈的顶部插入根节点
            stackTemp.Push(root);
            while (stackTemp.Count > 0)
            {
                //移除栈顶部的对象
                var curNode = stackTemp.Pop();
                //将该对象add至返回的list中
                forReturn.Add(curNode);
                if (curNode.children != null)
                {
                    for (var i = curNode.children.Count - 1; i >= 0; i--)
                        stackTemp.Push((VirtualActionTree)curNode.children[i]);
                }
            }
            return forReturn;
        }


        /// <summary>
        /// 直接强行遍历，返回需要重置的
        /// </summary>
        /// <param name="root"></param>
        /// <returns></returns>
        public static List<VirtualActionTree> PreorderTraversalExecuted(VirtualActionTree root)
        {
            List<VirtualActionTree> forReturn = new List<VirtualActionTree>();
            if (root == null) return forReturn;
            var stackTemp = new Stack<VirtualActionTree>();
            stackTemp.Push(root);
            while (stackTemp.Count > 0)
            {
                var curNode = stackTemp.Pop();
                if (curNode.isExecuted)
                {
                    forReturn.Add(curNode);
                }
                if (curNode.children != null)
                {
                    for (var i = curNode.children.Count - 1; i >= 0; i--)
                        stackTemp.Push((VirtualActionTree)curNode.children[i]);
                }
            }
            forReturn.Reverse();
            return forReturn;
        }

        /// <summary>
        /// 获取最后事件的前一个事件
        /// </summary>
        /// <returns></returns>
        private VirtualActionTree GetPrevious()
        {
            //如果没有父事件，则是根事件
            if (this.parent == null)
            {
                return null;
            }
            //有父事件，则返回前一个兄弟事件的最后一个子事件，
            //若兄弟事件没有子事件，则直接返回兄弟事件，
            //若当前是父事件的第一个子事件，则返回父事件
            else
            {
                this.parent.currentIndex--;
                if (this.parent.currentIndex == -1)
                {
                    return this.parent;
                }
                else
                {
                    VirtualActionTree brother = this.parent.children[this.parent.currentIndex];
                    if (brother.children.Count != 0)
                    {
                        return brother.children[brother.children.Count - 1];
                    }
                    else
                    {
                        return brother;
                    }
                }
            }
        }

        ///// <summary>
        ///// 撤销，返回至上一步骤
        ///// </summary>
        //public static void Undo()
        //{
        //    //如果上一个事件为空，则没有进入任何事件，不执行
        //    if (lastAction == null)
        //        return;

        //    //如果是根事件且未完成，表示还没有执行下面的事件，则直接返回，不做撤销
        //    if (lastAction.parent == null && !lastAction.complete)
        //        return;

        //    //执行最后事件的返回，恢复数据
        //    lastAction.OnUndo();

        //    //获取上一个事件
        //    VirtualActionTree preAction = lastAction.GetPrevious();

        //    //恢复上一个事件
        //    preAction.OnUndo();

        //    //执行上一个事件的Enter
        //    preAction.Enter();
        //}

        //public static void UndoTo(string id)
        //{
        //    //如果上一个事件为空，则没有进入任何事件，不执行
        //    if (lastAction == null)
        //        return;

        //    //如果是根事件且未完成，表示还没有执行下面的事件，则直接返回，不做撤销
        //    if (lastAction.parent == null && !lastAction.complete)
        //        return;

        //    //检查id是否有效
        //    if (lastAction.GetRoot().GetChild(id) == null)
        //        return;

        //    //执行最后事件的返回，恢复数据
        //    lastAction.OnUndo();

        //    //从当前事件往前找，同时执行撤销逻辑，知道找到指定事件
        //    do
        //    {
        //        lastAction = lastAction.GetPrevious();
        //        lastAction.OnUndo();
        //    } while (lastAction.ID != id);

        //    //进入指定事件
        //    lastAction.Enter();
        //}

        #endregion

        #region 运行中参数调用传递（ex:评分）
        /// <summary>
        /// 评分方法，返回一个百分比 全对为1，全错为0
        /// </summary>
        public Action<float> onJudgePercentage;
        /// <summary>
        /// 向外传递参数
        /// </summary>
        public Action<string, string> onParameterTransfer;

        void JudgeTest()
        {
            VirtualActionTree virtualActionTree = new VirtualActionTree("");
            virtualActionTree.onJudgePercentage = (p) =>
            {
                Debug.Log($"该步骤得分为{p * 10}");
            };
            virtualActionTree.onEnter = onEnter =>
            {
                Check(onEnter, virtualActionTree.onJudgePercentage);
            };
            void Check(Action onEnter, Action<float> onJudge)
            {
                bool isRight = true | false;
                if (isRight)
                {
                    onJudge?.Invoke(1);
                }
                else
                {
                    onJudge?.Invoke(0);
                }
                onEnter?.Invoke();
            }
        }
        #endregion

        #region 拓展
        /// <summary>
        /// 添加几个虚拟事件节点，同时并行运行，并且在所有的事件完成后 再退出
        /// </summary>
        /// <param name="id"></param>
        /// <param name="virtualActionTrees"></param>
        /// <returns></returns>
        public static VirtualActionTree WhenAll(string id, params VirtualActionTree[] virtualActionTrees)
        {
            VirtualActionTree res = new VirtualActionTree(id);
            List<bool> completeTags = new List<bool>(virtualActionTrees.Length);
            res.onEnter = OnWhenAllEnter;
            void OnWhenAllEnter(Action onNext)
            {
                for (int i = 0; i < virtualActionTrees.Length; i++)
                {
                    completeTags.Add(false);
                }
                List<VirtualActionTree> virParents = new List<VirtualActionTree>(virtualActionTrees.Length);
                for (int i = 0, len = virtualActionTrees.Length; i < len; i++)
                {
                    int index = i;
                    VirtualActionTree item = virtualActionTrees[i];
                    VirtualActionTree itemVirParent = new VirtualActionTree("itemVirParent" + i.ToString());//给每个节点添加虚拟父节点
                    itemVirParent.Add(item);
                    virParents.Add(itemVirParent);
                    //Action<Action> exit = item.onExit;
                    itemVirParent.onExit += AddExitEx;//给每个虚拟父节点添加结束事件
                    //给每个并行事件退出
                    void AddExitEx(Action obj)
                    {
                        completeTags[index] = true;
                        CheckAll(onNext);//检测是否全部做完
                        itemVirParent.onExit -= AddExitEx;//每个虚拟父节点结束后去掉结束事件
                    }
                }
                for (int i = 0, len = virParents.Count; i < len; i++)
                {
                    virParents[i].Enter();
                }
                void CheckAll(Action onEnd)
                {
                    for (int i = 0; i < completeTags.Count; i++)
                    {
                        if (completeTags[i] == false)
                        {
                            return;
                        }
                    }
                    onEnd?.Invoke();
                    for (int i = 0, len = virParents.Count; i < len; i++)
                    {
                        virParents[i]=null;
                    }
                    virParents = null;
                }
            }
            //检查所有的步骤是否都做完，做完了调用退出事件
            return res;
        }
        #endregion
    }
}
