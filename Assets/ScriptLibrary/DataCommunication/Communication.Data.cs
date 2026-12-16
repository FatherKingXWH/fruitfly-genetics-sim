using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    // 配置及用户数据
    public partial class Communication
    {
        private static readonly string urlUploadText = "https://virtualcourse.zhihuishu.com/report/saveExperimentText";

        private static readonly string urlGetText = "https://virtualcourse.zhihuishu.com/report/getExperimentText";

        private static readonly string urlDownloadConfig = "https://virtualcourse.zhihuishu.com/report/getCourseTextInfo";

        private static readonly string urlConfigList = "https://virtualcourse.zhihuishu.com/report/getFileKeyList";

        private static readonly string urlGetExperimentKeyUser = "https://virtualcourse.zhihuishu.com/report/getExperimentKey";

        private static readonly string urlDeleteExperimentKeyUser = "https://virtualcourse.zhihuishu.com/report/deleteExperimentKey";

        private static readonly string urlGetExperimentKey = "https://virtualcourse.zhihuishu.com/report/getExperimentKeyNew";

        private static readonly string urlDeleteExperimentKey = "https://virtualcourse.zhihuishu.com/report/deleteExperimentKeyNew";

        private static readonly string urlUploadGlobalText = "https://virtualcourse.zhihuishu.com/report/saveExperimentTextNew";

        private static readonly string urlGetGlobalText = "https://virtualcourse.zhihuishu.com/report/getExperimentTextNew";

        #region 上传文本
        /// <summary>
        /// 上传文本（实验数据上传保存）
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadText(string key, string data, Action<string> responseAction)
        {
            UploadText(ExperimentId, key, data, responseAction);
        }

        /// <summary>
        /// 上传文本（实验数据上传保存）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadText(int experimentId, string key, string data, Action<string> responseAction)
        {
            UploadText(experimentId, UUID, key, data, responseAction);
        }

        /// <summary>
        /// 上传文本（实验数据上传保存）
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadText(string uuid, string key, string data, Action<string> responseAction)
        {
            UploadText(ExperimentId, uuid, key, data, responseAction);
        }

        /// <summary>
        /// 上传文本（实验数据上传保存）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadText(int experimentId, string uuid, string key, string data, Action<string> responseAction)
        {
            if (uuid == "")
            {
                _Log("游客不允许调用上传文本接口");
                return;
            }

            WWWForm form = new WWWForm();
            form.AddField("uuid", uuid);
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("fileKey", key);
            form.AddField("data", data);

            Instance.StartCoroutine(Upload());

            IEnumerator Upload()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlUploadText, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        responseAction?.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }
        #endregion

        #region 获取文本
        /// <summary>
        /// 获取文本（实验数据读取）
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadText(string key, Action<string> responseAction)
        {
            DownloadText(ExperimentId, UUID, key, responseAction);
        }

        /// <summary>
        /// 获取文本（实验数据读取）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadText(int experimentId, string key, Action<string> responseAction)
        {
            DownloadText(experimentId, UUID, key, responseAction);
        }

        /// <summary>
        /// 获取文本（实验数据读取）
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadText(string uuid, string key, Action<string> responseAction)
        {
            DownloadText(ExperimentId, uuid, key, responseAction);
        }

        /// <summary>
        /// 获取文本（实验数据读取）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadText(int experimentId, string uuid, string key, Action<string> responseAction)
        {
            if (uuid == "")
            {
                _Log("游客不允许调用获取文本接口");
                return;
            }

            WWWForm form = new WWWForm();
            form.AddField("uuid", uuid);
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("fileKey", key);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetText, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        responseAction?.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }
        #endregion

        #region 获取实验配置
        /// <summary>
        /// 获取实验配置（实验数据读取）
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadConfig(string key, Action<string> responseAction)
        {
            DownloadConfig(ExperimentId, key, responseAction);
        }

        /// <summary>
        /// 获取课程设置（实验数据读取）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadConfig(int experimentId, string key, Action<string> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("fileKey", key);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlDownloadConfig, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["data"] != null)
                        {
                            responseAction?.Invoke(jObject["data"].ToString());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }
        #endregion

        #region 获取所有key
        /// <summary>
        /// 获取实验配置所有key
        /// </summary>
        /// <param name="responseAction"></param>
        public static void GetExperimentKeyConfig(Action<string[]> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", ExperimentId);
            form.AddField("courseId", CourseId);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlConfigList, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["data"] != null)
                        {
                            responseAction?.Invoke(((JArray)jObject["data"]["fileKeyList"]).ToObject<string[]>());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }
        #endregion

        #region 获取用户的所有key
        /// <summary>
        /// 获取用户的所有Key
        /// </summary>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKeyUser(Action<string[]> responseAction)
        {
            GetExperimentKeyUser(UUID, responseAction);
        }

        /// <summary>
        /// 获取用户的所有Key
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKeyUser(string uuid, Action<string[]> responseAction)
        {
            GetExperimentKeyUser(ExperimentId, uuid, responseAction);
        }

        /// <summary>
        /// 获取用户的所有Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKeyUser(int experimentId, Action<string[]> responseAction)
        {
            GetExperimentKeyUser(experimentId, UUID, responseAction);
        }

        /// <summary>
        /// 获取用户的所有Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKeyUser(int experimentId, string uuid, Action<string[]> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("uuid", uuid);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetExperimentKeyUser, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["data"] != null)
                        {
                            responseAction?.Invoke(jObject["data"].ToObject<string[]>());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }
        #endregion

        #region 删除用户的key
        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKeyUser(string key, Action<bool> responseAction)
        {
            DeleteExperimentKeyUser(UUID, key, responseAction);
        }

        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKeyUser(string uuid, string key, Action<bool> responseAction)
        {
            DeleteExperimentKeyUser(ExperimentId, uuid, key, responseAction);
        }

        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKeyUser(int experimentId, string key, Action<bool> responseAction)
        {
            DeleteExperimentKeyUser(experimentId, UUID, key, responseAction);
        }

        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="uuid">用户ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKeyUser(int experimentId, string uuid, string key, Action<bool> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("fileKey", key);
            form.AddField("uuid", uuid);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlDeleteExperimentKeyUser, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseAction?.Invoke(false);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null)
                        {
                            responseAction?.Invoke(jObject["code"].ToObject<int>() == 0);
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                            responseAction?.Invoke(false);
                        }
                    }
                }
            }
        }
        #endregion

        #region 获取实验配置的所有key
        /// <summary>
        /// 获取该实验的所有Key
        /// </summary>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKey(Action<List<string>> responseAction)
        {
            GetExperimentKey(ExperimentId, responseAction);
        }

        /// <summary>
        /// 获取该实验的所有Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="responseAction">响应事件 </param>
        public static void GetExperimentKey(int experimentId, Action<List<string>> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetExperimentKey, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["data"] != null)
                        {
                            responseAction?.Invoke(jObject["data"].ToObject<List<string>>());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }
        #endregion

        #region 删除实验的key
        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKey(string key, Action<bool> responseAction)
        {
            DeleteExperimentKey(ExperimentId, key, responseAction);
        }

        /// <summary>
        /// 删除实验的Key
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件</param>
        public static void DeleteExperimentKey(int experimentId, string key, Action<bool> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", CourseId);
            form.AddField("fileKey", key);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlDeleteExperimentKey, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseAction?.Invoke(false);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);

                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null)
                        {
                            responseAction?.Invoke(jObject["code"].ToObject<int>() == 0);
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                            responseAction?.Invoke(false);
                        }
                    }
                }
            }
        }
        #endregion
        #region 上传全局用户数据
        /// <summary>
        /// 上传全局用户数据
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadGlobalText( string key, string data, Action<string> responseAction)
        {
            UploadGlobalText(ExperimentId, CourseId, key, data, responseAction);
        }

        /// <summary>
        /// 上传全局用户数据
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="courseId">课程ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="data">文本内容</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadGlobalText(int experimentId, int courseId, string key, string data, Action<string> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", courseId);
            form.AddField("fileKey", key);
            form.AddField("data", data);

            Instance.StartCoroutine(Upload());

            IEnumerator Upload()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlUploadGlobalText, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        responseAction?.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }
        #endregion
        #region 获取全局用户数据

        /// <summary>
        /// 获取全局用户数据
        /// </summary>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadGlobalText( string key, Action<string> responseAction)
        {
            DownloadGlobalText(ExperimentId, CourseId, key, responseAction);
        }

        /// <summary>
        /// 获取全局用户数据（实验数据读取）
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="courseId">课程ID</param>
        /// <param name="key">文本标识</param>
        /// <param name="responseAction">响应事件 </param>
        public static void DownloadGlobalText(int experimentId, int courseId, string key, Action<string> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("experimentId", experimentId);
            form.AddField("courseId", courseId);
            form.AddField("fileKey", key);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetGlobalText, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        responseAction?.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }
        #endregion


	    #region 上传文本

        /// <summary>
        /// 上传文本（实验数据上传保存）
        /// </summary>
        /// <param name="key">文本表示</param>
        /// <param name="t">数据类</param>
        /// <param name="responseAction">响应事件</param>
        /// <typeparam name="T">数据类型</typeparam>
        public static void UploadText<T>(string key, T t, Action<string> responseAction)
        {
            string data = JsonConvert.SerializeObject(t, Formatting.None,
                new JsonSerializerSettings()
                    {TypeNameHandling = TypeNameHandling.All, ReferenceLoopHandling = ReferenceLoopHandling.Serialize});
            UploadText(key, data, delegate(string s) { responseAction?.Invoke(s); });
        }

        #endregion

        #region 获取文本

        /// <summary>
        /// 获取文本（实验数据读取）
        /// </summary>
        /// <param name="key">文本表示</param>
        /// <param name="responseAction">失败返回null</param>
        /// <typeparam name="T">数据类型</typeparam>
        public static void DownloadText<T>(string key, Action<T> responseAction)
        {
            DownloadText(key, delegate(string s)
            {
                JObject jObject = JObject.Parse(s);
                if (jObject["code"].ToObject<int>() != -1)
                {
                    T t = JsonConvert.DeserializeObject<T>(
                        jObject["data"].ToString(),
                        new JsonSerializerSettings
                        {
                            TypeNameHandling = TypeNameHandling.All,
                            ReferenceLoopHandling = ReferenceLoopHandling.Serialize
                        });
                    responseAction?.Invoke(t);
                }
                else
                {
                    responseAction?.Invoke(default);
                }
            });
        }

        #endregion
    }
}