/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.cs
* 文件版本：1.0
* 创建时间：2020/06/15 04:29:47
* 作者名称：WangGuanNan
* 文件描述：

*****************************************************/

#pragma warning disable IDE0051 // 删除未使用的私有成员


using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using Newtonsoft.Json.Linq;
using System.Runtime.InteropServices;
using System.Xml;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 数据通信
    /// </summary>
    public partial class Communication : MonoBehaviour
    {
        [DllImport("__Internal")]
        public static extern void _SendHtml(string key, string param);

        public static void SendHtml(string key, string param)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                _SendHtml(key, param);
            }
            else
            {
                Debug.LogWarning($"当前平台调用SendHtml方法(key:{key}, param:{param})不可用");
            }
        }

        public static Communication Instance;

        private static Dictionary<string, Action<string>> receiveActionDic = new Dictionary<string, Action<string>>();

        private static bool hasInit = false;

        private static bool isLoadLocalConfig = false;

        /// <summary>
        /// 本地登录模式
        /// </summary>
        private static bool isLocalLogin = false;

        public static bool Log = false;

        /// <summary>
        /// 初始化调用方法
        /// </summary>
        /// <param name="action"></param>
        public static void Init(Action action)
        {
#if UNITY_EDITOR
            Instance.StartCoroutine(WaitAfterInit());
            IEnumerator WaitAfterInit()
            {
                yield return new WaitUntil(() => isLoadLocalConfig);
                action?.Invoke();
            }
#else
            Instance.StartCoroutine(WaitAfterInit());

            IEnumerator WaitAfterInit()
            {
                yield return new WaitUntil(() => hasInit);
                action?.Invoke();
            }
#endif
        }

        /// <summary>
        /// 初始化
        /// </summary>kl
        [RuntimeInitializeOnLoadMethod]
        private static void _Init()
        {
            Debug.Log("DataCommunicationVersion 1.3.15");
            GameObject communicationObj = new GameObject("_Communication");
            DontDestroyOnLoad(communicationObj);
            Instance = communicationObj.AddComponent<Communication>();
            InitEvent();
        }

        /// <summary>
        /// 初始化事件
        /// </summary>
        private static void InitEvent()
        {
            InitEvent_BaseInfo();
            InitEvent_Cloud();
            InitEvent_Recording();
			InitEvent_ChatGPT();
            Instance.StartCoroutine(WaitAfterInit());

            IEnumerator WaitAfterInit()
            {
                yield return new WaitUntil(() => hasInit);
                InitEvent_Moniter(); //开始监测
                InitEvent_Step();
            }
        }

        /// <summary>
        /// 注册html接收信息
        /// </summary>
        /// <param name="identifier"></param>
        /// <param name="action"></param>
        public static void RegisterReceiveAction(string identifier, Action<string> action)
        {
            if (!receiveActionDic.ContainsKey(identifier))
            {
                receiveActionDic.Add(identifier, action);
            }
            else
            {
                _Log("已经注册" + identifier);
            }
        }

        /// <summary>
        /// 接收js消息被动方法
        /// </summary>
        /// <param name="data"></param>
        private void Receive(string data)
        {
            int index = data.IndexOf('_');
            string identifier = data.Substring(0, index);
            string value = data.Substring(index + 1, data.Length - index - 1);

            _Log(data);
            if (receiveActionDic.ContainsKey(identifier))
            {
                _Log(identifier);
                receiveActionDic[identifier].Invoke(data);
            }
        }

        /// <summary>
        /// 执行js脚本
        /// </summary>
        /// <param name="script"></param>
        public static void Eval(string script)
        {
            SendHtml("eval", script);
        }

        private static void Post(string url, Dictionary<string, string> dic, Action<string> responseAction)
        {
            WWWForm form = new WWWForm();
            foreach (var item in dic)
            {
                form.AddField(item.Key, item.Value);
            }

            Post(url, form, responseAction);
        }

        private static void Post(string url, WWWForm form, Action<string> responseAction)
        {
            Instance.StartCoroutine(Send());

            IEnumerator Send()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(url, form))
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

        private static void Get(string url, Dictionary<string, string> dic, Action<string> responseAction)
        {
            Instance.StartCoroutine(Send());

            IEnumerator Send()
            {
                StringBuilder builder = new StringBuilder();

                if (dic != null)
                {
                    builder.Append("?");
                    foreach (var item in dic)
                    {
                        builder.Append(item.Key + "=" + item.Value + "&");
                    }
                }

                using (UnityWebRequest www = UnityWebRequest.Get(url + builder.ToString()))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseAction?.Invoke(www.error);
                    }
                    else
                    {
                        _Log(www.downloadHandler.text);
                        responseAction?.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }

        private static void _Log(string message)
        {
            if (Log)
            {
                Debug.Log(message);
            }
        }
    }

    // 用户基础数据
    public partial class Communication
    {
        /// <summary>
        /// 实验id
        /// </summary>
        public static int ExperimentId
        {
            get => hasInit ? experimentId : experimentIdTest;
            set => experimentIdTest = value;
        }

        /// <summary>
        /// 课程id
        /// </summary>
        public static int CourseId
        {
            get => hasInit ? courseId : courseIdTest;
            set => courseIdTest = value;
        }

        /// <summary>
        /// 用户id
        /// </summary>
        public static string UUID
        {
            get => hasInit ? _UUID : testUUID;
            set => testUUID = value;
        }

        /// <summary>
        /// 任务Id
        /// </summary>
        public static string TaskId
        {
            get => hasInit ? taskId : taskIdTest;
            set => taskIdTest = value;
        }

        /// <summary>
        /// 步骤Id
        /// </summary>
        public static string StepId
        {
            get => hasInit ? stepId : stepIdTest;
            set => stepIdTest = value;
        }

        public static string RecordId
        {
            get => hasInit ? recordId : recordIdTest;
            set => recordIdTest = value;
        }

        /// <summary>
        /// 对接平台 1：重庆市级平台 0：Ilab+其他省区平台
        /// </summary>
        public static int PlatformType
        {
            get => platformType;
            set => platformType = value;
        }

        /// <summary>
        /// 实验地址的所有Get参数
        /// </summary>
        public static Dictionary<string, string> LocationParams
        {
            get => locationParams == null ? new Dictionary<string, string>() : locationParams;
        }

        /// <summary>
        /// 实验地址
        /// </summary>
        public static string LocationUrl
        {
            get => locationUrl;
        }

        /// <summary>
        /// 是否为校级平台实验
        /// </summary>
        public static bool IsSchoolPlatform
        {
            get => hasInit ? isSchoolPlatform : isSchoolPlatformTest;
        }

        public static string AppId
        {
            get => hasInit ? appId : appIdTest;
        }

        public static string Secret
        {
            get => hasInit ? secret : secretTest;
        }

        public static string Ticket
        {
            get => hasInit ? ticket : ticketTest;
        }

        /// <summary>
        /// 用户uuid
        /// </summary>
        private static string _UUID = "";

        private static int experimentId = 0;
        private static int courseId = 0;
        private static string appId = "";
        private static string appIdTest = "";
        private static string secret = "";
        private static string secretTest = "";
        private static string ticket = "";
        private static string ticketTest = "";
        private static string token = "Default";
        private static string taskId = "";
        private static string stepId = "";
        private static string recordId = "";
        private static int platformType = 0;

        private static int experimentIdTest;
        private static int courseIdTest;
        private static string uuidTest1;
        private static string uuidTest2;
        private static string taskIdTest;
        private static string stepIdTest;
        private static string recordIdTest;

        private static Dictionary<string, string> locationParams;
        private static string locationUrl = "";
        private static bool isSchoolPlatform;
        private static bool isSchoolPlatformTest;
        private static string testUUID = "0";

        private static readonly string urlGetTestUUID = "https://virtualcourse.zhihuishu.com/report/getUserIdByFlag";

        private static readonly string urlGetTestCourseId = "https://virtualcourse.zhihuishu.com/report/returnIds";

        public enum TestUser
        {
            /// <summary>
            /// 游客
            /// </summary>
            Nologin,

            /// <summary>
            /// 用户1
            /// </summary>
            User1,

            /// <summary>
            /// 用户2
            /// </summary>
            User2
        }

        /// <summary>
        /// 设置测试用户
        /// </summary>
        /// <param name="user"></param>
        public static void SetTestUser(TestUser user)
        {
            switch (user)
            {
                case TestUser.Nologin:
                    testUUID = "";
                    break;
                case TestUser.User1:
                    testUUID = uuidTest1;
                    break;
                case TestUser.User2:
                    testUUID = uuidTest2;
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// 发布dll时这里的方法要改
        /// </summary>
        private static void InitEvent_BaseInfo()
        {
            RegisterReceiveAction("getCookie",
                data =>
                {
                    _UUID = (data.Split('=')[1] == null || data.Split('=')[1].StartsWith("undefined"))
                        ? ""
                        : data.Split('=')[1];
                });
            RegisterReceiveAction("getToken", data =>
            {
                token = (data.Split('=')[1] == null || data.Split('=')[1].StartsWith("undefined"))
                    ? ""
                    : data.Replace(data.Split('=')[0] + "=", "");
                _Log("token设置为" + token);
            });
            RegisterReceiveAction("getAppId", data =>
            {
                appId = data.Split('=')[1];
                _Log("appId设置为" + appId);
            });
            RegisterReceiveAction("getSecret", data =>
            {
                secret = data.Replace(data.Split('=')[0] + "=", "");
                _Log("secret设置为" + secret);
            });
            RegisterReceiveAction("getTicket", data =>
            {
                ticket = data.Replace(data.Split('=')[0] + "=", "");
                _Log("ticket设置为" + ticket);
            });
            RegisterReceiveAction("getPlatformType", data =>
            {
                platformType = int.Parse(data.Split('=')[1]);
                Debug.Log("platformType" + data);
                _Log("platformType设置为" + platformType);
            });
            RegisterReceiveAction("getUrls", data =>
            {
                _Log(data);
                string urls = data.Replace(data.Split('=')[0] + "=", "");

                if (urls != "")
                {
                    ChangeVariable(urls);
                }

                //GetTimestamp(p => loadOverTime = p);

                void ChangeVariable(string config)
                {
                    JObject jObject = JObject.Parse(config);
                    Dictionary<string, string> dic = jObject.ToObject<Dictionary<string, string>>();

                    foreach (var item in dic)
                    {
                        if (item.Value == "") continue;
                        Instance.GetType().GetField(item.Key, BindingFlags.Static | BindingFlags.NonPublic)
                            .SetValue(Instance, item.Value);
                    }
                }
            });

            RegisterReceiveAction("getLocationParams", data =>
            {
                locationParams = new Dictionary<string, string>();
                //Debug.Log(data);
                foreach (string param in data.Split('#')[1].Split('&'))
                    locationParams.Add(param.Split('=')[0], param.Split('=').Length > 1 ? param.Split('=')[1] : "");

                Log = locationParams.ContainsKey("log") ? locationParams["log"] == "true" : false;
                experimentId = locationParams.ContainsKey("experimentId")
                    ? int.Parse(locationParams["experimentId"])
                    : 0;
                courseId = locationParams.ContainsKey("courseId") ? int.Parse(locationParams["courseId"]) : 0;
                stepId = locationParams.ContainsKey("stepId") ? locationParams["stepId"] : "";
                taskId = locationParams.ContainsKey("taskId") ? locationParams["taskId"] : "";
                recordId = locationParams.ContainsKey("recordId") ? locationParams["recordId"] : "";
                if (locationParams.ContainsKey("courseId") && locationParams.ContainsKey("experimentId"))
                    hasInit = true;
                _Log("初始化完成");
            });
            RegisterReceiveAction("getLocationUrl", data =>
            {
                locationUrl =
                    data.Split(new string[] { "getLocationUrl_locationUrl=" }, StringSplitOptions.None).Length > 1
                        ? data.Split(new string[] { "getLocationUrl_locationUrl=" }, StringSplitOptions.None)[1]
                        : "";
                isSchoolPlatform = locationUrl.Contains("schoolPlatform");
            });
            RegisterReceiveAction("command", data =>
            {
                string[] ss = data.Split('_');
                if (ss.Length == 0)
                {
                    return;
                }

                List<string> ls = new List<string>();
                for (int i = 2; i < ss.Length; i++)
                {
                    ls.Add(ss[i]);
                }

                CommandLog.Command(ss[1], ls.ToArray());
            });
            InitBaseInfo();
        }

        private static void InitBaseInfo()
        {
            ReadConfig();
            GetTimestamp(p => loadOverTime = p);
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                SendHtml("getUrls", "urls");
                SendHtml("getCookie", "uuid");
                SendHtml("getToken", "token");
                SendHtml("getAppId", "appId");
                SendHtml("getPlatformType", "platformType");
                SendHtml("getSecret", "secret");
                SendHtml("getTicket", "ticket");
                SendHtml("getLocationUrl", "locationUrl");
                SendHtml("getLocationParams", "locationParams");
            }
        }

        private static void GetTestUUID(TestUser user, Action<string> responseAction)
        {
            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Get($"{urlGetTestUUID}?flag={(int)user}"))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["uuid"] != null)
                        {
                            responseAction?.Invoke(jObject["uuid"].ToString());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }

        private static void GetTestCourseId(Action<(int courseId, int experimentId)> responseAction)
        {
            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Get(urlGetTestCourseId))
                {
                    yield return www.SendWebRequest();
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        JObject jObject = JObject.Parse(www.downloadHandler.text);
                        if (jObject != null && jObject["courseId"] != null)
                        {
                            responseAction?.Invoke((int.Parse(jObject["courseId"].ToString()),
                                int.Parse(jObject["experimentId"].ToString())));
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }

        private static void ReadConfig() //编辑器下读取测试配置
        {
            //EditorConfig config = (EditorConfig)Resources.Load("EditorConfig", typeof(EditorConfig));
            //Debug.Log($"读取测试配置：{JsonUtility.ToJson(config)}");
            //courseIdTest = config.CourseId;
            //experimentIdTest = config.ExperimentId;
            //uuidTest1 = config.UUID1;
            //uuidTest2 = config.UUID2;
            //isSchoolPlatform = config.IsSchoolPlatform;
            //taskIdTest = config.TaskId;
            //stepIdTest = config.StepId;
            //recordId = config.RecordId;
            //appId = config.AppId;
            //secret = config.Secret;
            //ticket = config.Ticket;

            Get($"{Application.streamingAssetsPath}/TestConfigurationData.txt", null, s =>
            {
                var data = JsonUtility.FromJson<TestConfigurationData>(s);
                courseIdTest = data.CourseId;
                experimentIdTest = data.ExperimentId;
                uuidTest1 = data.UUID1;
                uuidTest2 = data.UUID2;
                testUUID = data.SelectUserIndex == 1 ? data.UUID1 : data.SelectUserIndex == 2 ? data.UUID2 : "";
                isSchoolPlatformTest = data.IsSchoolPlatform;
                taskIdTest = data.TaskId;
                stepIdTest = data.StepId;
                recordIdTest = data.RecordId;
                appIdTest = data.AppId;
                secretTest = data.Secret;
                ticketTest = data.Ticket;
                Log = data.LogSwitch;
                isLocalLogin = data.LocalLogin;
                if (isLocalLogin)
                {
                    if (Application.platform != RuntimePlatform.WebGLPlayer)
                    {
                        Instantiate(Resources.Load<GameObject>("Canvas_UserLogin"));
                    }
                }
                isLoadLocalConfig = true;
                _Log($"下载测试配置{s}");
            });
        }

        public void OnLocalLogin(RootObject rootObject)
        {
            _UUID = rootObject.rt.uuid;
            //本地登录使用本地测试配置
            courseId = courseIdTest;
            experimentId = experimentIdTest;
            isSchoolPlatform = isSchoolPlatformTest;
            taskId = taskIdTest;
            stepId = stepIdTest;
            recordId = recordIdTest;
            appId = appIdTest;
            secret = secretTest;
            ticket = ticketTest;
            hasInit = true;
        }
    }
}
#pragma warning restore IDE0051 // 删除未使用的私有成员