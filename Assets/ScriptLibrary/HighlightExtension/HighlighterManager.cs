/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：HighlighterManager.cs
* 文件版本：1.0
* 创建时间：2020/11/24 01:11:01
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/
using HighlightingSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace WisdomTree.Xuxiaohao.Function
{
    /// <summary>
    /// 高亮类型
    /// </summary>
    public enum HighlightType
    {
        /// <summary>
        /// 3D物体
        /// </summary>
        Gameobject,
        /// <summary>
        /// UI
        /// </summary>
        UIGraphic
    }
    /// <summary>
    /// 物体高亮组件，单例，需在摄像机添加 HighlightingRenderer.cs
    /// </summary>
    public class HighlighterManager : MonoSingleton<HighlighterManager>
    {
        public Gradient gradient = new Gradient() { colorKeys = new GradientColorKey[] { new GradientColorKey(Color.yellow, 0), new GradientColorKey(Color.white, 1) } };
        public Color constantColor = new Color(239 / 255f, 255f / 255f, 0f, 255f);
        public List<Camera> highlightCameras = new List<Camera>();
        public override void Init()
        {
            highlightCameras.TrimExcess();
            if (highlightCameras.Count <= 0)
            {
                Debug.LogWarning("HighlighterManager.highlightCameras==null,Will add Camera.Main to highlightCameras");
                highlightCameras.Add(Camera.main);
            }
            if (highlightCameras.Count == 0)
            {
                Debug.LogError("HighlighterManager.highlightCameras==null !!!");
                return;
            }
            for (int i = 0; i < highlightCameras.Count; i++)
            {
                SetHighlightCamera(highlightCameras[i]);
            }
        }
        public void SetHighlightCamera(Camera camera)
        {
            if (camera.GetComponent<HighlightingRenderer>() == null)
            {
                camera.gameObject.AddComponent<HighlightingRenderer>();
            }
        }


        /// <summary>
        /// 打开3D物体多个颜色高亮
        /// </summary>
        /// <param name="go"></param>
        public void OpenHighlighterTween(GameObject go)
        {
            go.OpenHighlightTween(gradient);
        }

        /// <summary>
        /// 关闭3D物体多个颜色高亮
        /// </summary>
        /// <param name="go"></param>
        public void CloseHighlighterTween(GameObject go)
        {
            go.CloseHighlightTween();
        }

        /// <summary>
        /// 打开3D物体单个颜色高亮
        /// </summary>
        /// <param name="go"></param>
        public void OpenHighlighterConstant(GameObject go)
        {
            go.OpenHighlighConstant(constantColor, true);
        }

        /// <summary>
        /// 关闭3D物体单个颜色高亮
        /// </summary>
        /// <param name="go"></param>
        public void CloseHighlighterConstant(GameObject go)
        {
            go.OpenHighlighConstant(constantColor, false);
        }

        ///// <summary>
        ///// 打开UI物体多个颜色高亮
        ///// </summary>
        ///// <param name="go"></param>
        //public void OpenUIHighlighterTween(Graphic go)
        //{
        //    go.OpenHighlightTween(uiGradient);
        //}
        ///// <summary>
        ///// 关闭UI物体多个颜色高亮
        ///// </summary>
        ///// <param name="go"></param>
        //public void CloseUIHighlighterTween(Graphic go)
        //{
        //    go.CloseUIHighlight();
        //}


        //public Color uiHighlightColor = new Color(81 / 255f, 255f / 255f, 0f, 125f);
        //public Gradient uiGradient;
        ///// <summary>
        ///// 打开UI高亮
        ///// </summary>
        ///// <param name="go"></param>
        //public void OpenUIHighlighterConstant(Graphic go)
        //{
        //    go.OpenUIHighlight(/*uiHighlightColor*/);
        //}
        ///// <summary>
        ///// 关闭UI高亮
        ///// </summary>
        ///// <param name="go"></param>
        //public void CloseUIHighlighterConstant(Graphic go)
        //{
        //    go.CloseUIHighlight();
        //}

#if UNITY_EDITOR
        #region Test
        public GameObject target;
        [ContextMenu("OpenTween")]
        void OpenTween()
        {
            this.OpenHighlighterTween(target);
        }
        [ContextMenu("CloseTween")]
        void CloseTween()
        {
            this.CloseHighlighterTween(target);
        }
        [ContextMenu("OpenConstant")]
        void OpenConstant()
        {
            this.OpenHighlighterConstant(target);
        }
        [ContextMenu("CloseConstant")]
        void CloseConstant()
        {
            this.CloseHighlighterConstant(target);
        }
        #endregion
#endif
    }
    public static class HighlighterExpand
    {
        public static Gradient SetGradient(Color start, Color end)
        {
            Gradient gradient = new Gradient();
            gradient.colorKeys = new GradientColorKey[] { new GradientColorKey(start, 0), new GradientColorKey(end, 1) };
            gradient.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 1) };
            return gradient;
        }
        public static Highlighter GetHighlighter_Overlay(GameObject go)
        {
            Highlighter highlighter = go.GetComponent<Highlighter>();
            if (highlighter == null)
            {
                highlighter = go.AddComponent<Highlighter>();
                highlighter.overlay = true;
            }
            return highlighter;
        }
        public static Highlighter GetHighlighter(GameObject go)
        {
            Highlighter highlighter = go.GetComponent<Highlighter>();
            if (highlighter == null)
            {
                highlighter = go.AddComponent<Highlighter>();
            }
            return highlighter;
        }
        public static void OpenHighlightTween(this GameObject go, Color start, Color end, bool isShow = true)
        {
            Highlighter highlighter = GetHighlighter_Overlay(go);
            highlighter.tweenGradient = SetGradient(start, end);
            highlighter.tween = isShow;
        }
        /// <summary>
        /// 打开多个颜色混合高亮
        /// </summary>
        /// <param name="go"></param>
        /// <param name="colorGradient"></param>
        /// <param name="isShow"></param>
        public static void OpenHighlightTween(this GameObject go, Gradient colorGradient, bool isShow = true)
        {
            Highlighter highlighter = GetHighlighter_Overlay(go);
            highlighter.tweenGradient = colorGradient;
            highlighter.tween = isShow;
        }

        public static void ChangeHighlightTween(this GameObject go, bool isShow)
        {
            GetHighlighter_Overlay(go).tween = isShow;
        }

        /// <summary>
        /// 关闭多个颜色混合高亮
        /// </summary>
        /// <param name="go"></param>
        /// <param name="isShow"></param>
        public static void CloseHighlightTween(this GameObject go)
        {
            GetHighlighter_Overlay(go).tween = false; ;
        }
        /// <summary>
        /// 打开单独颜色高亮
        /// </summary>
        /// <param name="go"></param>
        /// <param name="constantColor"></param>
        /// <param name="isShow"></param>
        public static void OpenHighlighConstant(this GameObject go, Color constantColor, bool isShow = true)
        {
            Highlighter highlighter = GetHighlighter_Overlay(go);
            highlighter.constantColor = constantColor;
            highlighter.constant = isShow;
        }
        public static void ChangeHighlightConstant(this GameObject go, bool isShow)
        {
            GetHighlighter_Overlay(go).constant = isShow;
        }
        /// <summary>
        /// 关闭单独颜色高亮
        /// </summary>
        /// <param name="go"></param>
        public static void CloseHighlightConstant(this GameObject go)
        {
            GetHighlighter_Overlay(go).constant = false; ;
        }
    }
}

