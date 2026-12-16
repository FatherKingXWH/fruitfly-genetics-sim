
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：FontScriptableObject.cs
* 文件版本：1.0
* 创建时间：2022/06/10 01:32:14
* 作者名称：TangZhenYu
* 文件描述：

*****************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;


namespace WisdomTree.TangZhenYu.Function
{
    /// <summary>
    /// 数据类型
    /// </summary>
    [Serializable]
    public class FontScriptableObject : ScriptableObject
    {
        [SerializeField] public Font defaultFont;
        [SerializeField] public List<Font> ignoreFonts;
    }
}