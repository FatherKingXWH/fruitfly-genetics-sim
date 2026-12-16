
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：StepData.cs
* 文件版本：1.0
* 创建时间：2022/07/05 11:25:32
* 作者名称：CJQ
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace WisdomTree.Common.Function
{

    [CreateAssetMenu(fileName = "StepData", order = 102)]
    public class StepData : ScriptableObject
    {
        [System.Serializable]
        public class StepContent
        {
            public string scenePath;
            public string sceneName;
            public string objName;
            public string funcName;
            public int intParams;
            public float floatParams;
            public UnityEngine.Object objectParams;
            public string stringParams;
        }
        //public Dictionary<string, StepContent> stepContentDict; //StepId:stepContent
        [HideInInspector]
        public List<StepContent> stepContents;
        [HideInInspector]
        public List<string> stepIds;
    }
}