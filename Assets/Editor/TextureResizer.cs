using UnityEngine;
using UnityEditor;
using System.IO;

public class TextureResizer : EditorWindow
{
    [MenuItem("Tools/Resize Textures to 1024x1024")]
    public static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(TextureResizer));
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Resize Textures"))
        {
            ResizeAllTextures();
        }
    }

    private static void ResizeAllTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D"); // 找到所有的Texture2D资源
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                // 确保Texture是以Sprite模式导入的
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);

                if (texture != null)
                {
                    // 设置新的尺寸
                    importer.maxTextureSize = 1024;
                    importer.SaveAndReimport();
                    Debug.Log("Resized: " + assetPath);
                }
            }
        }
        AssetDatabase.Refresh();
    }
}