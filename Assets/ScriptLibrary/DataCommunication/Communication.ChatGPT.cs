
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication_ChatGPT.cs
* 文件版本：1.0
* 创建时间：2024/03/29 10:00:31
* 作者名称：WXS
* 文件描述：

*****************************************************/

using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 大明白空间数据对接
    /// </summary>
    public partial class Communication
    {
        private static readonly string apikey = "GZFPuWQWqq";
        private static readonly string urlChatGPT = "https://dmb-chat.zhihuishu.com/gateway/t/v1/completions/chat/stream";

        private static void InitEvent_ChatGPT()
        {
            RegisterReceiveAction("WebGLInput",
            data =>
            {
                string result = data.Split('_')[1];
                _Log("WebGLInput设置为" + result);
#if UNITY_WEBGL
                if (result == "true")
                {
                    WebGLInput.captureAllKeyboardInput = true;
                }
                else if (result == "false")
                {
                    WebGLInput.captureAllKeyboardInput = false;
                }
                else 
                {
                    WebGLInput.captureAllKeyboardInput = true;
                }
#endif
            });
        }

        /// <summary>
        /// 开启ChatGPT
        /// </summary>
        public static void OpenChatGPT(UploadChatGPTDate data, Action<DownloadChatGPTDate> responseAction, Action<string> errorAction)
        {
            string encryptContent = $"question={data.question}&relationType={data.relationType}&terminalType={data.terminalType}&timestamp={data.timestamp}";
            string md5 = MD5Encrypt(apikey + encryptContent);

            Instance.StartCoroutine(Upload());

            IEnumerator Upload()
            {
                using (UnityWebRequest www = new UnityWebRequest($"{urlChatGPT}?sign={md5}", UnityWebRequest.kHttpVerbPOST))
                {
                    byte[] databyte = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
                    www.uploadHandler = new UploadHandlerRaw(databyte);
                    www.downloadHandler = new DownloadHandlerBuffer();
                    www.SetRequestHeader("Content-Type", "application/json;charset=utf-8");

                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                    }
                    else
                    {
                        if (www.downloadHandler.text.StartsWith("data:"))
                        {
                            string[] msgs = Split(www.downloadHandler.text, "data:");

                            if (msgs.Length <= 1)
                            {
                                errorAction?.Invoke(www.downloadHandler.text);
                            }
                            else
                            {
                                string msgTemp = msgs[msgs.Length - 1];
                                //添加try会报错数组越界暂时不清楚是什么问题
                                DownloadChatGPTDate download = JsonConvert.DeserializeObject<DownloadChatGPTDate>(msgTemp);
                                responseAction?.Invoke(download);
                            }
                        }
                        else
                        {
                            JObject jObject = JObject.Parse(www.downloadHandler.text);
                            ErrorChatGPTDate error = jObject.ToObject<ErrorChatGPTDate>();
                            errorAction?.Invoke($"code:{error.code}");

                            _Log($"code:{error.code}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// MD5 32位 小写加密
        /// </summary>
        /// <param name="encryptContent"></param>
        /// <returns></returns>
        public static string MD5Encrypt(string encryptContent)
        {
            string content = encryptContent;
            //创建一个MD5CryptoServiceProvider对象的新实例。
            MD5 md5 = MD5.Create();
            //将输入的字符串转换为一个字节数组并计算哈希值。
            byte[] data = md5.ComputeHash(Encoding.UTF8.GetBytes(content));

            //创建一个StringBuilder对象，用来收集字节数组中的每一个字节，然后创建一个字符串。
            StringBuilder sb = new StringBuilder();
            //遍历字节数组，将每一个字节转换为十六进制字符串后，追加到StringBuilder实例的结尾
            for (int i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString("x2"));
            }
            return sb.ToString();
        }

        public static string[] Split(string str, string splitString)
        {
            string s = string.Empty;
            List<string> lstString = new List<string>();

            while (str.IndexOf(splitString) > -1)
            {
                s = str.Substring(0, str.IndexOf(splitString));
                str = str.Substring(str.IndexOf(splitString) + splitString.Length);
                lstString.Add(s);
            }

            lstString.Add(str);
            return lstString.ToArray();
        }

        public class UploadChatGPTDate
        {
            /// <summary>
            /// 终端类型 0 App,1 PC,2 客户端
            /// </summary>
            public int terminalType;
            /// <summary>
            /// 问题
            /// </summary>
            public string question;
            /// <summary>
            /// 关联类型 0: 课程图谱  1:学科图谱: 2:专业图谱:3: AI课程: 4:翻转课: 5: 共享课; 6:虚仿; 7:公开课。8.TOC 9 大明白  10未来学习中心(web)  11 未来学习中心(app)  12 共享课堂-云媒体（如果上述不存在，联系管理员）
            /// </summary>
            public int relationType;
            /// <summary>
            /// 时间戳(毫秒级)
            /// </summary>
            public long timestamp;

            public UploadChatGPTDate(string question)
            {
                this.question = question;
                this.timestamp = DateTimeToTimestamp(DateTime.Now);
                this.terminalType = 1;
                this.relationType = 6;
            }

            public UploadChatGPTDate(string question, int terminalType)
            {
                this.question = question;
                this.timestamp = DateTimeToTimestamp(DateTime.Now);
                this.terminalType = terminalType;
                this.relationType = 6;
            }

            public UploadChatGPTDate(string question, int terminalType, int relationType)
            {
                this.question = question;
                this.timestamp = DateTimeToTimestamp(DateTime.Now);
                this.terminalType = terminalType;
                this.relationType = relationType;
            }
        }

        public class DownloadChatGPTDate
        {
            public string answer;
            public string chatNid;
            public string sessionNid;
            public int sort;
            public string[] toolCodes;
        }

        public class ErrorChatGPTDate
        {
            public int code;
            public string time;
            public string traceId;
            public bool success;
        }
    }
}