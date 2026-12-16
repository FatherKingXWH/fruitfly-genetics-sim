using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Networking;

using Newtonsoft.Json.Linq;

namespace WisdomTree.Common.Function
{
    // 班级与其他人信息
    public partial class Communication
    {
        private static readonly string urlGetStudentListByClassId = "https://virtualcourse.zhihuishu.com/classInfo/getStudentListByClassId";

        private static readonly string urlGetClassIdsByKeyword = "https://virtualcourse.zhihuishu.com/classInfo/getClassIdsByKeyword";

        private static readonly string urlGetClassIdByClassName = "https://virtualcourse.zhihuishu.com/classInfo/getClassIdByClassName";

        private static readonly string urlGetAllClassIds = "https://virtualcourse.zhihuishu.com/classInfo/getAllClassIds";

        private static readonly string urlGetClassInfoByClassId = "https://virtualcourse.zhihuishu.com/classInfo/getClassInfoByClassId";
        
        /// <summary>
        /// 根据班级id查询学生列表
        /// </summary>
        /// <param name="classId">班级ID</param>
        /// <param name="responseAction">回调</param>
        public static void GetStudentListByClassId(int classId, Action<List<StudentInformation>> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("courseId", CourseId);
            form.AddField("classId", classId);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetStudentListByClassId, form))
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
                        if (jObject != null && jObject["students"] != null)
                        {
                            responseAction?.Invoke(jObject["students"].ToObject<List<StudentInformation>>());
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
        /// 根据关键字模糊查找班级id列表
        /// </summary>
        /// <param name="keyword">关键字</param>
        /// <param name="responseAction">回调</param>
        public static void GetClassIdsByKeyword(string keyword, Action<List<int>> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("courseId", CourseId);
            form.AddField("keyword", keyword);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetClassIdsByKeyword, form))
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
                        if (jObject != null && jObject["classIds"] != null)
                        {
                            responseAction?.Invoke(jObject["classIds"].ToObject<List<int>>());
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
        /// 根据关键字精确查找班级id
        /// </summary>
        /// <param name="className">班级名</param>
        /// <param name="responseAction">回调</param>
        public static void GetClassIdByClassName(string className, Action<int> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("courseId", CourseId);
            form.AddField("className", className);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetClassIdByClassName, form))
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
                        if (jObject != null && jObject["classId"] != null)
                        {
                            responseAction?.Invoke(jObject["classId"].ToObject<int>());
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
        /// 查找所有班级id列表
        /// </summary>
        /// <param name="responseAction">回调</param>
        public static void GetAllClassIds(Action<List<int>> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("courseId", CourseId);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetAllClassIds, form))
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
                        if (jObject != null && jObject["classIds"] != null)
                        {
                            responseAction?.Invoke(jObject["classIds"].ToObject<List<int>>());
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
        /// 根据班级id查询班级信息，如班级名称
        /// </summary>
        /// <param name="classId">班级ID</param>
        /// <param name="responseAction">回调</param>
        public static void GetClassInfoByClassId(int classId, Action<string> responseAction)
        {
            WWWForm form = new WWWForm();
            form.AddField("courseId", CourseId);
            form.AddField("classId", classId);

            Instance.StartCoroutine(Get());

            IEnumerator Get()
            {
                using (UnityWebRequest www = UnityWebRequest.Post(urlGetClassInfoByClassId, form))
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
                        if (jObject != null && jObject["classInfo"] != null)
                        {
                            responseAction?.Invoke(jObject["classInfo"].ToString());
                        }
                        else
                        {
                            _Log("error:" + www.downloadHandler.text);
                        }
                    }
                }
            }
        }
    }
}