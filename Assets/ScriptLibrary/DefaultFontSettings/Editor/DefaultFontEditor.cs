using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

namespace WisdomTree.TangZhenYu.Function
{
    /// <summary>
    /// 设置默认字体窗口类
    /// </summary>
    public class DefaultFontEditor : EditorWindow
    {
        private static DefaultFontEditor _window;
        private static readonly Vector2 MinSize = new Vector2(500, 300);
        private Font _defaultFont;
        public List<Font> ignoreFonts = new List<Font>();
        private SerializedObject _serializedObject;
        private SerializedProperty _serializedProperty;
        private FontScriptableObject _fontScriptableObject;
        private static string _assetPath = "Assets/ScriptLibrary/DefaultFontSettings/FontScriptableObject.asset";

        [MenuItem("WisdomTree/TextTools/设置Text默认字体")]
        public static void PopUp()
        {
            _window = GetWindow<DefaultFontEditor>("设置默认字体");
            _window.minSize = _window.maxSize = MinSize;
            _window.Init();
        }

        private void OnEnable()
        {
            _serializedObject = new SerializedObject(this);
            _serializedProperty = _serializedObject.FindProperty("ignoreFonts");
        }

        private void Init()
        {
            _fontScriptableObject = GetScriptableObjectAsset<FontScriptableObject>(_assetPath);
            ignoreFonts = _fontScriptableObject.ignoreFonts;
            _defaultFont = _fontScriptableObject.defaultFont;
        }


        private void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("选择默认使用字体");
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            _defaultFont = (Font) EditorGUILayout.ObjectField(_defaultFont, typeof(Font), true);
            if (EditorGUI.EndChangeCheck())
            {
                _fontScriptableObject.defaultFont = _defaultFont;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("不会被影响字体");
            _serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(_serializedProperty, true);
            if (EditorGUI.EndChangeCheck())
            {
                _serializedObject.ApplyModifiedProperties();
                _fontScriptableObject.ignoreFonts = ignoreFonts;
            }

            EditorGUILayout.Space();
            GUI.color = Color.green;
            if (GUILayout.Button("保存"))
            {
                EditorUtility.SetDirty(_fontScriptableObject);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.hierarchyChanged += ChangeDefaultFont;
        }

        private static void ChangeDefaultFont()
        {
            if (Selection.activeGameObject != null)
            {
                Text[] text = Selection.activeGameObject.GetComponentsInChildren<Text>();
                for (int i = 0; i < text.Length; i++)
                {
                    if (text[i] != null)
                    {
                        //字体过滤
                        FontScriptableObject fontScriptableObject =
                            GetScriptableObjectAsset<FontScriptableObject>(_assetPath);
                        if (fontScriptableObject.ignoreFonts.Find(str => str.Equals(text[i].font)) != null) return;
                        Font font = fontScriptableObject.defaultFont;
                        text[i].font = font;
                    }
                }
            }
        }

        private static T GetScriptableObjectAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.SaveAssets();
            }

            return asset;
        }
    }
}