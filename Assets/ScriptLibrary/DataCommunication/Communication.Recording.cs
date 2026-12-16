using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WisdomTree.Common.Function
{
    public partial class Communication
    {
        #region 录音

        private static Action<File> audioCallback;
        private static Action<float> audioPlayCallback;
        private static Action<bool> microphoneStateaCallback;
        private string recognitionStr; //语音识别内容
        private static Action<string> recognitionCallback; //语音识别回调

        public delegate void recognitionDel(string str);

        public static recognitionDel recognitionEven; //语音识别回调

        /// <summary>
        /// 开始录音
        /// </summary>
        /// <param name="callback"></param>
        public static void StartRecording(Action<bool> callback)
        {
            microphoneStateaCallback = callback;
            SendHtml("startRecording", "audio");
        }

        /// <summary>
        /// 结束录音
        /// </summary>
        public static void StopRecording()
        {
            SendHtml("stopRecording", "audio");
        }

        /// <summary>
        /// 播放录音
        /// </summary>
        public static void PlayRecording(Action<float> callback = null)
        {
            SendHtml("playRecording", "audio");
            audioPlayCallback = callback;
        }

        /// <summary>
        /// 停止播放
        /// </summary>
        public static void StopPlay()
        {
            SendHtml("stopPlay", "audio");
        }

        /// <summary>
        /// 暂停播放
        /// </summary>
        public static void PausePlay()
        {
            SendHtml("pausePlay", "audio");
        }

        /// <summary>
        /// 继续播放
        /// </summary>
        public static void ContinuePlay()
        {
            SendHtml("continuePlay", "audio");
        }

        /// <summary>
        /// 上传录音
        /// </summary>
        /// <param name="callback"></param>
        public static void UploadRecording(Action<File> callback)
        {
            SendHtml("uploadRecording", "audio");
            audioCallback = callback;
        }

        public static void RegiserRecognition(Action<string> callback) //注册语音识别事件
        {
            recognitionCallback = callback;
        }

        #endregion

        #region 录屏

        private static Action<File> uploadUrlCallBack;
        private static Action<string> uploadErrorCallBack;
        private static Queue<string> recordUrls = new Queue<string>();

        public static Queue<string> RecordUrls
        {
            get { return recordUrls; }
        }

        /// <summary>
        /// 开始录屏
        /// </summary>
        public static void StartRecordScreen()
        {
            SendHtml("startRecordScreen", "screen");
        }

        /// <summary>
        /// 结束录屏
        /// </summary>
        public static void StopRecordScreen()
        {
            SendHtml("stopRecordScreen", "screen");
        }

        /// <summary>
        /// 下载录屏到本地
        /// </summary>
        public static void DownloadRecordScreen()
        {
            SendHtml("downloadRecordScreen", "screen");
        }

        /// <summary>
        /// 上传录屏到服务器 回调返回
        /// </summary>
        /// <param name="responceCallBack">上传成功 返回视频URL</param>
        /// <param name="errorCallBack">上传失败 回调</param>
        public static void UploadRecordScreen(Action<File> responceCallBack, Action<string> errorCallBack)
        {
            SendHtml("uploadRecordScreen", "screen");
            uploadUrlCallBack = responceCallBack;
            uploadErrorCallBack = errorCallBack;
        }

        #endregion

        private static void InitEvent_Recording()
        {
            RegisterReceiveAction("getAudio", data =>
            {
                string audioData = data.Split('=')[1] == null ? "" : data.Split('=')[1];
                _Log(audioData);

                try
                {
                    JObject jObject = JObject.Parse(audioData);
                    File datas = new File()
                    {
                        url = jObject["url"].ToString(),
                        type = jObject["type"].ToObject<int>(),
                        fileID = jObject["fileId"].ToObject<int>()
                    };
                    audioCallback?.Invoke(datas);
                }
                catch (Exception e)
                {
                    _Log(e.ToString());
                }
            });
            RegisterReceiveAction("microphoneState", data =>
            {
                string state = (data.Split('=')[1] == null || data.Split('=')[1].StartsWith("undefined"))
                    ? "0"
                    : data.Split('=')[1];
                microphoneStateaCallback?.Invoke(state == "1");
            });
            RegisterReceiveAction("playAudio", data => { audioPlayCallback?.Invoke(float.Parse(data.Split('=')[1])); });

            RegisterReceiveAction("uploadVideoOK", data =>
            {
                string rt = data.Split(new string[] {"uploadVideoOK_"}, StringSplitOptions.None).Length > 1
                    ? data.Split(new string[] {"uploadVideoOK_"}, StringSplitOptions.None)[1]
                    : "";
                try
                {
                    JObject jObject = JObject.Parse(rt);

                    File datas = new File()
                    {
                        url = jObject["url"].ToString(),
                        type = jObject["type"].ToObject<int>(),
                        fileID = jObject["fileId"].ToObject<int>(),
                    };
                    uploadUrlCallBack?.Invoke(datas);
                    recordUrls.Enqueue(datas.url);
                    Debug.Log($"url:{datas.url}  fileId:{datas.fileID}");
                }
                catch (Exception e)
                {
                    _Log(e.ToString());
                }
            });
            RegisterReceiveAction("uploadVideoError", data => { uploadErrorCallBack?.Invoke(data); });
            //录屏响应 收到开始录屏才可以点击结束，程序自行判断
            RegisterReceiveAction("startRecordScreen", data => { });

            RegisterReceiveAction("recognitionCallBack", data =>
            {
                string result = data.Split(new string[] {"recognitionCallBack_"}, StringSplitOptions.None).Length > 1
                    ? data.Split(new string[] {"recognitionCallBack_"}, StringSplitOptions.None)[1]
                    : "";
                if (result != "")
                {
                    recognitionCallback?.Invoke(result);
                    recognitionEven?.Invoke(result);
                    Debug.Log("语音识别结果:" + result);
                }
            });
        }
    }
}