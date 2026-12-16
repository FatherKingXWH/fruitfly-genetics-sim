using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Networking;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    //fk 用户信息
    public partial class Communication
    {
        private static readonly string urlQueryUserName = "https://virtualcourse.zhihuishu.com/report/queryUserName";

        private static readonly string urlQueryIlabUserInfo = "https://virtualcourse.zhihuishu.com/report/queryIlabUserInfo";

        private static readonly string urlGetHead = "https://virtualcourse.zhihuishu.com/student/getUserImgByUserid";

        private static readonly string urlGetUserRole = "https://virtualcourse.zhihuishu.com/report/checkUserRole";

        private static readonly string urlFindNameByUUID = "https://virtualcourse.zhihuishu.com/student/findNameByUuid";
        /// <summary>
        /// 通过UUID获取用户信息
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">回调</param>
        /// <param name="errorAction">请求错误回调</param>
        public static void QueryUserInformationByUUID(string uuid, Action<UserInformation> responseAction, Action<string> errorAction)
        {
            Instance.StartCoroutine(Query());

            IEnumerator Query()
            {
                Dictionary<string, string> dic = new Dictionary<string, string>
                {
                    { "uuid", uuid },
                    { "courseId", CourseId.ToString() }
                };

                StringBuilder sb = new StringBuilder();
                foreach (var item in dic)
                {
                    sb.Append($"{item.Key}={item.Value}&");
                }

                using (UnityWebRequest www = UnityWebRequest.Get($"{ urlQueryUserName}?{sb}"))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                        responseAction.Invoke(new UserInformation());
                    }
                    else
                    {
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0&&jObject.Count>=5)
                        {
                            //responseAction?.Invoke(jObject.ToObject<UserInformation>(new JsonSerializer() { NullValueHandling = NullValueHandling.Ignore }));
                            UserInformation userInformation = new UserInformation()
                            {
                                classId = jObject["classId"].ToObject<string>() == null ? -1 : jObject["classId"].ToObject<int>(),
                                collegeId = jObject["collegeId"].ToObject<string>() == null ? -1 : jObject["collegeId"].ToObject<int>(),
                                userName = jObject["userName"].ToObject<string>(),
                                userCode=jObject["userCode"].ToObject<string>()
                            };
                            responseAction?.Invoke(userInformation);
                            if (jObject["classId"].ToObject<string>() == null)
                            {
                                _Log("当前课程ID下未添加当前用户");
                            }
                        }
                        else
                        {
                            responseAction.Invoke(new UserInformation());
                            errorAction.Invoke(www.downloadHandler.text);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 通过UUID获取用户名
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">回调</param>
        /// <param name="errorAction">请求错误回调</param>
        public static void QueryUserNameByUUID(string uuid, Action<string> responseAction, Action<string> errorAction)
        {
            //QueryUserInformationByUUID(uuid, inf => { responseAction(inf.userName); }, errorAction);
            Instance.StartCoroutine(Query());

            IEnumerator Query()
            {
                Dictionary<string, string> dic = new Dictionary<string, string>
                {
                    { "uuid", uuid },
                };
                StringBuilder sb = new StringBuilder();
                foreach (var item in dic)
                {
                    sb.Append($"{item.Key}={item.Value}&");
                }

                using (UnityWebRequest www = UnityWebRequest.Get($"{ urlFindNameByUUID}?{sb}"))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        errorAction?.Invoke(www.error);
                        responseAction.Invoke("");
                    }
                    else
                    {
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() == 0)
                        {
                            string userName = jObject["data"]["data"].ToObject<string>();
                            responseAction(userName);
                        }
                        else
                        {
                            responseAction.Invoke("");
                            errorAction.Invoke(www.downloadHandler.text);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 获取 Ilab 用户名
        /// </summary>
        public static void QueryIlabUserName(Action<string> responseAction, Action<string> errorAction)
        {
            JObject jObject = new JObject();
            jObject["courseId"] = CourseId;
            jObject["secret"] = secret;
            jObject["ticket"] = ticket;
            jObject["appId"] = appId;
            _Log(jObject.ToString());
            byte[] postBytes = Encoding.Default.GetBytes(jObject.ToString());
            Instance.StartCoroutine(Post());

            IEnumerator Post()
            {
                yield return new WaitForEndOfFrame();
                UnityWebRequest www = new UnityWebRequest(urlQueryIlabUserInfo, "POST");
                www.uploadHandler = (UploadHandler)new UploadHandlerRaw(postBytes);
                www.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                yield return www.SendWebRequest();
                if (www.isNetworkError || www.isHttpError)
                {
                    _Log(www.error);
                    errorAction?.Invoke(www.error);
                }
                else
                {
                    _Log(www.downloadHandler.text);
                    
                    JObject result = JObject.Parse(www.downloadHandler.text);
                    if (result != null)
                        responseAction?.Invoke(result["uname"].ToString());
                    else responseAction?.Invoke("");
                    //moniterId = result["datas"].ToObject<int>();
                }
            }

        }

        /// <summary>
        /// 获取头像（Sprite）
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">回调</param>
        public static void GetHead(string uuid, Action<Sprite> responseAction)
        {
            GetHead(uuid, sp =>
            {
                if (sp == null)
                {
                    responseAction?.Invoke(null);
                    return;
                }
                Sprite sprite = Sprite.Create(sp, new Rect(0, 0, sp.width, sp.height), new Vector2(0.5f, 0.5f));
                responseAction?.Invoke(sprite);
            });
        }

        /// <summary>
        /// 获取头像（Texture2D）
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">回调</param>
        public static void GetHead(string uuid, Action<Texture2D> responseAction)
        {
            GetHeadURL(uuid, url =>
            {
                if (url == string.Empty)
                {
                    responseAction?.Invoke(null);
                    return;
                }

                Instance.StartCoroutine(Get());

                IEnumerator Get()
                {
                    UnityWebRequest www = new UnityWebRequest(url);
                    DownloadHandlerTexture texture = new DownloadHandlerTexture(true);
                    www.downloadHandler = texture;
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        Texture2D tex = new Texture2D(texture.texture.width, texture.texture.height);
                        tex = texture.texture;
                        responseAction?.Invoke(tex);
                    }
                }
            });
        }

        /// <summary>
        /// 获取头像的url
        /// </summary>
        /// <param name="uuid">用户ID</param>
        /// <param name="responseAction">回调</param>
        public static void GetHeadURL(string uuid, Action<string> responseAction)
        {
            //WWWForm form = new WWWForm();
            //form.AddField("uuid", uuid);
            string url = $"{urlGetHead}?uuid={uuid}";
            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Get(url))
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

        /// <summary>
        /// 获取用户角色
        /// </summary>
        /// <param name="uuid"></param>
        /// <param name="courseId"></param>
        /// <param name="action"></param>
        public static void GetUserRole(Action<int> action)
        {
            WWWForm form = new WWWForm();
            form.AddField("uuid", UUID);
            form.AddField("courseId", CourseId);
            Instance.StartCoroutine(GetRole(urlGetUserRole, action));
            IEnumerator GetRole(string url, Action<int> act)
            {
                using (UnityWebRequest www = UnityWebRequest.Post(url, form))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        act?.Invoke(0);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject["code"].ToObject<int>() != -1)
                        {
                            act?.Invoke(jObject["role"].ToObject<int>());
                        }
                        else
                        {
                            act?.Invoke(0);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 获取用户名字
        /// </summary>
        /// <param name="responseAction"></param>
        /// <param name="errorAction"></param>
        public static void GetUserName(Action<string> responseAction, Action<string> errorAction)
        {
            if (ticket == "")
                QueryUserNameByUUID(UUID, responseAction, errorAction);
            else
                QueryIlabUserName(responseAction, errorAction);
        }

        /// <summary>
        /// 获取用户头像
        /// </summary>
        /// <param name="responseAction"></param>
        public static void GetUserHead(Action<Texture2D> responseAction)
        {
            GetHead(UUID, responseAction);
        }


        public static void GetUserInformation(Action<UserInformation> responseAction, Action<string> errorAction)
        {
            QueryUserInformationByUUID(UUID, responseAction, errorAction);
        }
    }
}