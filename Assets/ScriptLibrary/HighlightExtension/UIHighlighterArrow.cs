/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：UIHighlighterArrow.cs
* 文件版本：1.0
* 创建时间：2020/11/24 01:11:01
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections.Generic;
namespace WisdomTree.Xuxiaohao.Function
{
    public class UIHighlighterArrow : MonoSingleton<UIHighlighterArrow>
    {
        public UIPool uIPool = new UIPool();
        public Transform viewBoxRoot;
        public List<GameObject> itemUIs = new List<GameObject>();
        public Dictionary<GameObject, GameObject> arrows = new Dictionary<GameObject, GameObject>();
        public ArrowModeSettingBase arrowModeSetting ;
        /// <summary>
        /// Editor状态下调整UIArrow设置
        /// </summary>
        public ArrowMode arrowMode = ArrowMode.MidCenter;
        public override void Init()
        {
            switch (arrowMode)
            {
                case ArrowMode.MidCenter:
                    arrowModeSetting = new MidCenterArrowMode();
                    break;
                case ArrowMode.LeftCenter:
                    arrowModeSetting = new LeftCenterArrowMode();
                    break;
                default:
                    break;
            }

            uIPool.prefab = Resources.Load<GameObject>(arrowModeSetting.GetArrowPath());
            if (viewBoxRoot == null)
            {
                Canvas canvas = GameObject.FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    viewBoxRoot = canvas.transform;
                }
            }
        }
        /// <summary>
        /// 添加元素
        /// </summary>
        /// <param name="info"></param>
        public virtual GameObject Add(GameObject target)
        {
            GameObject go;

            if (arrows.TryGetValue(target, out go) && go != null)
            {
                return go;
            }

            go = uIPool.Pop();
            go.transform.localScale = Vector3.one;
            go.transform.SetParent(viewBoxRoot);
            go.SetActive(true);
            arrows[target] = go;
            itemUIs.Add(go);
            return go;
        }
        /// <summary>
        /// 移除元素
        /// </summary>
        /// <param name="info"></param>
        public void Remove(GameObject target)
        {
            GameObject ui;
            if (arrows.TryGetValue(target, out ui) && ui != null)
            {
                uIPool.Push(ui.gameObject);
                ui.transform.position = Vector3.zero;
                itemUIs.Remove(ui);
                ui.SetActive(false);
            }
            arrows.Remove(target);
        }

        public void ClearMuisInLibrary()
        {
            for (int i = 0; i < itemUIs.Count; i++)
            {
                GameObject item = itemUIs[i];
                if (!item) return;
                uIPool.Push(item.gameObject);

            }
            itemUIs.Clear();
        }

    }
    /// <summary>
    /// 指向目标物体的指针设置
    /// </summary>
    public abstract class ArrowModeSettingBase
    {
        /// <summary>
        /// Arrow的预制体路径（完整路径）
        /// </summary>
        /// <returns></returns>
        public abstract string GetArrowPath();
        /// <summary>
        /// 所指目标体的目标点在屏幕的坐标
        /// </summary>
        /// <param name="targetTransform"></param>
        /// <param name="targetRectTransform"></param>
        /// <param name="canvas"></param>
        /// <returns></returns>
        public abstract Vector2 GetTargetPointScreenPos(Transform targetTransform, RectTransform targetRectTransform, Canvas canvas);
    }
    /// <summary>
    /// 指向目标物体中心
    /// </summary>
    public class MidCenterArrowMode : ArrowModeSettingBase
    {
        public string path = "UIHighlight/ArrowMidCenter";
        public override string GetArrowPath()
        {
            return path;
        }
        /// <summary>
        /// 提示手在目标正中心显示
        /// </summary>
        /// <param name="target"></param>
        /// <param name="canvas"></param>
        /// <returns></returns>
        public override Vector2 GetTargetPointScreenPos(Transform targetTransform, RectTransform targetRectTransform, Canvas canvas)
        {
            if (targetRectTransform != null && canvas != null)
            {
                if (canvas.renderMode == RenderMode.WorldSpace)
                {
                    screenPos = Camera.main.WorldToScreenPoint(targetTransform.position);
                }
                else
                {
                    screenPos = RectTransformUtility.WorldToScreenPoint(null, targetTransform.position);
                }
            }
            else
            {
                screenPos = Camera.main.WorldToScreenPoint(targetTransform.position);
            }
            return screenPos;
        }
        Vector2 screenPos;


    }
    /// <summary>
    /// 指向目标物体左边中心
    /// </summary>
    public class LeftCenterArrowMode : ArrowModeSettingBase
    {
        public string path = "UIHighlight/ArrowLeftCenter";
        public override string GetArrowPath()
        {
            return path;
        }
        public override Vector2 GetTargetPointScreenPos(Transform targetTransform, RectTransform targetRectTransform, Canvas canvas)
        {

            if (targetRectTransform != null && canvas != null)
            {
                targetRectTransform.GetWorldCorners(corners);
                leftCenter = new Vector2(corners[0].x, (corners[0].y + corners[1].y) / 2);
                if (canvas.renderMode == RenderMode.WorldSpace)
                {
                    screenPos = Camera.main.WorldToScreenPoint(leftCenter);
                }
                else
                {
                    screenPos = RectTransformUtility.WorldToScreenPoint(null, leftCenter);
                }
            }
            else
            {
                screenPos = Camera.main.WorldToScreenPoint(targetTransform.position);
            }
            return screenPos;
        }
        Vector3[] corners = new Vector3[4];
        Vector2 screenPos;
        Vector2 leftCenter;

    }
    public enum ArrowMode
    {
        MidCenter = 0,
        LeftCenter = 1
    }
}
