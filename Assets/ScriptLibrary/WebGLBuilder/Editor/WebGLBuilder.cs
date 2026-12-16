
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：BuildWebGL.cs
* 文件版本：1.0
* 创建时间：2020/06/08 03:10:12
* 作者名称：WangGuanNan
* 文件描述：

*****************************************************/

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
using System.IO;
using UnityEditor.Callbacks;
using System.Text.RegularExpressions;
using System.Reflection;
using Mono.Cecil;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class WebGLBuilder : EditorWindow
    {
        [MenuItem("File/Build WebGL", priority = 215)]
        public static void Open()
        {
            WebGLBuilder window = GetWindow<WebGLBuilder>("WebGLBuilder");
            window.position = new Rect(0, 0, 1080, 560);
            window.Show();
        }

        List<EditorBuildSettingsScene> editorBuildSettingsScenes = new List<EditorBuildSettingsScene>();
        List<string> outScenes;
        List<string> allScenes;
        Vector2 m_Scroll;
        Vector2 m_Scroll2;
        string productName;
        bool isOffLine;

        private void OnEnable()
        {
            allScenes = new List<string>(GetAllScenes());
            outScenes = new List<string>();
            editorBuildSettingsScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            SetOutScenes();
        }

        private string[] GetAllScenes()
        {
            return Array.ConvertAll(new DirectoryInfo(Application.dataPath).GetFiles("*.unity", SearchOption.AllDirectories), p => p.FullName.Replace("\\", "/").Replace(Application.dataPath, "Assets"));
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(30);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(Screen.width / 2));
            EditorGUILayout.LabelField("Scenes In Build");
            //EditorExtension.BeginContents();
            m_Scroll = GUILayout.BeginScrollView(m_Scroll, GUILayout.Height(300));
            for (int i = 0; i < editorBuildSettingsScenes.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();

                editorBuildSettingsScenes[i].enabled = EditorGUILayout.ToggleLeft(editorBuildSettingsScenes[i].path, editorBuildSettingsScenes[i].enabled);

                EditorGUI.BeginDisabledGroup(i == 0);
                if (GUILayout.Button("↑", GUILayout.Width(20), GUILayout.Height(20)))
                {
                    EditorBuildSettingsScene temp = editorBuildSettingsScenes[i];
                    editorBuildSettingsScenes[i] = editorBuildSettingsScenes[i - 1];
                    editorBuildSettingsScenes[i - 1] = temp;
                }
                EditorGUI.EndDisabledGroup();
                EditorGUI.BeginDisabledGroup(i == editorBuildSettingsScenes.Count - 1);
                if (GUILayout.Button("↓", GUILayout.Width(20), GUILayout.Height(20)))
                {
                    EditorBuildSettingsScene temp = editorBuildSettingsScenes[i];
                    editorBuildSettingsScenes[i] = editorBuildSettingsScenes[i + 1];
                    editorBuildSettingsScenes[i + 1] = temp;
                }
                EditorGUI.EndDisabledGroup();
                if (GUILayout.Button("→", GUILayout.Width(20), GUILayout.Height(20)))
                {
                    editorBuildSettingsScenes.RemoveAt(i);
                    SetOutScenes();
                }
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            //EditorExtension.EndContents();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(Screen.width / 2));
            EditorGUILayout.LabelField("Scenes Not In Build");
            //EditorExtension.BeginContents();
            m_Scroll2 = GUILayout.BeginScrollView(m_Scroll2, GUILayout.Height(300));
            for (int i = 0; i < outScenes.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("←", GUILayout.Width(20), GUILayout.Height(20)))
                {
                    editorBuildSettingsScenes.Add(new EditorBuildSettingsScene(outScenes[i], true));
                    SetOutScenes();
                    EditorGUILayout.EndHorizontal();
                    GUILayout.EndScrollView();
                    //EditorExtension.EndContents();
                    EditorGUILayout.EndVertical();

                    EditorGUILayout.EndHorizontal();
                    return;
                }
                EditorGUILayout.LabelField(outScenes[i]);
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            //EditorExtension.EndContents();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(40);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("", GUILayout.Width(60));
            EditorGUILayout.LabelField("请输入扩展内存量：", GUILayout.Width(150));
            //BuilderSettings.SetInt("TOTAL_MEMORY", int.Parse(EditorGUILayout.TextField(BuilderSettings.GetInt("TOTAL_MEMORY").ToString())));
            EditorGUILayout.LabelField("M", GUILayout.Width(80));
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(20);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("", GUILayout.Width(60));
            isOffLine= EditorGUILayout.Toggle("是否使用离线模版：",isOffLine );
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(20);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("", GUILayout.Width(60));
            GUI.skin.button.alignment = TextAnchor.MiddleCenter;
            if (GUILayout.Button("Build", GUILayout.Height(30)))
            {
                Save();
                SetWebGL();
            }
            EditorGUILayout.LabelField("", GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();
        }

        private void OnDisable()
        {
            Save();
        }

        private void Save()
        {
            EditorBuildSettings.scenes = editorBuildSettingsScenes.ToArray();
        }

        private void SetOutScenes()
        {
            outScenes.Clear();
            for (int i = 0; i < allScenes.Count; i++)
            {
                if (editorBuildSettingsScenes.FindIndex(p => p.path == allScenes[i]) == -1)
                {
                    outScenes.Add(allScenes[i]);
                }
            }
        }

        private void SetWebGL()
        {
            PlayerSettings.productName = Application.productName;
            string productNamePlayerSettings = PlayerSettings.productName;

            #region 工程名合法性判断
            Regex rxCN = new Regex("^[\u4e00-\u9fa5]$");//中文
            Regex rxEN = new Regex("^[a-zA-Z]$");//英文
            Regex rxNO = new Regex("^[0-9]$");//数字

            //if (rxNO.IsMatch(productNamePlayerSettings[0].ToString()))
            //{
            //    EditorUtility.DisplayDialog("错误提示", "工程名不可以数字开头", "OK");
            //    return;
            //}
            //else if (productNamePlayerSettings[0] == '_')
            //{
            //    EditorUtility.DisplayDialog("错误提示", "工程名不可以下划线开头", "OK");
            //    return;
            //}

            //for (int i = 0; i < productNamePlayerSettings.Length; i++)
            //{
            //    if (rxCN.IsMatch(productNamePlayerSettings[i].ToString()))//匹配到中文的字符
            //    {
            //        EditorUtility.DisplayDialog("错误提示", "工程名不可包含中文", "OK");
            //        return;
            //    }
            //    else if (!rxEN.IsMatch(productNamePlayerSettings[i].ToString()) && !rxNO.IsMatch(productNamePlayerSettings[i].ToString()))//匹配到非英文和数字的字符
            //    {
            //        if (productNamePlayerSettings[i] != '_')//匹配到非下划线的字符
            //        {
            //            EditorUtility.DisplayDialog("错误提示", "工程名不可包含除下划线以外的特殊字符", "OK");
            //            return;
            //        }
            //    }
            //}
            #endregion
            #region //检查是否调用上传实验报告接口
            MethodInfo[] methodInfos = Array.FindAll(typeof(Communication).GetMethods(BindingFlags.Public | BindingFlags.Static), p => p.Name == "UploadReport");
            int callCount=0; 
            foreach (MethodInfo methodInfo in methodInfos)
            {
                List<List<MethodReference>> r = DependentHelp.BuildDependency(methodInfo);
                for (int i = 0; i < r.Count; i++)
                {
                    if(r[i][0].DeclaringType.ToString()!= "WisdomTree.Common.Function.Communication")
                        callCount++;
                }
            }
            if (callCount == 0)
            {
                EditorUtility.DisplayDialog("错误提示", "项目内未调用实验报告上传接口", "OK");
                return;
            }
            #endregion

            PlayerSettings.companyName = "zhihuishu";
            
            PlayerSettings.bundleVersion = DateTime.Now.ToString("yyyyMMddHHmmss");
            
#if(UNITY_2021_2_OR_NEWER)
            PlayerSettings.WebGL.template = "PROJECT:ZHS2021";
#elif (UNITY_2019_1_OR_NEWER)
            if (isOffLine)
                PlayerSettings.WebGL.template = "PROJECT:ZHS_OffLine";
            else
                PlayerSettings.WebGL.template = "PROJECT:ZHS";
#endif
            this.productName = PlayerSettings.productName.ToLower().Replace("_", "");
            DirectoryInfo directory = new DirectoryInfo(Application.dataPath.Replace("Assets", "Output\\" + productName + DateTime.Now.ToString("yyyyMMddHHmm")));
            if (!directory.Exists)
            {
                directory.Create();
            }
            BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, directory.FullName, BuildTarget.WebGL, BuildOptions.None);
        }

        [PostProcessBuild(1)]
        public static void AfterBuild(BuildTarget target, string pathToBuiltProject)
        {
            Debug.Log("Build Sucess =>" + pathToBuiltProject);

            ChangeIndexContent(pathToBuiltProject, () => { Application.OpenURL(pathToBuiltProject); });
            ChangeJsonContent(pathToBuiltProject);
        }

        private static void ChangeIndexContent(string pathToBuiltProject, Action callback)
        {
            string indexName = pathToBuiltProject + "/index.html";

            if (!System.IO.File.Exists(indexName)) return;

            StreamReader fileStream = System.IO.File.OpenText(indexName); 
            string allText = fileStream.ReadToEnd();
            
            allText = allText.Replace("%BundleVersion%", $"\"{PlayerSettings.bundleVersion}\"");
            
            //string version = BuilderSettings.GetInt("version").ToString();
            //allText = allText.Replace("#VersionLabel#", $"V{version.Substring(0,1)}.{(int.Parse(version.Substring(1, 2)))}.{int.Parse(version.Substring(3, 2))}");
            allText = allText.Replace("%Author%", EditorPrefs.HasKey("Author") ? EditorPrefs.GetString("Author") : "Unknown");
		    #region 设置DataCommunicationVersion版本
            TextAsset textAsset =
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/ScriptLibrary/DataCommunication/package.json");

            if (textAsset != null)
            {
                allText = allText.Replace("%DataCommunicationVersion%", $"\"{textAsset.text}\"");
            }
            #endregion
			fileStream.Close();
            fileStream.Dispose();
            System.IO.File.WriteAllText(indexName, allText);
            //BuilderSettings.SetInt("version", BuilderSettings.GetInt("version") + 1);

            callback?.Invoke();
        }

        private static void ChangeJsonContent(string pathToBuiltProject)
        {
            //int memory = BuilderSettings.GetInt("TOTAL_MEMORY");

            //if (memory < 100) return;

            string[] temp = pathToBuiltProject.Split('/');
            string productName = temp[temp.Length - 1];
            string jsonName = pathToBuiltProject + "/Build/" + productName + ".json";

            if (!System.IO.File.Exists(jsonName)) return;

            List<string> jsonContent = new List<string>();
            jsonContent.AddRange(System.IO.File.ReadAllLines(jsonName));
            //jsonContent.Insert(1, $"\"TOTAL_MEMORY\": {memory * 1024 * 1024},");
            System.IO.File.WriteAllLines(jsonName, jsonContent);
        }
    }
}