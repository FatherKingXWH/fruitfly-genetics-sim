using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class RollbackReload
{
    [MenuItem("Tools/Rollback/Reload Lab_BSL2 From Disk")]
    public static void Reload()
    {
        var s = SceneManager.GetActiveScene();
        if (s.isDirty) EditorSceneManager.SaveScene(s);
        EditorSceneManager.OpenScene("Assets/Scene/Test/Lab_BSL2.unity", OpenSceneMode.Single);
        Debug.Log("RollbackReload: Lab_BSL2 reloaded from disk, lightingSettings=" + (Lightmapping.lightingSettings != null ? Lightmapping.lightingSettings.name : "null"));
    }
}
