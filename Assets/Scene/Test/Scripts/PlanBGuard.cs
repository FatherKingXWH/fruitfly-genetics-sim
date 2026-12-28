using SK.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 方案 B（原版 2K 光图 unlit 复刻）专用守卫：
/// 1) 隐藏 SKFramework 旧入口 UI + 修 AudioListener（同 LabStartupGuard）；
/// 2) 不添加 LabPolish（否则会给原版光图画面叠 v1 的 曝光1.28/ACES/对比17/饱和17 → 发白偏粉）；
/// 3) 自己关掉多余相机，并把主相机后处理 renderPostProcessing 设为 false。
/// </summary>
public class PlanBGuard : MonoBehaviour
{
    int guardFrames;
    void Awake() { HideUI(); FixAudio(); DisableExtraCameras(); }
    void Start() { HideUI(); FixAudio(); DisableExtraCameras(); }
    void Update()
    {
        if (guardFrames++ > 180) { enabled = false; return; }
        HideUI(); FixAudio();
    }
    static void HideUI()
    {
        var ui = Main.UI;
        if (ui == null) return;
        var main = ui.GetView<MainView>();
        if (main != null) { if (main.gameObject.activeSelf) main.gameObject.SetActive(false); ui.UnloadView<MainView>(true); }
        var top = ui.GetView<TopButtonView>();
        if (top != null) { if (top.gameObject.activeSelf) top.gameObject.SetActive(false); ui.UnloadView<TopButtonView>(true); }
    }
    static void FixAudio()
    {
        var ls = FindObjectsOfType<AudioListener>(true);
        if (ls == null || ls.Length <= 1) return;
        AudioListener keep = null;
        var fps = GameObject.Find("FPSController");
        if (fps != null) keep = fps.GetComponentInChildren<AudioListener>(true);
        if (keep == null) keep = ls[0];
        foreach (var l in ls) { if (l == null) continue; l.enabled = (l == keep); }
    }
    static void DisableExtraCameras()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in FindObjectsOfType<Camera>(true))
                if (c != null && c.enabled && c.gameObject.activeInHierarchy) { cam = c; break; }
        }
        if (cam == null) return;
        foreach (var c in FindObjectsOfType<Camera>(true))
        {
            if (c == null || c == cam) continue;
            if (c.name == "UI Camera" || c.name == "RobotCamera" || c.cullingMask == 32 || c.cullingMask == 1024)
                c.enabled = false;
        }
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        var data = cam.GetUniversalAdditionalCameraData();
        if (data != null) { data.renderPostProcessing = false; data.renderShadows = false; }
    }
}
