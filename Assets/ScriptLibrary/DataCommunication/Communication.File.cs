
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.File.cs
* 文件版本：1.0
* 创建时间：2022/03/23 10:41:44
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using System;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 文件上传与下载
    /// </summary>
    public partial class Communication
    {

        private static readonly string urlReportFile = "https://newbase.zhihuishu.com/upload/commonUploadFile";

        private static readonly string urlReportImage = "https://virtualcourse.zhihuishu.com/report/uploadReportImage";

        private static int uploadImageTimes = 3;

        /// <summary>
        /// 下载图片
        /// </summary>
        /// <param name="urls"></param>
        /// <param name="action"></param>
        public static void DownloadImage(string url, Action<Texture2D> action)
        {
            WWWForm form = new WWWForm();
            form.AddField("uuid", UUID);
            form.AddField("experimentId", ExperimentId);
            form.AddField("courseId", CourseId);
            Instance.StartCoroutine(Get(action));
            IEnumerator Get(Action<Texture2D> act)
            {
                using (UnityWebRequest www = UnityWebRequest.Get(url))
                {
                    yield return www.SendWebRequest();
                    _Log(url);
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        Texture2D tex = new Texture2D(1, 1);
                        tex.LoadImage(www.downloadHandler.data);
                        _Log(www.downloadHandler.text);
                        act?.Invoke(tex);
                    }
                }
            }
        }

        /// <summary>
        /// 下载文件
        /// </summary>
        /// <param name="urls"></param>
        /// <param name="action"></param>
        public static void DownloadFile(string url, Action<byte[]> action)
        {
            WWWForm form = new WWWForm();
            form.AddField("uuid", UUID);
            form.AddField("experimentId", ExperimentId);
            form.AddField("courseId", CourseId);
            Instance.StartCoroutine(Get(action));
            IEnumerator Get(Action<byte[]> act)
            {
                using (UnityWebRequest www = UnityWebRequest.Get(url))
                {
                    yield return www.SendWebRequest();
                    _Log(url);
                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                    }
                    else
                    {
                        act?.Invoke(www.downloadHandler.data);
                    }
                }
            }
        }

        /// <summary>
        /// 上传图片
        /// </summary>
        /// <param name="texture">图片</param>
        /// <param name="tryTime">上传尝试次数</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadImage(Texture2D texture, Action<string> responseAction)
        {
            int timeUploadPicture = 0;
            Instance.StartCoroutine(UploadTexture());

            /// <summary>
            /// 上传图片
            /// </summary>
            /// <param name="url">url</param>
            /// <param name="uuid">uuid</param>
            /// <param name="texture">图片</param>
            /// <param name="responseAction">响应事件</param>
            /// <returns></returns>
            IEnumerator UploadTexture()
            {
                UnityWebRequest webRequest = new UnityWebRequest(urlReportImage, "POST");
                WWWForm form = new WWWForm();
                form.AddField("uuid", UUID);
                form.AddBinaryData("imageFile", texture.EncodeToPNG());

                using (UnityWebRequest www = UnityWebRequest.Post(urlReportImage, form))
                {
                    yield return www.SendWebRequest();

                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        _Log("重新上传");
                        if (timeUploadPicture >= uploadImageTimes)
                        {
                            Debug.LogError("图片 " + texture.name + " 上传失败！");
                            timeUploadPicture = 0;

                            responseAction.Invoke("失败");
                        }
                        else
                        {
                            Instance.StartCoroutine(UploadTexture());
                        }
                        timeUploadPicture++;
                    }
                    else
                    {
                        _Log("图片 " + texture.name + " 上传完成!");
                        _Log(www.downloadHandler.text);
                        responseAction.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }

        /// <summary>
        /// 上传文件
        /// </summary>
        /// <param name="texture">图片</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadFile(byte[] datas, string fileName, Action<string> responseAction)
        {
            int timeUploadPicture = 0;
            Instance.StartCoroutine(UploadFile());

            /// <summary>
            /// 上传图片
            /// </summary>
            /// <param name="url">url</param>
            /// <param name="uuid">uuid</param>
            /// <param name="texture">图片</param>
            /// <param name="responseAction">响应事件</param>
            /// <returns></returns>
            IEnumerator UploadFile()
            {
                WWWForm form = new WWWForm();
                form.AddBinaryData("file", datas, fileName);

                using (UnityWebRequest www = UnityWebRequest.Post(urlReportFile, form))
                {
                    yield return www.SendWebRequest();

                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        _Log("重新上传");
                        if (timeUploadPicture >= uploadImageTimes)
                        {
                            Debug.LogError("文件 " + fileName + " 上传失败！");
                            timeUploadPicture = 0;

                            responseAction.Invoke("失败");
                        }
                        else
                        {
                            Instance.StartCoroutine(UploadFile());
                        }
                        timeUploadPicture++;
                    }
                    else
                    {
                        _Log("文件 " + fileName + " 上传完成!");
                        _Log(www.downloadHandler.text);
                        responseAction.Invoke(www.downloadHandler.text);
                    }
                }
            }
        }

    }
}