
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：TestConfigurationData.cs
* 文件版本：1.0
* 创建时间：2023/06/09 02:18:26
* 作者名称：TZY
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace WisdomTree.Common.Function
{
    /// <summary>
    ///
    /// </summary>
    public class TestConfigurationData
    {
        public int CourseId = 2000062136;
        public int ExperimentId = 164;
        public string UUID1 = "EQN1lr7l";
        public string UUID2 = "Emo4B1Zl";
        public int SelectUserIndex;
        public bool IsSchoolPlatform; //是否为校级平台
        public string TaskId; //任务Id 翻转课内参数
        public string StepId; //步骤Id 分步实验参数
        public string RecordId; //实验报告记录Id 翻转课内参数
        public string AppId;  //“实验空间”分配给实验教学项目的编号  ILab实验参数
        public string Secret; //“实验空间”分配  ILab实验参数
        public string Ticket; //实验空间跳转实验实验时传入的参数  Ilab实验参数
        public bool LogSwitch;//日志开关
        public bool LocalLogin; //本地登录
    }
}