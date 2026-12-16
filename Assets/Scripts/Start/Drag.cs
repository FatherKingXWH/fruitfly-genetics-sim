
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：DragObj_EXP2stu.cs
* 文件版本：1.0
* 创建时间：2023/03/13 04:38:28
* 作者名称：YPC
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using WisdomTree.Xuxiaohao.Function;

namespace WisdomTree.YPC.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class Drag : MonoBehaviour
    {
        private Vector3 FirstPos;
        private Vector3 FirstRot;
        private Vector3 offest;
        private Vector3 screenPos;
        public bool IsDrag = false;
        public GameObject[] heightLightObj;
        public GameObject shanshuoObj;
        public static int step = 0;
        private int wrongcount = 0;
        //int DragCount;

        private void Awake()
        {
            FirstPos = gameObject.transform.position;
            FirstRot = gameObject.transform.eulerAngles;
        }
        private void Start()
        {
           
        }
        public void OnMouseEnter()
        {
            OpenHighlighter(gameObject);
            IsDrag = true;
        }
        public void OnMouseExit()
        {
            CloseHighlighter(gameObject,true);
            IsDrag = false;
        }
        public void OnMouseDown()
        {
            
            screenPos = Camera.main.WorldToScreenPoint(transform.position);
            offest = transform.position - Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, Input.mousePosition.y, screenPos.z));
        }
        public void OnMouseDrag()
        {
            if (IsDrag)
            {
                //for (int i = 0; i < heightLightObj.Length; i++)
                //{
                //    if (heightLightObj[i] != null)
                //    {
                //            OpenHighlighter(heightLightObj[i]);
                //    }

                //}


                Vector3 curScreenSpace = new Vector3(Input.mousePosition.x, Input.mousePosition.y, screenPos.z);
                var curPosition = Camera.main.ScreenToWorldPoint(curScreenSpace) + offest;
                transform.position = curPosition;
                //transform.position = new Vector3(curPosition.x, transform.position.y, curPosition.z);
            }
            else
            {
                //CloseHighlighter(gameObject);
                //for (int i = 0; i < heightLightObj.Length; i++)
                //{
                //    if (heightLightObj[i] != null)
                //    {
                //        CloseHighlighter(heightLightObj[i]);
                //    }
                //}
                //DragCount = 0;
            }
        }
        public void OnMouseUp()
        {

        }
        public void RePos()
        {
            gameObject.transform.position = FirstPos;
            gameObject.transform.eulerAngles = FirstRot;
        }
        public void OpenHighlighter(GameObject obj)
        {
            obj.GetComponent<BoxCollider>().enabled = true;
                HighlighterManager.Instance.OpenHighlighterTween(obj);
            
        }
        public void CloseHighlighter(GameObject obj, bool IsHighLight = false)
        {
            obj.GetComponent<BoxCollider>().enabled = IsHighLight;
            HighlighterManager.Instance.CloseHighlighterTween(obj);
        }

    }
}