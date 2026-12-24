using SK.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// FruitFlyViewer 场景启动守卫（URP）：
/// 1) 卸载 SKFramework 在任意场景自动实例化的旧版入口 UI（MainView / TopButtonView）；
/// 2) 禁用 SKFramework 额外相机（UI Camera / RobotCamera）——URP 下它们会用纯蓝清屏色盖住 3D 模型；
/// 3) 只保留主相机上的 AudioListener，消除重复监听器警告；
/// 4) 确保主相机开启 URP 后处理。
/// </summary>
public class FruitFlyStartupGuard : MonoBehaviour
{
    int guardFrames;
    Camera viewerCam;

    void Awake() { Apply(); }
    void Start() { Apply(); }

    void Update()
    {
        if (guardFrames++ > 240) { enabled = false; return; }
        Apply();
    }

    void Apply()
    {
        if (viewerCam == null)
        {
            var go = GameObject.Find("Main Camera");
            if (go != null) viewerCam = go.GetComponent<Camera>();
        }

        // 1) 旧入口 UI
        var ui = Main.UI;
        if (ui != null)
        {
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

        // 2) 额外相机
        foreach (var c in FindObjectsOfType<Camera>(true))
        {
            if (c == null || c == viewerCam) continue;
            if (c.name == "UI Camera" || c.name == "RobotCamera")
                c.enabled = false;
        }

        // 3) AudioListener 去重
        var listeners = FindObjectsOfType<AudioListener>(true);
        if (listeners != null && listeners.Length > 1)
        {
            for (int i = 1; i < listeners.Length; i++)
                if (listeners[i] != null) listeners[i].enabled = false;
        }

        // 4) URP 后处理
        if (viewerCam != null)
        {
            var data = viewerCam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.renderShadows = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }
    }
}
