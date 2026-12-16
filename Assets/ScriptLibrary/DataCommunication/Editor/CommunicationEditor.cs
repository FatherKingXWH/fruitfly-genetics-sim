
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.Step.cs
* 文件版本：1.0
* 创建时间：2022/07/04 03:55:05
* 作者名称：CJQ
* 文件描述：分步骤开发

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using System;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Xml;

namespace WisdomTree.Common.Function
{

    public class CommunicationEditor:EditorWindow
    {
        private Vector2 m_Scroll;
        private static List<SceneAsset> sceneSource;
        private static List<GameObject> startObj;
        private static StepData stepData;
        private static bool[] showFoldout;
        private static string xmlPath = @"Assets/WebGLTemplates/ZHS/Build/StepConfigure.xml";
        private static List<string> stepIdList=new List<string> ();
        [MenuItem("WisdomTree/StepsSetting", priority=2)]
        public static void Open()
        {
            CommunicationEditor window = GetWindow<CommunicationEditor>("StepsSetting");
            window.position = new Rect(0, 0, 720, 380);
           
            //StepData.str = "123545";
            stepData= (StepData)AssetDatabase.LoadAssetAtPath(@"Assets/ScriptLibrary/DataCommunication/Resources/StepData.asset", typeof(StepData));
            if (stepData == null)
            {
                stepData = ScriptableObject.CreateInstance<StepData>();
                AssetDatabase.CreateAsset(stepData, @"Assets/ScriptLibrary/DataCommunication/Resources/StepData.asset");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            //sceneSource =(SceneAsset) AssetDatabase.LoadAssetAtPath(stepData.scenePath,typeof(SceneAsset));

            //if (SceneManager.GetActiveScene().name == sceneSource?.name)
            //{
            //    startObj = GameObject.Find(stepData.objName);
            //}
            EditorUtility.SetDirty(stepData);
            LoadXml();
            sceneSource = new List<SceneAsset>();
            startObj = new List<GameObject>();
            
            if(stepData.stepIds==null)
            {
                stepData.stepIds = new List<string>();
                stepData.stepContents = new List<StepData.StepContent>();
            }
            for (int i = 0; i < stepIdList.Count; i++)
            {
                if (!stepData.stepIds.Exists(p => p == stepIdList[i]))
                {
                    stepData.stepIds.Add(stepIdList[i]);
                    stepData.stepContents.Add(new StepData.StepContent());
                }
                int tempIndex = stepData.stepIds.IndexOf(stepIdList[i]);
                SceneAsset tempScene = (SceneAsset)AssetDatabase.LoadAssetAtPath(stepData.stepContents[tempIndex].scenePath, typeof(SceneAsset));
                sceneSource.Add(tempScene);
                if (SceneManager.GetActiveScene().name == tempScene?.name)
                    startObj.Add(GameObject.Find(stepData.stepContents[tempIndex].objName));
                else
                    startObj.Add(null);
            }

            window.Show();
        }
        private static void LoadXml()
        {
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(xmlPath);
            XmlNode rootNode = xmlDoc.SelectSingleNode("Root");
            XmlNodeList groups = rootNode.SelectNodes("Step");
            stepIdList = new List<string>();
            stepIdList.Add("-1");
            foreach (XmlElement group in groups)
                stepIdList.Add(group.GetAttribute("ID"));
            showFoldout = new bool[stepIdList.Count];
        }
        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginVertical(GUILayout.Width(720));
            //EditorGUILayout.LabelField("StepSet");
            //EditorExtension.BeginContents();
            m_Scroll = GUILayout.BeginScrollView(m_Scroll, GUILayout.Height(360));
            for (int i = 0; i < stepIdList.Count; i++)
            {
                string tempStr = stepIdList[i] == "-1" ? "总实验" : "步骤ID：" + stepIdList[i];
                showFoldout[i] = EditorGUILayout.Foldout(showFoldout[i], tempStr);
                if (showFoldout[i])
                {
                    EditorGUILayout.BeginHorizontal();
                    sceneSource[i] = (SceneAsset)EditorGUILayout.ObjectField("StartScene", sceneSource[i], typeof(SceneAsset), false, GUILayout.Width(500));
                    int tempIndex = stepData.stepIds.IndexOf(stepIdList[i]);
                    StepData.StepContent stepContent = stepData.stepContents[tempIndex];
                    stepContent.scenePath = AssetDatabase.GetAssetPath(sceneSource[i]);
                    stepContent.sceneName = sceneSource[i]?.name;
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("StartObjName:", GUILayout.Width(150));
                    stepContent.objName = EditorGUILayout.TextField(stepContent.objName, GUILayout.Width(350));
                    //EditorGUILayout.Space(40);
                    if (SceneManager.GetActiveScene().name == sceneSource[i]?.name)
                    {
                        startObj[i] = (GameObject)EditorGUILayout.ObjectField(startObj[i], typeof(GameObject), true, GUILayout.Width(100));
                        stepContent.objName = startObj[i]?.name;
                    }
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("StartFuncName:", GUILayout.Width(150));
                    stepContent.funcName = EditorGUILayout.TextField(stepContent.funcName, GUILayout.Width(350));
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    
                    EditorGUILayout.LabelField("Int:", GUILayout.Width(30));
                    stepContent.intParams =int.Parse(EditorGUILayout.TextField(stepContent.intParams.ToString(), GUILayout.Width(100)));
                    EditorGUILayout.Space(10);
                    EditorGUILayout.LabelField("Float:", GUILayout.Width(40));
                    stepContent.floatParams = float.Parse(EditorGUILayout.TextField(stepContent.floatParams.ToString(), GUILayout.Width(100)));
                    EditorGUILayout.Space(10);
                    EditorGUILayout.LabelField("String:", GUILayout.Width(40));
                    stepContent.stringParams = EditorGUILayout.TextField(stepContent.stringParams, GUILayout.Width(100));
                    EditorGUILayout.Space(10);
                    EditorGUILayout.LabelField("Object:", GUILayout.Width(40));
                    stepContent.objectParams = EditorGUILayout.ObjectField(stepContent.objectParams, typeof(UnityEngine.Object), false, GUILayout.Width(100)); ;
                    EditorGUILayout.EndHorizontal();
                    //stepData.stepContentDict[stepIdList[i]] = stepContent;
                }
            }
            GUILayout.EndScrollView();
            //EditorExtension.EndContents();
            EditorGUILayout.EndVertical();
        }
    }
}