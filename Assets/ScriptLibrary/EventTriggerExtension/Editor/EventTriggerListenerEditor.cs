using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/***************************************************
* Filename: EventTriggerListenerEditor.cs
* Description: 
* Version: 1.0
* Created: 
* Author: GuanNanWang
***************************************************/

/// <summary>
/// 
/// </summary>
[CustomEditor(typeof(EventTriggerListener))]
public class EventTriggerListenerEditor : Editor
{
    FieldInfo[] fieldInfos;
    private void OnEnable()
    {
        fieldInfos = typeof(EventTriggerListener).GetFields(BindingFlags.Public | BindingFlags.Instance);
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnInspectorGUI()
    {
        EventTriggerListener listener = (EventTriggerListener)target;
        base.OnInspectorGUI();

        for (int i = 0; i < fieldInfos.Length; i++)
        {
            Delegate e = fieldInfos[i].GetValue(listener) as Delegate;
            if (e != null)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(fieldInfos[i].Name);
                if (GUILayout.Button("Invoke"))
                {
                    if (e.GetType() == typeof(EventTriggerListener.VoidDelegate))
                    {
                        e.DynamicInvoke(listener.gameObject);
                    }
                    else if (e.GetType().IsGenericType)
                    {
                        e.DynamicInvoke(listener.gameObject, default);
                    }
                }
                if (GUILayout.Button("Clear"))
                {
                    fieldInfos[i].SetValue(listener, null);
                    EditorGUILayout.EndHorizontal();
                    return;
                }
                EditorGUILayout.EndHorizontal();
                //EditorExtension.BeginContents();
                for (int j = 0; j < e.GetInvocationList().Length; j++)
                {
                    EditorGUILayout.LabelField(e.GetInvocationList()[j].Method.Name);
                }
                //EditorExtension.EndContents();
            }
        }
    }
}

