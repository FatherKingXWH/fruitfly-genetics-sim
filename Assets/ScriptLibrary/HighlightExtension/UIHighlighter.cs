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
using System;

namespace WisdomTree.Xuxiaohao.Function
{
    //[RequireComponent(typeof(UIEffect))]
    //[RequireComponent(typeof(UIShadow))]
    public class UIHighlighter : MonoBehaviour
    {

        #region 外发光
        //public UIEffect uIEffect;
        //public UIShadow uIShadow;

        //public Vector2 effectDistance;   
        //public Color effectColor = new Color(81 / 255f, 255f / 255f, 0f, 0f);
        //public float duration = 0.5f;
        //public Gradient gradient;
        //// Start is called before the first frame update
        //void Awake()
        //{
        //    uIEffect = GetComponent<UIEffect>();
        //    uIShadow = GetComponent<UIShadow>();
        //    if (uIEffect == null)
        //    {
        //        uIEffect = gameObject.AddComponent<UIEffect>();
        //    }
        //    if (uIShadow == null)
        //    {
        //        uIShadow = gameObject.AddComponent<UIShadow>();
        //    }
        //    // InitSet();
        //}
        //private void OnEnable()
        //{

        //    uIEffect.effectMode = EffectMode.None;
        //    uIEffect.colorMode = ColorMode.Fill;
        //    uIEffect.colorFactor = 0;
        //    uIEffect.blurMode = BlurMode.DetailBlur;
        //    uIEffect.blurFactor = 0;
        //    uIEffect.advancedBlur = false;
        //    uIShadow.style = ShadowStyle.Outline8;
        //    uIShadow.effectDistance = effectDistance;
        //    uIShadow.effectColor = effectColor;
        //}
        //Tweener tweener;
        //public void InitSet()
        //{
        //    if (uIEffect == null)
        //    {
        //        uIEffect = gameObject.AddComponent<UIEffect>();
        //    }
        //    if (uIShadow == null)
        //    {
        //        uIShadow = gameObject.AddComponent<UIShadow>();
        //    }

        //}
        //public void OpenHighlight()
        //{
        //    uIEffect.enabled = true;
        //    uIShadow.enabled = true;
        //    if (tweener != null)
        //    {
        //        tweener.Complete();
        //        DOTween.Kill(tweener);
        //    }
        //    tweener = DOVirtual.Float(0, 0.7f, duration, SetShowColorA).SetLoops(999).Play();

        //}
        //public void OpenHighlightGradient()
        //{
        //    uIEffect.enabled = true;
        //    uIShadow.enabled = true;
        //    if (tweener != null)
        //    {
        //        tweener.Complete();
        //        DOTween.Kill(tweener);
        //    }
        //    tweener = DOVirtual.Float(0, 1f, duration, SetShowColorB).SetLoops(999).Play();

        //}
        //public void CloseHighlight()
        //{
        //    // DOTween.Kill(tweener);
        //    if (tweener != null)
        //    {
        //        tweener.Complete();
        //        DOTween.Kill(tweener);
        //    }
        //    uIEffect.enabled = false;
        //    uIShadow.enabled = false;
        //}
        //public void SetShadowColor(Color color)
        //{
        //    effectColor= uIShadow.effectColor = color;
        //}
        //void SetShowColorA(float a)
        //{       
        //    uIShadow.effectColor = new Color(effectColor.r, effectColor.g, effectColor.b, a);
        //   // uIShadow.effectColor = Color.red;
        //}
        //void SetShowColorB(float a)
        //{
        //    uIShadow.effectColor = gradient.Evaluate(a);
        //    // uIShadow.effectColor = Color.red;
        //}
        //private void OnDisable()
        //{
        //    if (tweener != null)
        //    {
        //        //Debug.Log("OnDisable_ tweener");
        //        tweener.Complete();
        //    }
        //}
        //private void OnDestroy()
        //{
        //    //Debug.Log("OnDestroy tweener");
        //    if (tweener != null)
        //    {
        //        tweener.Complete();DOTween.Kill(tweener);
        //    }
        //}

        #endregion

        public GameObject arrow;
        public bool isShow = false;
        RectTransform graphic;
        public Vector3 screenPos;
        public void OpenHighlight()
        {
            arrow = UIHighlighterArrow.Instance.Add(this.gameObject);
            arrow.GetComponent<ArrowPoint>().OnEnable();
            isShow = true;
        }
        public void OpenHighlightGradient()
        {
            arrow = UIHighlighterArrow.Instance.Add(this.gameObject);
            if (arrow != null)
            {
                isShow = true;
                LateUpdate();
            }
        }
        public void CloseHighlight()
        {
            isShow = false;
            UIHighlighterArrow.Instance.Remove(this.gameObject);
            arrow = null;
        }
        private void Awake()
        {
            graphic = GetComponent<RectTransform>();
            canvas = graphic.GetComponentInParent<Canvas>();
        }
        Canvas canvas;
        public void LateUpdate()
        {
            if (isShow && arrow != null)
            {
                Vector2 pointTarget = UIHighlighterArrow.Instance.arrowModeSetting.GetTargetPointScreenPos(transform, graphic, canvas);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(UIHighlighterArrow.Instance.viewBoxRoot as RectTransform, pointTarget, null, out var localPos);
                arrow.transform.localPosition = localPos;
            }
        }
    }
}

