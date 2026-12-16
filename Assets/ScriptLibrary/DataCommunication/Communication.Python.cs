/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：CommunicationCode.cs
* 文件版本：1.0
* 创建时间：2021/12/13 10:15:08
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using System;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 
    /// </summary>
    public partial class Communication
    {
        private static readonly string urlRunPython = "http://programming.zhihuishu.com/onlineProgram/runCode";
        private static readonly string urlRunPythonGetFile = "http://programming.zhihuishu.com/onlineProgram/getFile";
        private static readonly string urlRunPythonDelFile = "http://programming.zhihuishu.com/onlineProgram/delFile";
        static int count = 0;
        static int count2 = 0;

        public static void RunPython(string code, Action<string> responseAction, Action<string> errorAction = null)
        {
            WWWForm form = new WWWForm();
            form.AddField("code", code);

            // System.IO.File.WriteAllText(@"E:\hzkjdx_code" + count++ + ".txt", code);

            Post(urlRunPython, form, str =>
            {
                _Log(str);
                try
                {
                    JObject j = JObject.Parse(str);
                    if (j["code"].ToString() == "0")
                    {
                        responseAction?.Invoke(j["data"].ToString());
                        // System.IO.File.WriteAllText(@"E:\hzkjdx_data" + count2++ + ".txt", j["data"].ToString());
                    }
                    else
                    {
                        if (j["message"] != null)
                        {
                            _Log(j["message"].ToString());
                            errorAction?.Invoke(j["message"].ToString());
                        }
                        else
                        {
                            errorAction?.Invoke(str);
                        }
                    }
                }
                catch (Exception e)
                {
                    errorAction?.Invoke(e.ToString());
                }
            });
        }

        public static void RunPython2(string code, Action<string> responseAction, Action<string> errorAction = null)
        {
            _Log("长访问模式");
            WWWForm form = new WWWForm();
            form.AddField("code", code);
            form.AddField("type", 2);
            Post(urlRunPython, form, str =>
            {
                _Log(str);
                JObject j = JObject.Parse(str);
                if (j["code"].ToString() == "0")
                {
                    string fileName = j["data"].ToString();
                    Instance.StartCoroutine(WaitRequest(fileName, 20, 20));
                }
            });

            IEnumerator WaitRequest(string fileName, int timeout, int times)
            {
                yield return new WaitForSeconds(timeout);
                Dictionary<string, string> dic = new Dictionary<string, string>()
                {
                    {"filename", fileName}
                };
                _Log("loop" + fileName);
                Get(urlRunPythonGetFile, dic, str =>
                {
                    _Log(str);
                    JObject j2 = JObject.Parse(str);
                    if (j2["code"].ToString() == "0")
                    {
                        _Log(j2["data"].ToString());
                        responseAction.Invoke(j2["data"].ToString());
                    }
                    else
                    {
                        _Log("失败等待");
                        if (times > 0)
                        {
                            Instance.StartCoroutine(WaitRequest(fileName, timeout, times - 1));
                        }
                    }
                });
            }
        }
    }
}