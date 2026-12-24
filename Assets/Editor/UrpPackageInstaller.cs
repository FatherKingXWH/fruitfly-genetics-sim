#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

/// <summary>通过 UPM Client 解析/安装 URP 14.0.12（随 2022.3 编辑器内置）。</summary>
public static class UrpPackageInstaller
{
    static AddRequest _req;

    static UrpPackageInstaller()
    {
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/URP/1 Install URP 14.0.12")]
    public static void Run()
    {
        if (_req != null) return;
        _req = Client.Add("com.unity.render-pipelines.universal@14.0.12");
        Debug.Log("[URP] requested com.unity.render-pipelines.universal@14.0.12");
    }

    static void Poll()
    {
        if (_req == null) return;
        if (!_req.IsCompleted) return;
        if (_req.Status == StatusCode.Success)
            Debug.Log("[URP] installed " + _req.Result.packageId + " version=" + _req.Result.version);
        else
            Debug.LogError("[URP] install failed: " + (_req.Error != null ? _req.Error.message : "unknown"));
        _req = null;
    }
}
#endif
