using SK.Framework;
using UnityEngine;

/// <summary>
/// 实验室漫游场景守卫：
/// 1) 隐藏并卸载 SKFramework 在任意场景自动实例化的旧版入口 UI（MainView / TopButtonView），
///    否则 Play 时会显示“大学生创新创业 · 开始实验”界面盖住实验室画面；
/// 2) 消除重复 AudioListener（FPSController 相机 + SKFramework UI 相机），只保留 FPS 相机上的监听器。
/// </summary>
public class LabStartupGuard : MonoBehaviour
{
    int guardFrames;

    void Awake()
    {
        HideLegacyStartupUI();
        FixAudioListeners();
    }

    void Start()
    {
        HideLegacyStartupUI();
        FixAudioListeners();
        // DS3 画面优化：ACES 色调映射（压高光过曝）+ 室内实时 Reflection Probe
        if (GetComponent<LabPolish>() == null) gameObject.AddComponent<LabPolish>();
    }

    void Update()
    {
        // 兜底：SKFramework 若延迟几帧才创建 MainView / UI 相机，也能及时处理；稳定后停止轮询
        if (guardFrames++ > 180) { enabled = false; return; }
        HideLegacyStartupUI();
        FixAudioListeners();
    }

    static void HideLegacyStartupUI()
    {
        var ui = Main.UI;
        if (ui == null) return;

        var main = ui.GetView<MainView>();
        if (main != null)
        {
            if (main.gameObject.activeSelf) main.gameObject.SetActive(false);
            ui.UnloadView<MainView>(true);
        }

        var top = ui.GetView<TopButtonView>();
        if (top != null)
        {
            if (top.gameObject.activeSelf) top.gameObject.SetActive(false);
            ui.UnloadView<TopButtonView>(true);
        }
    }

    static void FixAudioListeners()
    {
        var listeners = FindObjectsOfType<AudioListener>(true);
        if (listeners == null || listeners.Length <= 1) return;

        AudioListener keep = null;
        var fps = GameObject.Find("FPSController");
        if (fps != null) keep = fps.GetComponentInChildren<AudioListener>(true);
        if (keep == null) keep = listeners[0];

        foreach (var l in listeners)
        {
            if (l == null) continue;
            l.enabled = (l == keep);
        }
    }
}
