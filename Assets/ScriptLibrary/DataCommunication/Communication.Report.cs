
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.Report.cs
* 文件版本：1.0
* 创建时间：2022/03/23 10:08:24
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/
#pragma warning disable CS0618 //类型或成员已过时

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WisdomTree.Common.Function
{
    /// <summary>
    ///
    /// </summary>
    public partial class Communication
    {
        private static readonly string urlReport = "https://virtualcourse.zhihuishu.com/report/saveReport";
        private static readonly string urlReportSchool = "https://school-platform.zhihuishu.com/spCourse/saveReport"; //校级平台

        //private static readonly string urlReportTest = "https://virtualcourse.zhihuishu.com/report/saveReportTest";

        private static readonly string urlOpenReport = "https://www.zhihuishu.com/virtual_portals_h5/virtualExperiment.html#/experReport/0/0/1/0/";
        private static readonly string urlOpenReportSchool = "https://cau.zhihuishu.com/schoolPlatform.html#/experReport/0/0/1/0/"; //校级平台
        /// <summary>
        /// 最基本的上传
        /// </summary>
        /// <param name="experimentReport">实验报告</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadReportBase(Report experimentReport, System.Action<string> responseAction = null)
        {
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(experimentReport);
            _Log(json);

            Post(urlReport, new Dictionary<string, string>() { { "jsonStr", json }, { "ticket", Ticket } }, p =>
            {
                try
                {
                    Newtonsoft.Json.Linq.JObject back = Newtonsoft.Json.Linq.JObject.Parse(p);
                    responseAction?.Invoke(urlOpenReport + back["courseId"].ToString() + "/0?reportId=" + back["reportId"].ToString());
                }
                catch
                {
                    responseAction?.Invoke("-1");
                }
            });
        }

        /// <summary>
        /// 最基本的上传 -校级平台
        /// </summary>
        /// <param name="experimentReport">实验报告</param>
        /// <param name="responseAction">响应事件</param>
        public static void UploadReportSchoolBase(Report experimentReport, System.Action<string> responseAction = null)
        {
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(experimentReport);
            _Log(json);

            Post(urlReportSchool, new Dictionary<string, string>() { { "jsonStr", json }, { "ticket", Ticket } }, p =>
            {
                try
                {
                    Newtonsoft.Json.Linq.JObject back = Newtonsoft.Json.Linq.JObject.Parse(p);
                    responseAction?.Invoke(urlOpenReportSchool + experimentReport.courseId + "/0?reportId=" + back["reportId"].ToString() + "&schoolid = 0");
                }
                catch
                {
                    responseAction?.Invoke("-1");
                }
            });
        }

        /// <summary>
        /// 基础上传方法
        /// </summary>
        /// <param name="uuid"></param>
        /// <param name="experimentId"></param>
        /// <param name="courseId"></param>
        /// <param name="startTime"></param>
        /// <param name="endTime"></param>
        /// <param name="score"></param>
        /// <param name="reportSummary"></param>
        /// <param name="reportModels"></param>
        /// <param name="responseAction"></param>
        /// <param name="status"></param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        public static void UploadReportBase(string uuid, int experimentId, int courseId, string stepId, string taskId, string recordId, int platformType, long startTime, long endTime, double score, string reportSummary, Model[] reportModels, Step[] steps, System.Action<string> responseAction = null, int status = 1, string reportName = "")
        {
            int timeUsed = (int)((endTime - startTime) * 0.001f);

           var appidTemp = Ticket == string.Empty ? string.Empty : AppId;
           var secretTemp = Ticket == string.Empty ? string.Empty : Secret;

            if (score < 0 || score > 100)
            {
                Debug.LogWarning($"实验报告分值异常，请检查实验赋分逻辑。 分值：{score}");
                score = Mathf.Clamp((int)score, 0, 100);
            }

            Report.Create(uuid, experimentId, courseId, stepId, taskId, recordId, platformType, startTime, endTime, timeUsed, score, reportSummary, reportModels, report =>
            {
                if (IsSchoolPlatform)
                    UploadReportSchoolBase(report, responseAction);
                else
                    UploadReportBase(report, responseAction);
            }, status, steps, appidTemp, secretTemp, reportName);
        }

        /// <summary>
        /// 花式上传的基本方法
        /// </summary>
        /// <param name="startTime">实验开始时间</param>
        /// <param name="endTime">实验结束时间</param>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="steps">步骤</param>
        /// <param name="reportModels">模块</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        public static void UploadReportBase(System.DateTime startTime, System.DateTime endTime, double score, string reportSummary, Model[] reportModels, Step[] steps, System.Action<string> responseAction = null, int status = 1, string reportName = "")
        {
            long startTimestamp = DateTimeToTimestamp(startTime);
            long endTimestamp = DateTimeToTimestamp(endTime);

            UploadReportBase(UUID, ExperimentId, CourseId, StepId, TaskId, RecordId, PlatformType, startTimestamp, endTimestamp, score, reportSummary, reportModels, steps, responseAction, status, reportName);
        }

        /// <summary>
        /// 上传实验报告（只上传分数）
        /// </summary>
        /// <param name="score">分数</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        public static void UploadReport(double score, System.Action<string> responseAction = null, string reportName = "")
        {
            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, ExperimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, "", new Model[0], new Step[0], responseAction, reportName: reportName);
            });
        }

        /// <summary>
        /// 上传实验报告
        /// </summary>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReport(double score, string reportSummary, System.Action<string> responseAction, params Model[] reportModels)
        {
            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, ExperimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, reportSummary, reportModels, new Step[0], responseAction);
            });
        }

        /// <summary>
        /// 上传实验报告
        /// </summary>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReport(double score, string reportSummary,
            System.Action<string> responseAction, string reportName, params Model[] reportModels)
        {
            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID,
                    ExperimentId,
                    CourseId,
                    StepId,
                    TaskId,
                    RecordId,
                    PlatformType,
                    loadOverTime,
                    endTime,
                    score,
                    reportSummary,
                    reportModels,
                    new Step[0],
                    responseAction,
                    reportName: reportName);
            });
        }

        /// <summary>
        /// 上传实验报告（需要对接ilab）
        /// </summary>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="steps">步骤（ilab对接内容，需提供十步以上）</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReport(double score, string reportSummary, System.Action<string> responseAction, Step[] steps, params Model[] reportModels)
        {
            //if (steps.Length < 10)
            //{
            //    Debug.LogError("步骤需要大于等于十步");
            //    return;
            //}

            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, ExperimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, reportSummary, reportModels, steps, responseAction);
            });
        }

        /// <summary>
        /// 上传实验报告（需要对接ilab）
        /// </summary>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="steps">步骤（ilab对接内容，需提供十步以上）</param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReport(double score, string reportSummary,string reportName, System.Action<string> responseAction, Step[] steps,  params Model[] reportModels)
        {
            //if (steps.Length < 10)
            //{
            //    Debug.LogError("步骤需要大于等于十步");
            //    return;
            //}

            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, ExperimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, reportSummary, reportModels, steps, responseAction, reportName: reportName);
            });
        }

        /// <summary>
        /// 上传实验报告
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="steps">步骤</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReportByExperimentId(int experimentId, double score, string reportSummary, System.Action<string> responseAction, Step[] steps, params Model[] reportModels)
        {
            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, experimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, reportSummary, reportModels, steps, responseAction);
            });
        }

        /// <summary>
        /// 上传实验报告
        /// </summary>
        /// <param name="experimentId">实验ID</param>
        /// <param name="score">分数</param>
        /// <param name="reportSummary">实验报告总结</param>
        /// <param name="responseAction">响应事件</param>
        /// <param name="steps">步骤</param>
        /// <param name="reportName">报告名称(课程主页显示用)</param>
        /// <param name="reportModels">模块</param>
        public static void UploadReportByExperimentId(int experimentId, double score, string reportSummary,string reportName, System.Action<string> responseAction, Step[] steps,  params Model[] reportModels)
        {
            GetTimestamp(endTime =>
            {
                UploadReportBase(UUID, experimentId, CourseId, StepId, TaskId, RecordId, PlatformType, loadOverTime, endTime, score, reportSummary, reportModels, steps, responseAction, reportName: reportName);
            });
        }


        /// <summary>
        /// 打开实验报告
        /// </summary>
        /// <param name="urlReport">报告链接</param>
        /// <param name="isOnBlankPage">是否在新页面打开</param>
        public static void OpenWebReport(string urlReport)
        {
            _Log($"window.open('{urlReport}, _blank')");

            if (Application.platform == RuntimePlatform.WindowsEditor || isLocalLogin)
            {
                Application.OpenURL(urlReport);
            }

            Application.ExternalEval($"window.open('{urlReport}& _blank')");
        }


        /// <summary>
        /// 实验报告模块
        /// </summary>
        public class _Model
        {
            /// <summary>
            /// 标题
            /// </summary>
            public string name = "";
            /// <summary>
            /// 实验报告内容
            /// </summary>
            public _Content[] reportContents = new _Content[0];

            public _Model() { }
        }

        /// <summary>
        /// 实验报告模块内容
        /// </summary>
        public class _Content
        {
            /// <summary>
            /// 图表名称
            /// </summary>
            public string name = "";
            /// <summary>
            /// 图片url（解析imagesForUser自动添加，不需要传参）
            /// </summary>
            public string[] images = new string[] { };
            /// <summary>
            /// 图片类型(static 静态图, dynamic 动态图（多张轮播）, none 无图)
            /// </summary>
            public string imageType = "none";
            /// <summary>
            /// 报告类型，为"inputs"或"script"，其中"inputs"和"script"只有一个有内容另一个传空字符串
            /// </summary>
            public string type = "script";
            /// <summary>
            /// 填写参数
            /// </summary>
            public Dictionary<string, double> inputs = new Dictionary<string, double>();
            /// <summary>
            /// 自主编程脚本，需要把脚本字符串中的"都改为'，双引号都改为单引号    （无脚本需求时，默认为文本内容）
            /// </summary>
            public string script = "";

            public File[] datas = new File[] { };
        }

        /// <summary>
        /// 文件类（用于音频、视频、文本、可预览文件等的上传）
        /// </summary>
        public class File
        {
            /// <summary>
            /// 文件名
            /// </summary>
            public string fileName = "";
            /// <summary>
            /// 文件链接
            /// </summary>
            public string url = "";
            /// <summary>
            /// 文件类型 1:音频、2:视频、3:图片、4:可预览文档、0:其它
            /// </summary>
            public int type = 0;
            /// <summary>
            /// 文件ID
            /// </summary>
            public int fileID = 0;
            /// <summary>
            /// 文件序号
            /// </summary>
            public int fileOrder = 0;

            public File() { }
            public File(string fileName, string url, int type, int fileID, int fileOrder) { this.fileName = fileName; this.url = url; this.type = type; this.fileID = fileID; this.fileOrder = fileOrder; }
        }

        public class StudentInformation
        {
            /// <summary>
            /// ID
            /// </summary>
            public int id;
            /// <summary>
            /// 学生ID
            /// </summary>
            public int studentId;
            /// <summary>
            /// 学生姓名
            /// </summary>
            public string studentName;
            /// <summary>
            /// 班级ID
            /// </summary>
            public int classId;
            /// <summary>
            /// 班级名
            /// </summary>
            public string className;
            /// <summary>
            /// 学院ID
            /// </summary>
            public int collegeId;
            /// <summary>
            /// 学院名
            /// </summary>
            public string collegeName;
            /// <summary>
            /// 学校ID
            /// </summary>
            public int schoolId;
            /// <summary>
            /// 学校名
            /// </summary>
            public string schoolName;
            /// <summary>
            ///
            /// </summary>
            public string code;
            /// <summary>
            /// 手机号
            /// </summary>
            public string phoneNumber;
            /// <summary>
            /// 课程ID
            /// </summary>
            public int courseId;
            /// <summary>
            /// 学期ID
            /// </summary>
            public int termId;
            /// <summary>
            /// 消息
            /// </summary>
            public string msg;
            /// <summary>
            /// _UUID
            /// </summary>
            public string uuid;
        }

        public class UserInformation
        {
            /// <summary>
            /// 班级ID
            /// </summary>
            public int classId;
            /// <summary>
            /// 学院ID
            /// </summary>
            public int collegeId;
            /// <summary>
            /// 用户名
            /// </summary>
            public string userName;
            /// <summary>
            /// 学号
            /// </summary>
            public string userCode;
        }

    }


    // 辅助方法
    public partial class Communication
    {

        private static readonly string urlGetTime = "https://studyservice.zhihuishu.com/api/stuExperiment/systemTime";


        /// <summary>
        /// 获取时间（服务器获取失败则取本地时间）
        /// </summary>
        /// <param name="responseAction">当前时间</param>
        public static void GetTime(System.Action<string> responseAction, string format = "yyyy/MM/dd HH:mm:ss")
        {
            Instance.StartCoroutine(_GetTime());

            IEnumerator _GetTime()
            {
                using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequest.Get(urlGetTime))
                {
                    yield return www.SendWebRequest();

                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseAction?.Invoke(System.DateTime.Now.ToString(format));
                    }
                    else
                    {
                        Newtonsoft.Json.Linq.JObject jObject = Newtonsoft.Json.Linq.JObject.Parse(www.downloadHandler.text);
                        responseAction?.Invoke(ConvertStringToDateTime(jObject["data"].ToObject<long>()).ToString(format));
                    }
                }
            }
        }

        /// <summary>
        /// 时间戳转时间
        /// </summary>
        /// <param name="timeStamp">时间戳</param>
        /// <returns></returns>
        internal static System.DateTime ConvertStringToDateTime(long timeStamp)
        {
            System.DateTime dtStart = System.TimeZone.CurrentTimeZone.ToLocalTime(new System.DateTime(1970, 1, 1));
            long lTime = long.Parse(timeStamp + "0000");
            System.TimeSpan toNow = new System.TimeSpan(lTime);
            return dtStart.Add(toNow);
        }

        /// <summary>
        /// 获取时间戳
        /// </summary>
        /// <param name="responseAction"></param>
        internal static void GetTimestamp(System.Action<long> responseAction)
        {
            Instance.StartCoroutine(_GetTime());
            IEnumerator _GetTime()
            {
                using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequest.Get(urlGetTime))
                {
                    yield return www.SendWebRequest();

                    if (www.isNetworkError || www.isHttpError)
                    {
                        _Log(www.error);
                        responseAction?.Invoke(DateTimeToTimestamp(System.DateTime.Now));
                    }
                    else
                    {
                        Newtonsoft.Json.Linq.JObject jObject = Newtonsoft.Json.Linq.JObject.Parse(www.downloadHandler.text);

                        responseAction?.Invoke(jObject["data"].ToObject<long>());

                    }
                }
            }
        }

        /// <summary>
        /// 时间转时间戳
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        internal static long DateTimeToTimestamp(System.DateTime dateTime)
        {
            System.DateTime startTime = System.TimeZone.CurrentTimeZone.ToLocalTime(new System.DateTime(1970, 1, 1));
            return (long)(dateTime - startTime).TotalMilliseconds;
        }

    }
    /// <summary>
    /// 实验报告
    /// </summary>
    public class Report
    {
        /// <summary>
        /// 登陆验证的时候会获取到
        /// </summary>
        public string uuid;
        /// <summary>
        /// 实验ID
        /// </summary>
        public int experimentId;
        /// <summary>
        /// 课程ID
        /// </summary>
        public int courseId;
        /// <summary>
        /// 步骤ID
        /// </summary>
        public string stepId;
        /// <summary>
        /// 任务ID
        /// </summary>
        public string taskId;

        /// <summary>
        /// 实验报告 记录ID
        /// </summary>
        public string recordId;

        /// <summary>
        /// 对接平台 1：重庆市级平台 0：Ilab+其他省区平台
        /// </summary>
        public int platformType;
        /// <summary>
        /// 实验开始时间，时间戳
        /// </summary>
        public long startTime;
        /// <summary>
        /// 实验结束时间，时间戳
        /// </summary>
        public long endTime;
        /// <summary>
        /// 实验用时（单位秒）
        /// </summary>
        public int timeUsed;
        /// <summary>
        /// 实验结果（1 - 完成；2 - 未完成）
        /// </summary>
        public int status;
        /// <summary>
        /// 分数
        /// </summary>
        public double score;
        /// <summary>
        /// 由“实验空间”分配给实验教学项目的编号
        /// </summary>
        public string appid = "";
        /// <summary>
        ///
        /// </summary>
        public string secret = "";
        /// <summary>
        /// 步骤详情
        /// </summary>
        public Step[] steps = new Step[0];
        /// <summary>
        /// 实验报告总结
        /// </summary>
        public string ReportSummary;
        /// <summary>
        /// 实验报告模块
        /// </summary>
        public Communication._Model[] reportModels = new Communication._Model[0];
        /// <summary>
        /// 报告名称(课程主页显示用)
        /// </summary>
        public string reportName;

        private Report() { }

        public static void Create(string uuid, int experimentId, int courseId, string stepId, string taskId, string recordId, int platformType, long startTime, long endTime, int timeUsed, double score, string ReportSummary, Model[] reportModels, System.Action<Report> endAction, int status, Step[] steps, string appid, string secret, string reportName)
        {
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i].StepJudge() == false)
                {
                    return;
                }

                if (i + 1 < steps.Length && steps[i].endTime >= steps[i + 1].startTime)
                {
                    Debug.LogWarning($"步骤{steps[i].seq}的结束时间({steps[i].endTime})大于等于步骤{steps[i + 1].seq}的开始时间({steps[i + 1].startTime})");
                }
            }

            if (steps.Length > 0 && steps[0].startTime <= startTime)
            {
                Debug.LogWarning($"步骤{steps[0].seq}的开始时间({steps[0].startTime})小于等于实验的开始时间({startTime})");
            }
            if (steps.Length > 0 && steps[steps.Length - 1].endTime >= endTime)
            {
                Debug.LogWarning($"步骤{steps[steps.Length - 1].seq}的结束时间({steps[steps.Length - 1].endTime})大于等于实验的结束时间({endTime})");
            }

            Communication.Instance.StartCoroutine(Continue());
            IEnumerator Continue()
            {
                List<Communication._Model> models = new List<Communication._Model>();
                for (int i = 0; i < reportModels.Length; i++)
                {
                    List<Communication._Content> experimentReportContentForJsons = new List<Communication._Content>();
                    for (int j = 0; j < reportModels[i].contentBuilders.Length; j++)
                    {
                        Content content = reportModels[i].contentBuilders[j];
                        yield return Communication.Instance.StartCoroutine(content.ToContent(contentr =>
                        {
                            experimentReportContentForJsons.Add(contentr);
                        }));
                    }
                    models.Add(new Communication._Model() { name = reportModels[i].name, reportContents = experimentReportContentForJsons.ToArray() });
                }
                endAction.Invoke(new Report(uuid, experimentId, courseId, stepId, taskId, recordId, platformType, startTime, endTime, timeUsed, score, ReportSummary, models.ToArray(), status, steps, appid, secret, reportName));
            }
        }

        public Report(string uuid, int experimentId, int courseId, string stepId, string taskId, string recordId, int platformType, long startTime, long endTime, int timeUsed, double score, string ReportSummary, Communication._Model[] reportModels, int status, Step[] steps, string appid, string secret, string reportName)
        {
            this.uuid = uuid;
            this.experimentId = experimentId;
            this.courseId = courseId;
            this.stepId = stepId;
            this.taskId = taskId;
            this.recordId = recordId;
            this.platformType = platformType;
            this.startTime = startTime;
            this.endTime = endTime;
            this.timeUsed = timeUsed;
            this.status = status;
            this.score = score;
            this.ReportSummary = ReportSummary;
            this.reportModels = reportModels;
            this.steps = steps;
            this.appid = appid;
            this.secret = secret;
            this.reportName = reportName;
        }
    }

    /// <summary>
    /// 实验报告模块
    /// </summary>
    public class Model
    {
        public string name;
        public Content[] contentBuilders;

        /// <summary>
        /// 一级菜单
        /// </summary>
        /// <param name="name">一级菜单标题</param>
        /// <param name="contentBuilders">一级菜单内容</param>
        public Model(string name, params Content[] contentBuilders)
        {
            this.name = name;
            this.contentBuilders = contentBuilders;
        }
    }

    /// <summary>
    /// 实验报告模块内容
    /// </summary>
    public class Content
    {
        /// <summary>
        /// 图片类型
        /// </summary>
        public enum ImageType
        {
            Static,
            Dynamic,
            None
        }

        /// <summary>
        /// 报告类型
        /// </summary>
        public enum Type
        {
            Script,
            Inputs
        }

        /// <summary>
        /// 图表名称
        /// </summary>
        public string name = "";
        /// <summary>
        /// 图片url（解析imagesForUser自动添加，不需要传参）
        /// </summary>
        public Texture2D[] images = new Texture2D[] { };
        /// <summary>
        /// 图片类型(static 静态图, dynamic 动态图（多张轮播）, none 无图)
        /// </summary>
        public ImageType imageType = ImageType.None;
        /// <summary>
        /// 报告类型，为"inputs"或"script"，其中"inputs"和"script"只有一个有内容另一个传空字符串
        /// </summary>
        public Type type = Type.Script;
        /// <summary>
        /// 填写参数
        /// </summary>
        public Dictionary<string, double> inputs = new Dictionary<string, double>();
        /// <summary>
        /// 自主编程脚本，需要把脚本字符串中的"都改为'，双引号都改为单引号    （无脚本需求时，默认为文本内容）
        /// </summary>
        public string script = "";

        /// <summary>
        /// 文件
        /// </summary>
        public (string name, byte[] data)[] datas = new (string name, byte[] data)[] { };
        public Communication.File[] files = new Communication.File[] { };

        private Content() { }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="image">图片内容</param>
        public Content(string name, Texture2D image)
        {
            this.name = name;
            this.images = new Texture2D[] { image };
            this.imageType = ImageType.Static;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="images">图片序列</param>
        /// <param name="imageType">图片类型（动图，多图）</param>
        public Content(string name, Texture2D[] images, ImageType imageType)
        {
            this.name = name;
            this.images = images;
            this.imageType = imageType;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="inputs">键值对内容</param>
        public Content(string name, Dictionary<string, double> inputs)
        {
            this.name = name;
            this.imageType = ImageType.None;
            this.type = Type.Inputs;
            this.inputs = inputs;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="text">文本内容</param>
        public Content(string name, string text)
        {
            this.name = name;
            this.imageType = ImageType.None;
            this.type = Type.Script;
            this.script = text;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="image">图片内容</param>
        /// <param name="text">文本内容</param>
        public Content(string name, Texture2D image, string text)
        {
            this.name = name;
            this.images = new Texture2D[] { image };
            this.imageType = ImageType.Static;
            this.type = Type.Script;
            this.script = text;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="images">图片序列</param>
        /// <param name="imageType">图片类型（动图，多图）</param>
        /// <param name="text">文本内容</param>
        public Content(string name, Texture2D[] images, ImageType imageType, string text)
        {
            this.name = name;
            this.images = new Texture2D[] { images[0], images[1] };
            this.imageType = imageType;
            this.type = Type.Script;
            this.script = text;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="image">图片内容</param>
        /// <param name="inputs">键值对内容</param>
        public Content(string name, Texture2D image, Dictionary<string, double> inputs)
        {
            this.name = name;
            this.images = new Texture2D[] { image };
            this.imageType = ImageType.Static;
            this.type = Type.Script;
            this.inputs = inputs;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="datas">文件</param>
        public Content(string name, params (string name, byte[] data)[] datas)
        {
            this.name = name;
            this.datas = datas;
        }

        /// <summary>
        /// 二级菜单
        /// </summary>
        /// <param name="name">二级菜单标题</param>
        /// <param name="files">文件</param>
        public Content(string name, params Communication.File[] files)
        {
            this.name = name;
            this.files = files;
        }
        internal IEnumerator ToContent(System.Action<Communication._Content> endAction)
        {
            #region 图片上传
            Dictionary<int, string> urls = new Dictionary<int, string>();
            List<string> urls2 = new List<string>();
            for (int j = 0; j < images.Length; j++)
            {
                int index = j;
                Communication.UploadImage(images[j], str =>
                {
                    Newtonsoft.Json.Linq.JObject jObject = Newtonsoft.Json.Linq.JObject.Parse(str);
                    urls.Add(index, jObject["imageUrl"].ToString());
                });
            }
            yield return new WaitUntil(() => urls.Count == images.Length);
            for (int j = 0; j < images.Length; j++)
            {
                urls2.Add(urls[j]);
            }
            #endregion

            #region 文件上传
            Dictionary<int, string> urlsFile = new Dictionary<int, string>();
            List<Communication.File> filesTemp = new List<Communication.File>() { };
            int idUrlsFile = 0;
            for (int i = 0; i < datas.Length; i++)
            {
                if (datas[i].name != "")
                {
                    int indexTemp = i;
                    Communication.UploadFile(datas[i].data, datas[i].name, str =>
                    {
                        Newtonsoft.Json.Linq.JObject jObject = Newtonsoft.Json.Linq.JObject.Parse(str);
                        Newtonsoft.Json.Linq.JObject jObject2 = Newtonsoft.Json.Linq.JObject.Parse(jObject["rt"].ToString());
                        filesTemp.Add(new Communication.File(jObject2["fileName"].ToString(), jObject2["url"].ToString(), jObject2["type"].ToObject<int>(), jObject2["fileId"].ToObject<int>(), indexTemp));
                        urlsFile.Add(idUrlsFile, jObject2["url"].ToString());
                        idUrlsFile++;
                    });
                }
            }
            yield return new WaitUntil(() => urlsFile.Count == datas.Length);
            #endregion
            filesTemp.AddRange(files);
            endAction.Invoke(new Communication._Content()
            {
                name = name,
                imageType = imageType.ToString().ToLower(),
                type = type.ToString().ToLower(),
                inputs = inputs,
                script = script,
                images = urls2.ToArray(),
                datas = filesTemp.ToArray()
            });
        }
    }

    /// <summary>
    /// 步骤详情
    /// </summary>
    public class Step
    {
        /// <summary>
        /// 实验步骤序号
        /// </summary>
        public int seq = 0;

        /// <summary>
        /// 步骤名称（20字以内）
        /// </summary>
        public string title = "";

        /// <summary>
        /// 实验步骤开始时间
        /// </summary>
        public long startTime = 0;

        /// <summary>
        /// 实验步骤结束时间
        /// </summary>
        public long endTime = 0;

        /// <summary>
        /// 实验步骤用时（单位秒）
        /// </summary>
        public int timeUsed = 0;

        /// <summary>
        /// 实验步骤合理用时（单位秒）
        /// </summary>
        public int expectTime = 0;

        /// <summary>
        /// 实验步骤得分（0 <voffset=-0.4em>~</voffset>100，百分制）
        /// </summary>
        public int score = 0;

        /// <summary>
        /// 实验步骤满分（0 <voffset=-0.4em>~</voffset>100，百分制）
        /// </summary>
        public int maxScore = 0;

        /// <summary>
        /// 实验步骤操作次数
        /// </summary>
        public int repeatCount = 1;

        /// <summary>
        /// 步骤评价（200字以内）
        /// </summary>
        public string evaluation = "";

        /// <summary>
        /// 赋分模型（200字以内）
        /// </summary>
        public string scoringModel = "";

        /// <summary>
        /// 备注（200字以内）
        /// </summary>
        public string remarks = "";

        public Step() { }
        /// <summary>
        /// 构造
        /// </summary>
        /// <param name="seq">实验步骤序号</param>
        /// <param name="title">步骤名称（20字以内）</param>
        /// <param name="startTime">实验步骤开始时间</param>
        /// <param name="endTime">实验步骤结束时间</param>
        /// <param name="expectTime">实验步骤合理用时（单位秒）</param>
        /// <param name="score">实验步骤得分</param>
        /// <param name="maxScore">实验步骤满分</param>
        /// <param name="repeatCount">实验步骤操作次数</param>
        /// <param name="evaluation">步骤评价</param>
        /// <param name="scoringModel">赋分模型</param>
        /// <param name="remarks">备注</param>
        public Step(int seq, string title, System.DateTime startTime, System.DateTime endTime, int expectTime, int score, int maxScore, int repeatCount, string evaluation, string scoringModel, string remarks = "")
        {
            this.seq = seq;
            this.title = title;
            this.startTime = Communication.DateTimeToTimestamp(startTime);
            this.endTime = Communication.DateTimeToTimestamp(endTime);
            this.timeUsed = (int)((this.endTime - this.startTime) * 0.001f);
            this.expectTime = expectTime;
            this.score = score;
            this.maxScore = maxScore;
            this.repeatCount = repeatCount;
            this.evaluation = evaluation;
            this.scoringModel = scoringModel;
            this.remarks = remarks;

            StepJudge();
        }

        public bool StepJudge()
        {
            if (title == "")
            {
                Debug.LogError($"步骤{seq}的“步骤名称(title)”不可为空");
                return false;
            }
            if (evaluation == "")
            {
                Debug.LogError($"步骤{seq}的“步骤评价(evaluation)”不可为空");
                return false;
            }
            if (scoringModel == "")
            {
                Debug.LogError($"步骤{seq}的“赋分模型(scoringModel)”不可为空");
                return false;
            }
            if ((this.endTime - this.startTime) <= 0)
            {
                Debug.LogError($"步骤{seq}用时错误");
                return false;
            }

            return true;
        }
    }
}
#pragma warning restore CS0618 //类型或成员已过时
