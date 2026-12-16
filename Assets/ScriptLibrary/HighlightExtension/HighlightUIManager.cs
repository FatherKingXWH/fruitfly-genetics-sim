/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：HighlightUIManager.cs
* 文件版本：1.0
* 创建时间：2020/11/24 01:11:01
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/

using UnityEngine;

namespace WisdomTree.Xuxiaohao.Function
{
    [RequireComponent(typeof(UIHighlighterArrow))]
    /// <summary>
    /// UI高亮组件，单例，形式为手指箭头，需要配合UIHighlighterArrow.cs
    /// </summary>
    public class HighlightUIManager : MonoSingleton<HighlightUIManager>
    {

        //public Color uiHighlightColor;
        //public Gradient gradient;
        public void OpenUIHighlighterTween(RectTransform go)
        {
            go.OpenUIHighlight(/*uiHighlightColor*/);
        }
        public void CloseUIHighlighterTween(RectTransform go)
        {
            go.CloseUIHighlight();
        }
#if UNITY_EDITOR
        #region Test
        public RectTransform testGraphic;
        [ContextMenu("Open")]
        void Open()
        {
            testGraphic.OpenUIHighlight();
        }
        [ContextMenu("Close")]
        void Close()
        {
            testGraphic.CloseUIHighlight();

        }
        #endregion
#endif
    }
    public static class HighlightUIExpand
    {
        public static UIHighlighter GetUIHighlighter(RectTransform go)
        {
            UIHighlighter highlighter = go.GetComponent<UIHighlighter>();
            if (highlighter == null)
            {
                highlighter = go.gameObject.AddComponent<UIHighlighter>();
                //  highlighter.InitSet();
            }
            return highlighter;
        }
        public static UIHighlighter GetUIHighlighter(GameObject go)
        {
            UIHighlighter highlighter = go.GetComponent<UIHighlighter>();
            if (highlighter == null)
            {
                highlighter = go.gameObject.AddComponent<UIHighlighter>();
                //  highlighter.InitSet();
            }
            return highlighter;
        }
        public static void OpenHighlightTween(this RectTransform go, Gradient colorGradient)
        {
            UIHighlighter highlighter = GetUIHighlighter(go);
            // highlighter.gradient = colorGradient;
            highlighter.OpenHighlightGradient();
        }

        public static void OpenUIHighlight(this RectTransform go/*, Color color*/)
        {
            UIHighlighter highlighter = GetUIHighlighter(go);
            //  highlighter.SetShadowColor(color);
            highlighter.OpenHighlight();
        }
        public static void CloseUIHighlight(this RectTransform go)
        {
            UIHighlighter highlighter = GetUIHighlighter(go);
            highlighter.CloseHighlight();
        }
        public static void OpenUIHighlight(this GameObject go/*, Color color*/)
        {
            UIHighlighter highlighter = GetUIHighlighter(go);
            //  highlighter.SetShadowColor(color);
            highlighter.OpenHighlight();
        }
        public static void CloseUIHighlight(this GameObject go)
        {
            UIHighlighter highlighter = GetUIHighlighter(go);
            highlighter.CloseHighlight();
        }
    }
}

