
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：HighlightTest.cs
* 文件版本：1.0
* 创建时间：2020/11/24 01:11:01
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

namespace WisdomTree.Xuxiaohao.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class HighlightTest : MonoBehaviour
    {
        public GameObject cube;
        public GameObject capsule;
        public Image img;
        public Button btn;
        public bool isHighlight_cube;
        public bool isHighlight_capsulee;
        public bool isHighlight_imge;
        public bool isHighlight_btn;
        private void Start()
        {
            
        }

        public void OnGUI()
        {
            if (GUILayout.Button("ToggleCubeConstant"))
            {
                if (!isHighlight_cube)
                {
                    HighlighterManager.Instance.OpenHighlighterConstant(cube);
                }
                else
                {
                    HighlighterManager.Instance.CloseHighlighterConstant(cube);
                }
                isHighlight_cube = !isHighlight_cube;

            }
            if (GUILayout.Button("ToggleCapsuleTween"))
            {
                if (!isHighlight_capsulee)
                {
                    HighlighterManager.Instance.OpenHighlighterTween(capsule);
                }
                else
                {
                    capsule.OpenHighlighConstant( Color.white);
                    HighlighterManager.Instance.CloseHighlighterTween(capsule);
                }
                isHighlight_capsulee = !isHighlight_capsulee;
            }
            if (GUILayout.Button("ToggleImg"))
            {
                if (!isHighlight_imge)
                {
                    HighlightUIManager.Instance.OpenUIHighlighterTween(img.rectTransform);
                }
                else
                {
                    HighlightUIManager.Instance.CloseUIHighlighterTween(img.rectTransform);
                }
                isHighlight_imge = !isHighlight_imge;

            }
            if (GUILayout.Button("ToggleBtn"))
            {
                if (!isHighlight_btn)
                {
                    btn.image.rectTransform.OpenUIHighlight();
                }
                else
                {
                    btn.image.rectTransform.CloseUIHighlight();
                }
                isHighlight_btn = !isHighlight_btn;
            }
           
        }
    }
}