using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    // 语音识别
    public partial class Communication
    {
        private static readonly string urlVoiceUpload = "http://virtualcourse.zhihuishu.com/IflytekInfo/voiceUpload";
        private static readonly string urlQueryProgress = "http://virtualcourse.zhihuishu.com/IflytekInfo/queryProgress";
        private static readonly string urlQueryResult = "http://virtualcourse.zhihuishu.com/IflytekInfo/queryResult";

        /// <summary>
        /// 上传音频
        /// </summary>
        /// <param name="appId">APPID</param>
        /// <param name="secretKey">SecretKey</param>
        /// <param name="audioURL">音频链接</param>
        /// <param name="responseSucceed">成功的回调</param>
        /// <param name="responseFailed">失败的回调</param>
        public static void UploadVoice(string appId, string secretKey, string audioURL, Action<string> responseSucceed, Action responseFailed)
        {
            WWWForm form = new WWWForm();
            form.AddField("APPID", appId);
            form.AddField("SecretKey", secretKey);
            form.AddField("audioURL", audioURL);

            Instance.StartCoroutine(Upload());

            IEnumerator Upload()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlVoiceUpload, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        if (www.downloadHandler.text == string.Empty)
                        {
                            responseFailed?.Invoke();
                            yield return null;
                        }

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["ok"] != null && jObject["ok"].ToObject<int>() == 0 && jObject["data"] != null)
                        {
                            responseSucceed?.Invoke(jObject["data"].ToString());
                        }
                        else
                        {
                            responseFailed?.Invoke();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 获取上传音频进度
        /// </summary>
        /// <param name="appId">APPID</param>
        /// <param name="secretKey">SecretKey</param>
        /// <param name="taskId">任务ID</param>
        /// <param name="responseSucceed">成功的回调</param>
        /// <param name="responseFailed">失败的回调</param>
        public static void QueryUploadVoiceProgress(string appId, string secretKey, string taskId, Action<string> responseSucceed, Action responseFailed)
        {
            Instance.StartCoroutine(Query());

            IEnumerator Query()
            {
                Dictionary<string, string> dic = new Dictionary<string, string>
                {
                    { "APPID", appId },
                    { "SecretKey", secretKey },
                    { "taskId", taskId }
                };

                StringBuilder sb = new StringBuilder();
                foreach (var item in dic)
                {
                    sb.Append($"{item.Key}={item.Value}&");
                }

                using (UnityWebRequest www = UnityWebRequest.Get($"{ urlQueryProgress}?{sb}"))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseFailed?.Invoke();
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        if (www.downloadHandler.text == string.Empty)
                        {
                            responseFailed?.Invoke();
                            yield return null;
                        }

                        JObject jObject = JObject.Parse(www.downloadHandler.text);

                        if (jObject != null && jObject["ok"] != null && jObject["ok"].ToObject<int>() == 0 && jObject["data"] != null)
                        {
                            responseSucceed?.Invoke(JObject.Parse(jObject["data"].ToString())["desc"].ToString());
                        }
                        else
                        {
                            responseFailed.Invoke();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 获取上传音频结果
        /// </summary>
        /// <param name="appId">APPID</param>
        /// <param name="secretKey">SecretKey</param>
        /// <param name="taskId">任务ID</param>
        /// <param name="responseSucceed">成功的回调</param>
        /// <param name="responseFailed">失败的回调</param>
        public static void QueryUploadVoiceResult(string appId, string secretKey, string taskId, Action<List<VoiceResult>> responseSucceed, Action responseFailed)
        {
            Instance.StartCoroutine(Query());

            IEnumerator Query()
            {
                Dictionary<string, string> dic = new Dictionary<string, string>
                {
                    { "APPID", appId },
                    { "SecretKey", secretKey },
                    { "taskId", taskId }
                };

                StringBuilder sb = new StringBuilder();
                foreach (var item in dic)
                {
                    sb.Append($"{item.Key}={item.Value}&");
                }

                using (UnityWebRequest www = UnityWebRequest.Get($"{ urlQueryResult}?{sb}"))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseFailed?.Invoke();
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        if (www.downloadHandler.text == string.Empty)
                        {
                            responseFailed?.Invoke();
                            yield return null;
                        }

                        JObject jObject = JObject.Parse(www.downloadHandler.text);

                        if (jObject != null && jObject["ok"] != null && jObject["ok"].ToObject<int>() == 0 && jObject["data"] != null)
                        {
                            JArray result = JArray.Parse(jObject["data"].ToString());

                            responseSucceed?.Invoke(result.ToObject<List<VoiceResult>>());
                        }
                        else
                        {
                            responseFailed.Invoke();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 获取上传音频结果
        /// </summary>
        /// <param name="appId">APPID</param>
        /// <param name="secretKey">SecretKey</param>
        /// <param name="taskId">任务ID</param>
        /// <param name="responseSucceed">成功的回调</param>
        /// <param name="responseFailed">失败的回调</param>
        public static void QueryUploadVoiceResult(string appId, string secretKey, string taskId, Action<List<string>> responseSucceed, Action responseFailed)
        {
            QueryUploadVoiceResult(appId, secretKey, taskId, result =>
            {
                List<string> resultStrings = new List<string>();
                for (int i = 0; i < result.Count; i++)
                {
                    resultStrings.Add(result[i].onebest);
                }
                responseSucceed?.Invoke(resultStrings);
            }, responseFailed);
        }

        /// <summary>
        /// 获取上传音频结果
        /// </summary>
        /// <param name="appId">APPID</param>
        /// <param name="secretKey">SecretKey</param>
        /// <param name="taskId">任务ID</param>
        /// <param name="responseSucceed">成功的回调</param>
        /// <param name="responseFailed">失败的回调</param>
        public static void QueryUploadVoiceResult(string appId, string secretKey, string taskId, Action<string> responseSucceed, Action responseFailed)
        {
            QueryUploadVoiceResult(appId, secretKey, taskId, result =>
            {
                List<string> resultStrings = result;
                string resultString = string.Empty;
                for (int i = 0; i < resultStrings.Count; i++)
                {
                    resultString += resultStrings[i];
                }
                responseSucceed?.Invoke(resultString);
            }, responseFailed);
        }
    }

    /// <summary>
    /// 音频处理结果
    /// </summary>
    public struct VoiceResult
    {
        /// <summary>
        /// 句子相对于本音频的起始时间，单位为ms
        /// </summary>
        public int bg;
        /// <summary>
        /// 句子相对于本音频的终止时间，单位为ms
        /// </summary>
        public int ed;
        /// <summary>
        /// 句子内容
        /// </summary>
        public string onebest;
        /// <summary>
        /// 说话人编号，从1开始，未开启说话人分离时speaker都为0
        /// </summary>
        public int speaker;
    }
}
