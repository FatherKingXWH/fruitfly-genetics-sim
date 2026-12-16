
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.Debug.cs
* 文件版本：1.0
* 创建时间：2022/07/08 02:47:51
* 作者名称：CJQ
* 文件描述：Debug 模式
          进入方式  ctrl+↑、ctrl+↓、ctrl+←、ctrl+→、ctrl+↑、ctrl+↓、D、E、B、U、G、回车
*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace WisdomTree.Common.Function
{
    public partial class Communication
    {
        private static bool isDebug;
        private List<string> debugStrs = new List<string>() {"↑","↓","←","→","↑","↓","d","e","b","u","g"};
        private int debugIndex;
        private void Update()
        {
            if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.UpArrow))
                CheckInput("↑");
            else if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.DownArrow))
                CheckInput("↓");
            else if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.LeftArrow))
                CheckInput("←");
            else if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.RightArrow))
                CheckInput("→");
            else if (Input.GetKeyDown(KeyCode.Return))
            {
                if (debugIndex >= debugStrs.Count)
                {
                    isDebug = true;
                    Log = true;
                    Debug.Log("====================进入Debug模式====================");
                }
                debugIndex = 0;
            }
            else if (Input.anyKeyDown&&!Input.GetKeyDown(KeyCode.LeftControl))
            {
                CheckInput(Input.inputString);
            }
            void CheckInput(string str)
            {
                if (debugIndex >= debugStrs.Count)
                    debugIndex = 0;
                if (str == debugStrs[debugIndex])
                    debugIndex++;
                else
                    debugIndex = 0;
            }
        }

        private void OnGUI()
        {
            if (!isDebug) return; 
            if(GUI.Button(new Rect(10, 10, 150, 30), "Report"))
            {
                UploadReport(0,"实验报告测试", str => { OpenWebReport(str); });
            }
            if(GUI.Button(new Rect(10, 50, 150, 30), "Log"))
            {
                _Log( IsSchoolPlatform ? "当前平台为校级平台" : "当前平台为共享平台");
                _Log("experimentId设置为" + ExperimentId);
                _Log("courseId设置为" + CourseId);
                _Log("uuid设置为" + UUID);
                _Log("stepId设置为" + StepId);
                _Log("taskId设置为" + TaskId);
                _Log("appId设置为" + appId);
                _Log("secret设置为" + secret);
                _Log("platformType设置为" + PlatformType);
            }
            GUI.Label(new Rect(10, 95, 100, 30), "TimeScale");
            Time.timeScale = GUI.HorizontalSlider(new Rect(100, 100, 150, 10), Time.timeScale, 0, 10);
        }
    }
}