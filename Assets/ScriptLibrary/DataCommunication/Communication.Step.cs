/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：Communication.Step.cs
* 文件版本：1.0
* 创建时间：2022/07/06 11:29:55
* 作者名称：CJQ
* 文件描述：分步实验开发

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Reflection;
using System;

namespace WisdomTree.Common.Function
{
    public partial class Communication
    {
        private static void InitEvent_Step()
        {
            StartStep(stepId == "" ? "-1" : stepId);
        }

        /// <summary>
        /// 测试步骤ID
        /// </summary>
        /// <param name="stepId">步骤Id  传 "-1" 调用主实验步骤 </param>
        public static void SetTestStep(string stepId)
        {
            if (Application.platform == RuntimePlatform.WindowsEditor)
                StartStep(stepId);
        }

        /// <summary>
        /// 开始步骤
        /// </summary>
        /// <param name="stepId">步骤Id  传 "-1" 调用主实验步骤 </param>
        private static void StartStep(string stepId)
        {
            StepData stepData = Resources.Load<StepData>("StepData");
            if (null == stepData) return;
            if (!stepData.stepIds.Exists(p => p == stepId))
                return;
            int index = stepData.stepIds.IndexOf(stepId);
            StepData.StepContent stepContent = stepData.stepContents[index];
            if (stepContent.sceneName != "" && stepContent.sceneName != null)
                Instance.StartCoroutine(WaitAfterLoadScene());

            IEnumerator WaitAfterLoadScene()
            {
                if (SceneManager.GetActiveScene().name != stepContent.sceneName)
                    yield return SceneManager.LoadSceneAsync(stepContent.sceneName);
                GameObject startObj = GameObject.Find(stepContent.objName);
                if (startObj != null)
                {
                    foreach (Component component in startObj?.GetComponentsInChildren<Component>())
                    {
                        Type type = component.GetType();
                        MethodInfo method = type.GetMethod(stepContent.funcName);
                        if (method != null)
                        {
                            ParameterInfo[] parameterInfos = method.GetParameters();
                            object[] objParams = new object[parameterInfos.Length];
                            for (int i = 0; i < parameterInfos.Length; i++)
                            {
                                if (parameterInfos[i].ParameterType.Name == "Int32")
                                    objParams[i] = stepContent.intParams;
                                else if (parameterInfos[i].ParameterType.Name == "Single")
                                    objParams[i] = stepContent.floatParams;
                                else if (parameterInfos[i].ParameterType.Name == "String")
                                    objParams[i] = stepContent.stringParams;
                                else
                                    objParams[i] = stepContent.objectParams;
                            }

                            //object obj = Activator.CreateInstance(type);
                            method.Invoke(startObj, objParams);
                        }
                    }
                }
            }
        }
    }
}