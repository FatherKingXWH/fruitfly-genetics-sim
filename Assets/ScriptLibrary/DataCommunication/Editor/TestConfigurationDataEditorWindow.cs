/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：TestConfigurationDataEditorWindow.cs
* 文件版本：1.0
* 创建时间：2023/06/08 02:13:11
* 作者名称：TZY
* 文件描述：

*****************************************************/

using UnityEngine;
using System.IO;
using UnityEditor;
using static UnityEditor.EditorApplication;

namespace WisdomTree.Common.Function
{
    /// <summary>
    ///
    /// </summary>
    [InitializeOnLoad]
    public class TestConfigurationDataEditorWindow : EditorWindow
    {
        private const int WindowWidth = 300; // 窗口宽度
        private const int WindowHeight = 350; // 窗口高度
        private Vector2 _scrollPos;
        private static TestConfigurationData testConfigurationData;
        private static string filePath;

        private static string FilePath
        {
            get
            {
                if (string.IsNullOrEmpty(filePath))
                    filePath = Application.streamingAssetsPath + "/TestConfigurationData.txt";
                return filePath;
            }
        }

        static TestConfigurationDataEditorWindow()
        {
            delayCall += InitializeOnLoad;
        }

        static void InitializeOnLoad()
        {
            CheckConfig();
            // 移除EditorApplication.delayCall事件，以免重复调用
            delayCall -= InitializeOnLoad;
        }

        [MenuItem("WisdomTree/编辑测试配置")]
        public static void OpenWindow()
        {
            // 创建窗口实例并设置初始位置为居中显示
            TestConfigurationDataEditorWindow window =
                (TestConfigurationDataEditorWindow)GetWindow(typeof(TestConfigurationDataEditorWindow), false,
                    "用户基础测试数据");
            window.position = new Rect(Screen.width / 2 - WindowWidth / 2,
                Screen.height / 2 - WindowHeight / 2,
                WindowWidth, WindowHeight);
            window.Show();
        }

        private void OnEnable()
        {
            CheckConfig();

            StreamReader fileStream = File.OpenText(FilePath);

            string str = fileStream.ReadToEnd();
            // 进行反序列化
            testConfigurationData = JsonUtility.FromJson<TestConfigurationData>(str);


            fileStream.Close();

            fileStream.Dispose();
        }

        /// <summary>
        /// 检查本地配置文件，没有就创建。
        /// </summary>
        private static void CheckConfig()
        {
            // 判断目录是否存在
            if (!Directory.Exists(Application.streamingAssetsPath))
            {
                // 目录不存在，创建一个新的目录
                Directory.CreateDirectory(Application.streamingAssetsPath);
            }

            // 判断文件是否存在
            if (!File.Exists(FilePath))
            {
                // 文件不存在，创建一个新的文件
                testConfigurationData = new TestConfigurationData();
                Save();
            }
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("CourseId:", GUILayout.Width(100));
            testConfigurationData.CourseId = EditorGUILayout.IntField(testConfigurationData.CourseId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("ExperimentId:", GUILayout.Width(100));
            testConfigurationData.ExperimentId = EditorGUILayout.IntField(testConfigurationData.ExperimentId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("UUID1:", GUILayout.Width(100));
            testConfigurationData.UUID1 = EditorGUILayout.TextField(testConfigurationData.UUID1);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("UUID2:", GUILayout.Width(100));
            testConfigurationData.UUID2 = EditorGUILayout.TextField(testConfigurationData.UUID2);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("选择用户:", GUILayout.Width(100));
            testConfigurationData.SelectUserIndex =
                (int)(Euuid)EditorGUILayout.EnumPopup((Euuid)testConfigurationData.SelectUserIndex);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("是否是校级平台:", GUILayout.Width(100));
            testConfigurationData.IsSchoolPlatform = EditorGUILayout.Toggle(testConfigurationData.IsSchoolPlatform);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("TaskId:", GUILayout.Width(100));
            testConfigurationData.TaskId = EditorGUILayout.TextField(testConfigurationData.TaskId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("StepId:", GUILayout.Width(100));
            testConfigurationData.StepId = EditorGUILayout.TextField(testConfigurationData.StepId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("RecordId:", GUILayout.Width(100));
            testConfigurationData.RecordId = EditorGUILayout.TextField(testConfigurationData.RecordId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("AppId:", GUILayout.Width(100));
            testConfigurationData.AppId = EditorGUILayout.TextField(testConfigurationData.AppId);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Secret:", GUILayout.Width(100));
            testConfigurationData.Secret = EditorGUILayout.TextArea(testConfigurationData.Secret);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Ticket:", GUILayout.Width(100));
            testConfigurationData.Ticket = EditorGUILayout.TextArea(testConfigurationData.Ticket);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("日志开关:", GUILayout.Width(100));
            testConfigurationData.LogSwitch = EditorGUILayout.Toggle(testConfigurationData.LogSwitch);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("本地登录:", GUILayout.Width(100));
            testConfigurationData.LocalLogin = EditorGUILayout.Toggle(testConfigurationData.LocalLogin);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();

            DrawLink("打开常用接口", "https://ar.zhihuishu.com/Communication/Index.html");

            DrawLink("打开文件上传",
                "https://base1.zhihuishu.com/able-commons/resources/cdn/letv/uploadLetvTest.jsp?tdsourcetag=s_pctim_aiomsg");

            if (GUILayout.Button("Save"))
            {
                Save();
            }
        }

        private void DrawLink(string linkText, string url)
        {
            // 绘制一个带链接的文本
            GUI.skin.label.richText = true;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUIContent textContent = new GUIContent("<color=#FF0000>" + linkText + "</color>");
            Rect textRect = GUILayoutUtility.GetRect(textContent, GUI.skin.label);
            GUI.Label(textRect, textContent);

            // 为文本矩形添加鼠标手势，监听鼠标点击事件
            if (textRect.Contains(Event.current.mousePosition))
            {
                EditorGUIUtility.AddCursorRect(textRect, MouseCursor.Link);
                if (Event.current.type == EventType.MouseUp && Event.current.button == 0)
                {
                    // 用户单击了链接文本，打开链接
                    Application.OpenURL(url);
                }
            }
        }

        private static void Save()
        {
            string str = JsonUtility.ToJson(testConfigurationData, true);
            File.WriteAllText(FilePath, str);
            AssetDatabase.Refresh();
            Debug.Log("配置文件保存成功");
        }

        public enum Euuid
        {
            游客,
            用户1,
            用户2
        }
    }
}