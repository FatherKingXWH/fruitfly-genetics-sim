
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.PlayerData.cs
* 文件版本：1.0
* 创建时间：2024/08/19 11:03:48
* 作者名称：WXS
* 文件描述：

*****************************************************/

using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 配置及用户数据(仅需要uuid版本)
    /// 临时配置Host 121.43.67.204 virtualcourse.zhihuishu.com
    /// 当前未上线
    /// </summary>
    public partial class Communication
    {
        /// <summary>
        /// 保存更新用户配置(用户+filekey相同的情况下为更新)
        /// </summary>
        private static readonly string urlSaveUserText = "https://virtualcourse.zhihuishu.com/report/saveUserText";
        /// <summary>
        /// 按id查询配置
        /// </summary>
        private static readonly string urlGetUserTextById = "https://virtualcourse.zhihuishu.com/report/getUserTextById";
        /// <summary>
        /// 按用户查询配置列表
        /// </summary>
        private static readonly string urlGetUserFilekeyList = "https://virtualcourse.zhihuishu.com/report/getUserFilekeyList";
        /// <summary>
        /// 按id删除配置
        /// </summary>
        private static readonly string urlDeleteUserTextById = "https://virtualcourse.zhihuishu.com/report/deleteUserTextById";
        /// <summary>
        /// 按用户和filekey删除配置
        /// </summary>
        private static readonly string urlDeleteUserText = "https://virtualcourse.zhihuishu.com/report/deleteUserText";

        #region 保存更新用户配置(用户+filekey相同的情况下为更新)
        /// <summary>
        /// 保存更新用户配置(用户+filekey相同的情况下为更新)
        /// </summary>
        public static void SaveUserText(string fileKey, string data, string description, Action<string> responseAction)
        {
            SaveUserText(UUID, fileKey, data, description, responseAction);
        }

        /// <summary>
        /// 保存更新用户配置(用户+filekey相同的情况下为更新)
        /// </summary>
        /// <param name="uuid">用户id</param>
        /// <param name="fileKey">文件关键词</param>
        /// <param name="data">文件</param>
        /// <param name="description">描述</param>
        /// <param name="responseAction">返回数据</param>
        public static void SaveUserText(string uuid, string fileKey, string data, string description, Action<string> responseAction)
        {
            if (uuid == "")
            {
                _Log("游客不允许调用上传文本接口");
                return;
            }

            WWWForm form = new WWWForm();
            form.AddField("uuid", uuid);
            form.AddField("fileKey", fileKey);
            form.AddField("data", data);
            form.AddField("description", description);

            Instance.StartCoroutine(Post());

            IEnumerator Post()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlSaveUserText, form))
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
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            //保存或更新成功
                            responseAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                        else
                        {
                            //用户id转换失败
                            responseAction?.Invoke(string.Empty);
                        }
                    }
                }
            }
        }
        #endregion

        #region 按id查询配置
        /// <summary>
        /// 按id查询配置
        /// </summary>
        /// <param name="id">UserFileData.id</param>
        public static void GetUserTextById(string id, Action<UserTextData> responseAction, Action<string> errorAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("id", id);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetUserTextById, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            responseAction?.Invoke(jObject["data"].ToObject<UserTextData>());
                        }
                        else
                        {
                            errorAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                    }
                }
            }
        }
        #endregion

        #region 按用户查询配置列表
        /// <summary>
        /// 按用户查询配置列表
        /// </summary>
        public static void GetUserFilekeyList(Action<List<UserTextData>> responseAction, Action<string> errorAction)
        {
            GetUserFilekeyList(UUID, responseAction, errorAction);
        }
        /// <summary>
        /// 按用户查询配置列表
        /// </summary>
        /// <param name="uuid">UUID</param>
        public static void GetUserFilekeyList(string uuid, Action<List<UserTextData>> responseAction, Action<string> errorAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("uuid", uuid);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetUserFilekeyList, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            if (jObject["data"] == null)
                            {
                                responseAction?.Invoke(null);
                            }
                            else
                            {
                                responseAction?.Invoke(jObject["data"].ToObject<List<UserTextData>>());
                            }
                        }
                        else
                        {
                            errorAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                    }
                }
            }
        }
        #endregion

        #region 按id删除配置
        /// <summary>
        /// 按id删除配置
        /// </summary>
        /// <param name="id">UserFileData.id</param>
        public static void DeleteUserTextById(string id, Action<string> responseAction, Action<string> errorAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("id", id);

            Instance.StartCoroutine(Post());

            IEnumerator Post()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlDeleteUserTextById, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            responseAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                        else
                        {
                            errorAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                    }
                }
            }
        }
        #endregion

        #region 按用户和filekey删除配置
        /// <summary>
        /// 按用户和filekey删除配置
        /// </summary>
        /// <param name="fileKey">文件关键字</param>
        public static void DeleteUserText(string fileKey, Action<string> responseAction, Action<string> errorAction)
        {
            DeleteUserText(UUID, fileKey, responseAction, errorAction);
        }

        /// <summary>
        /// 按用户和filekey删除配置
        /// </summary>
        /// <param name="uuid">UUID</param>
        /// <param name="fileKey">文件关键字</param>
        public static void DeleteUserText(string uuid, string fileKey, Action<string> responseAction, Action<string> errorAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("uuid", uuid);
            form.AddField("fileKey", fileKey);

            Instance.StartCoroutine(Post());

            IEnumerator Post()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlDeleteUserText, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            responseAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                        else
                        {
                            errorAction?.Invoke(jObject["message"].ToObject<string>());
                        }
                    }
                }
            }
        }
        #endregion

        /// <summary>
        /// 用户文件数据类，用于存储与用户文件相关的信息。
        /// </summary>
        public class UserTextData
        {
            /// <summary>
            /// 唯一标识符，通常用于唯一标识这个用户文件数据对象。
            /// </summary>
            public string uuid;
            /// <summary>
            /// 数据库中记录的唯一 ID。这个 ID 通常是自动生成的，用于区分不同的记录。
            /// </summary>
            public int id;
            /// <summary>
            /// 用户的唯一标识符。用于标识这个文件属于哪个用户。
            /// </summary>
            public string userId;
            /// <summary>
            /// 文件的唯一键。用于标识文件的唯一性或者用于文件的查找和引用。
            /// </summary>
            public string fileKey;
            /// <summary>
            /// 存储文件的数据内容。这个字段通常包含文件的实际数据，可能是 JSON 格式、二进制数据或者其他格式的字符串。
            /// </summary>
            public string data;
            /// <summary>
            /// 文件创建的时间戳。以毫秒为单位的时间戳，表示文件创建的时间。
            /// </summary>
            public long createTime;
            /// <summary>
            /// 文件最后一次更新的时间戳。以毫秒为单位的时间戳，表示文件上次修改的时间。
            /// </summary>
            public long updateTime;
            /// <summary>
            /// 文件的删除状态标识。通常用 0 表示未删除，1 表示已删除。
            /// </summary>
            public int isDelete;
            /// <summary>
            /// 对文件的描述信息。可以用来提供文件的附加信息或说明。
            /// </summary>
            public string description;
        }
    }
}