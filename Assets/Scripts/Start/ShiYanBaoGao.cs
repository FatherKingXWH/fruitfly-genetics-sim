
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：ShiYanBaoGao.cs
* 文件版本：1.0
* 创建时间：2023/07/26 10:01:20
* 作者名称：YPC
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using WisdomTree.Common.Function;

namespace WisdomTree.YPC.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class ShiYanBaoGao : MonoBehaviour
    {
        private void Start()
        {
            Communication.SetTestUser(Communication.TestUser.User1);
            Communication.UploadReport(100);
        }

        
    }
}