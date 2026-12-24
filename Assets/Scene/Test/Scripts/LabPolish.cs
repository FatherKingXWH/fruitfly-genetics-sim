using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 实验室画面优化（运行时挂载，不改场景里已有灯光/材质/物体）：
/// 1) URP 管线：补 UniversalAdditionalCameraData、开后期、全局 ACES Volume，并关掉
///    SKFramework 的额外相机（UI Camera / RobotCamera，否则会用默认清屏色盖住 3D 画面）；
///    Built-in 回退：主相机 OnRenderImage ACES。
/// 2) 室内实时 Reflection Probe（box projection 覆盖整间实验室）。
/// 以 Lab_BSL2 为主，Lab_DS3 兼容保留。
/// </summary>
public class LabPolish : MonoBehaviour
{
    void Start()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Lab_BSL2")
        {
            SetupCamera(0.9f);
            SetupReflectionProbe("BSL2_RealtimeReflectionProbe",
                new Vector3(0f, 1.64f, 1.2f), new Vector3(14.0f, 3.29f, 10.6f), 128);
        }
        else if (scene == "Lab_DS3")
        {
            SetupCamera(1.0f);
            SetupReflectionProbe("DS3_RealtimeReflectionProbe",
                new Vector3(1f, 1.45f, 0.33f), new Vector3(18.1f, 2.9f, 12.75f), 256);
        }
    }

    static Camera PickCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var all = FindObjectsOfType<Camera>(true);
            foreach (var c in all)
            {
                if (c != null && c.enabled && c.gameObject.activeInHierarchy) { cam = c; break; }
            }
        }
        return cam;
    }

    void SetupCamera(float exposure)
    {
        var cam = PickCamera();
        if (cam == null) return;

        // ---- URP ----
        var urpPipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urpPipe != null)
        {
            // SKFramework 额外相机（UI Camera / RobotCamera）用默认清屏色盖住 3D 画面，关掉只留主相机
            foreach (var c in FindObjectsOfType<Camera>(true))
            {
                if (c == null || c == cam) continue;
                if (c.name == "UI Camera" || c.name == "RobotCamera" || c.cullingMask == 32 || c.cullingMask == 1024)
                    c.enabled = false;
            }
            // 室内场景不需要 1000m 远裁：收窄到 80m、近裁 0.05m，提高深度精度并减少多余裁剪（防共面墙板 z-fighting）
            if (SceneManager.GetActiveScene().name == "Lab_BSL2")
            {
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 80f;
            }
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.renderShadows = true;
            }
            SetupUrpVolume();
            return;
        }

        // ---- Built-in 回退 ----
        cam.allowHDR = true;
        var tm = cam.GetComponent<SceneToneMapper>();
        if (tm == null) tm = cam.gameObject.AddComponent<SceneToneMapper>();
        tm.exposure = exposure;
    }

    void SetupUrpVolume()
    {
        if (GameObject.Find("URP_LabPostVolume") != null) return;
        var prof = Resources.Load<VolumeProfile>("URP_LabPostProfile");
        if (prof == null)
        {
            Debug.LogWarning("[LabPolish] missing Resources/URP_LabPostProfile.asset");
            return;
        }
        var go = new GameObject("URP_LabPostVolume");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.weight = 1f;
        vol.sharedProfile = prof;
    }

    void SetupReflectionProbe(string name, Vector3 center, Vector3 size, int resolution)
    {
        // 场景里已固化探针（如 BSL2_ReflectionProbe，编辑器可见可调）：烘焙型直接用；实时型只需驱动刷新
        var existing = FindObjectOfType<ReflectionProbe>();
        if (existing != null)
        {
            if (existing.mode == ReflectionProbeMode.Realtime)
            {
                existing.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                StartCoroutine(RenderProbe(existing));
            }
            return;
        }
        if (GameObject.Find(name) != null) return;
        var go = new GameObject(name);
        go.transform.position = center;
        var p = go.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        p.size = size;
        p.boxProjection = true;
        p.resolution = resolution;
        p.hdr = true;
        p.clearFlags = ReflectionProbeClearFlags.SolidColor;
        p.backgroundColor = Color.black;
        p.nearClipPlane = 0.05f;
        p.farClipPlane = 80f;
        p.intensity = 1f;
        p.importance = 2;
        StartCoroutine(RenderProbe(p));
    }

    IEnumerator RenderProbe(ReflectionProbe p)
    {
        yield return new WaitForSeconds(0.4f);
        p.RenderProbe();
        yield return new WaitForSeconds(1.0f);
        p.RenderProbe();
    }
}
