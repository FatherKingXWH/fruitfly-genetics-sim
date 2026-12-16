/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.Cloud.cs
* 文件版本：1.0
* 创建时间：2022/02/11 11:24:30
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections.Generic;
using System;
using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    // 云渲染
    public partial class Communication
    {
        #region 平行云

        //private readonly static string urlGetCloudParams = "http://121.199.50.87:8181/getExtraParams";

        #endregion

        private static void GetCloudParams(Action<Dictionary<string, string>> responseAction)
        {
            #region 平行云

            // if (Environment.GetCommandLineArgs().Length > 0)
            // {
            //     Instance.StartCoroutine(Get());
            // }
            // else
            // {
            //     _Log($"启动参数错误：{Environment.CommandLine}");
            // }
            //
            // IEnumerator Get()
            // {
            //     string taskId = Environment.GetCommandLineArgs()[Environment.GetCommandLineArgs().Length - 1];
            //     if (!long.TryParse(taskId, out var _))
            //     {
            //         _Log($"启动参数错误：{Environment.CommandLine}");
            //         yield break;
            //     }
            //
            //     string url = $"{urlGetCloudParams}?taskId={taskId}";
            //     using (UnityWebRequest www = UnityWebRequest.Get(url))
            //     {
            //         yield return www.SendWebRequest();
            //         if (www.isNetworkError || www.isHttpError)
            //         {
            //             _Log(www.error);
            //         }
            //         else
            //         {
            //             _Log(www.downloadHandler.text);
            //
            //             JObject json = JObject.Parse(www.downloadHandler.text);
            //             JArray jArray = (JArray)json["result"];
            //             Dictionary<string, string> resultDic = new Dictionary<string, string>();
            //             foreach (JObject item in jArray)
            //             {
            //                 resultDic.Add(item["paramKey"].ToString(), item["paramVal"].ToString());
            //             }
            //             responseAction?.Invoke(resultDic);
            //         }
            //     }
            // }

            #endregion

            #region 瑞云

            string[] strings = Environment.GetCommandLineArgs();

            int length = strings.Length;

            //启动参数说明：倒数第一位是（瑞云）随机端口号。倒数第二位是实验所需参数 在这里我们只用实验所需参数。
            if (length >= 2)
            {
                string parameter = strings[length - 2];
                JObject json = JObject.Parse(parameter);
                JArray jArray = (JArray)json["result"];
                Dictionary<string, string> resultDic = new Dictionary<string, string>();
                foreach (var jToken in jArray)
                {
                    var item = (JObject)jToken;
                    resultDic.Add(item["paramKey"].ToString(), item["paramVal"].ToString());
                }

                responseAction?.Invoke(resultDic);
            }
            else
            {
                _Log($"启动参数错误：{Environment.CommandLine}");
            }

            #endregion
        }

        private static void InitEvent_Cloud()
        {
            if (Application.platform == RuntimePlatform.WindowsPlayer &&
                Application.platform != RuntimePlatform.WindowsEditor)
            {
                GetCloudParams(dic =>
                {
                    if (dic.ContainsKey("uuid"))
                    {
                        if (dic["uuid"] != "null")
                            _UUID = dic["uuid"];
                    }

                    if (dic.ContainsKey("stepId"))
                    {
                        if (dic["stepId"] != "null")
                            stepId = dic["stepId"];
                    }

                    if (dic.ContainsKey("taskId"))
                    {
                        if (dic["taskId"] != "null")
                        {
                            taskId = dic["taskId"];
                            _UUID = _UUID + "&" + taskId;
                        }
                    }

                    if (dic.ContainsKey("recordId"))
                    {
                        if (dic["recordId"] != "null")
                            recordId = dic["recordId"];
                    }

                    if (dic.ContainsKey("isSchoolPlatform"))
                    {
                        if (dic["isSchoolPlatform"] == "true")
                            isSchoolPlatform = true;
                    }

                    if (dic.ContainsKey("courseId") && dic.ContainsKey("experimentId"))
                    {
                        courseId = int.Parse(dic["courseId"]);
                        experimentId = int.Parse(dic["experimentId"]);
                        _Log("初始化完成");
                        hasInit = true;
                    }
                    else
                    {
                        _Log("参数错误");
                        return;
                    }

                    if (dic.ContainsKey("appId") && dic.ContainsKey("secret") && dic.ContainsKey("ticket"))
                    {
                        appId = dic["appId"];
                        secret = dic["secret"];
                        ticket = dic["ticket"];
                    }
                });
            }
        }
    }
}