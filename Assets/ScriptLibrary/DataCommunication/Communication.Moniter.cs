
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communicatio.Moniter.cs
* 文件版本：1.0
* 创建时间：2022/06/06 11:28:36
* 作者名称：CJQ
* 文件描述：实验资源监测

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;
using System.Text;

namespace WisdomTree.Common.Function
{
    public partial class Communication
    {
        //接口文档 https://c6luz3s8zh.feishu.cn/docs/doccnSociiBgvImEpA4GVNZyfxc
        private static string urlMonitor = "https://virtualcourse.zhihuishu.com/monitor/saveOrUpdate";
        private static long openLinkTime; //打开实验链接时间
        private static long loadOverTime; //实验加载完成时间
        private static long shutOffTime; //实验关闭时间
        private static int moniterId; //检测返回Id
         
        private void OnDestroy()
        {
            if(hasInit)
                UploadExitMoniter();
        }
        private static void InitEvent_Moniter()
        {
            RegisterReceiveAction("getOpenLinkTime", data => {
                openLinkTime = long.Parse(data.Split('=')[1]);
                UploadBeginMoniter();
            });
            GetTimestamp(p => { 
                loadOverTime = p;
                if (Application.platform == RuntimePlatform.WebGLPlayer)
                    SendHtml("getOpenLinkTime", "openLinkTime");
                else
                {
                    openLinkTime = loadOverTime;
                    UploadBeginMoniter();
                }
            });
        }
        /// <summary>
        /// 上传 打开链接时间 实验加载完时间
        /// </summary>
        private static void UploadBeginMoniter() 
        {
            JObject jObject = new JObject();
            jObject["uuid"] = UUID;
            jObject["courseId"] = CourseId;
            jObject["experimentId"] = ExperimentId;
            jObject["openLinkTime"] = openLinkTime.ToString();
            jObject["loadOverTime"] = loadOverTime.ToString();
            _Log(jObject.ToString());
            byte[] postBytes = Encoding.Default.GetBytes(jObject.ToString());
            Instance.StartCoroutine(uploadMonitor());

            IEnumerator uploadMonitor()
            {
                yield return new WaitForEndOfFrame();
                UnityWebRequest www = new UnityWebRequest(urlMonitor,"POST");
                www.uploadHandler = (UploadHandler)new UploadHandlerRaw(postBytes);
                www.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                yield return www.SendWebRequest();
                if (www.isNetworkError || www.isHttpError)
                {
                    _Log(www.error);
                }
                else
                {
                    _Log(www.downloadHandler.text);
                    JObject result = JObject.Parse(www.downloadHandler.text);
                    moniterId = result["datas"].ToObject<int>();
                    _Log(moniterId.ToString());
                }
            }
        }
        /// <summary>
        /// 实验退出 上传 实验关闭时间
        /// </summary>
        private static void UploadExitMoniter()
        {
            shutOffTime = DateTimeToTimestamp(System.DateTime.Now);
            JObject jObject = new JObject();
            jObject["id"] = moniterId;
            jObject["shutOffTime"] = shutOffTime.ToString();
            byte[] postBytes = Encoding.Default.GetBytes(jObject.ToString());
            Debug.Log(jObject.ToString());
            UnityWebRequest www = new UnityWebRequest(urlMonitor, "POST");
            www.uploadHandler = (UploadHandler)new UploadHandlerRaw(postBytes);
            www.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SendWebRequest();
        }
    }
}