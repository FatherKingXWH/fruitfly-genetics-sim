
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Controller.cs
* 文件版本：1.0
* 创建时间：2023/07/25 01:27:34
* 作者名称：YPC
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using WisdomTree.ZhaoMing.Function;

namespace WisdomTree.YPC.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class Controller : MonoBehaviour
    {
        public Button qiche, shoubi, wurenji, fuwei;
        public GameObject shoubiObj, wurenjiObj, qicheObj;
        public Drag[] AllDrag;
        public CamXuanZhuan Cam;

        private void Start()
        {
            shoubiObj.SetActive(true);
            wurenjiObj.SetActive(false);
            qicheObj.SetActive(false);
            fuwei.onClick.AddListener(() => {
                for(int i = 0; i < AllDrag.Length; i++)
                {
                    AllDrag[i].IsDrag = false;
                    AllDrag[i].RePos();
                }
            });
            qiche.onClick.AddListener(() => {
                Cam.CenObj = qicheObj.transform;
                shoubiObj.SetActive(false);
                wurenjiObj.SetActive(false);
                qicheObj.SetActive(true);
            });
            wurenji.onClick.AddListener(() => {
                Cam.CenObj = wurenjiObj.transform;
                shoubiObj.SetActive(false);
                wurenjiObj.SetActive(true);
                qicheObj.SetActive(false);
            });
            shoubi.onClick.AddListener(() => {
                Cam.CenObj = shoubiObj.transform;
                shoubiObj.SetActive(true);
                wurenjiObj.SetActive(false);
                qicheObj.SetActive(false);
            });
        }

        
    }
}