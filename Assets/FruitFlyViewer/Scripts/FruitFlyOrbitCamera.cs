using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 模型浏览相机：左键拖拽环绕、右键/中键拖拽平移、滚轮缩放；空闲 3 秒后缓慢自动旋转。
/// 仅在未悬停 UGUI 时响应鼠标，避免拖拽控件时带动相机。
/// </summary>
public class FruitFlyOrbitCamera : MonoBehaviour
{
    public Transform target;

    [Header("环绕参数")]
    public float yaw = 35f;
    public float pitch = 16f;
    public float distance = 4.4f;
    public float minDistance = 1.6f;
    public float maxDistance = 10f;
    public float minPitch = -70f;
    public float maxPitch = 80f;
    public float rotateSensitivity = 0.28f;
    public float panSensitivity = 0.0022f;

    [Header("自动旋转")]
    public bool autoRotate = true;
    public float autoRotateSpeed = 12f;
    public float autoRotateResumeDelay = 3f;

    Vector3 defaultTargetPos;
    float defaultYaw, defaultPitch, defaultDistance;
    float lastInputTime = -999f;
    Vector3 panOffset;

    void Awake()
    {
        if (target != null) defaultTargetPos = target.position;
        defaultYaw = yaw; defaultPitch = pitch; defaultDistance = distance;
        panOffset = Vector3.zero;
        Apply();
    }

    public void ResetView()
    {
        yaw = defaultYaw; pitch = defaultPitch; distance = defaultDistance;
        panOffset = Vector3.zero;
        lastInputTime = -999f;
        Apply();
    }

    public void ToggleAutoRotate()
    {
        autoRotate = !autoRotate;
    }

    bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void Update()
    {
        bool changed = false;

        // 左键环绕
        if (Input.GetMouseButton(0) && !PointerOverUI())
        {
            float dx = Input.GetAxis("Mouse X");
            float dy = Input.GetAxis("Mouse Y");
            if (Mathf.Abs(dx) > 0.0001f || Mathf.Abs(dy) > 0.0001f)
            {
                yaw += dx * rotateSensitivity * 10f;
                pitch -= dy * rotateSensitivity * 10f;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                changed = true;
            }
        }

        // 右键 / 中键平移
        if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
        {
            float dx = Input.GetAxis("Mouse X");
            float dy = Input.GetAxis("Mouse Y");
            if (Mathf.Abs(dx) > 0.0001f || Mathf.Abs(dy) > 0.0001f)
            {
                Transform camT = transform;
                panOffset -= (camT.right * dx + camT.up * dy) * (panSensitivity * distance * 12f);
                changed = true;
            }
        }

        // 滚轮缩放（悬停 UI 时也不缩放，避免误触）
        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(wheel) > 0.0001f && !PointerOverUI())
        {
            distance = Mathf.Clamp(distance * (1f - wheel * 0.12f), minDistance, maxDistance);
            changed = true;
        }

        // 触屏：单指旋转，双指捏合缩放
        if (Input.touchCount > 0)
        {
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Moved && !PointerOverUI())
                {
                    yaw += t.deltaPosition.x * rotateSensitivity;
                    pitch -= t.deltaPosition.y * rotateSensitivity;
                    pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                    changed = true;
                }
            }
            else if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float prev = (a.position + a.deltaPosition - (b.position + b.deltaPosition)).magnitude;
                float cur = (a.position - b.position).magnitude;
                float diff = cur - prev;
                if (Mathf.Abs(diff) > 0.01f)
                {
                    distance = Mathf.Clamp(distance * (1f - diff * 0.004f), minDistance, maxDistance);
                    changed = true;
                }
            }
        }

        if (changed) lastInputTime = Time.unscaledTime;

        if (autoRotate && Time.unscaledTime - lastInputTime > autoRotateResumeDelay)
        {
            yaw += autoRotateSpeed * Time.unscaledDeltaTime;
        }
    }

    void LateUpdate()
    {
        Apply();
    }

    void Apply()
    {
        Vector3 pivot = (target != null ? target.position : Vector3.zero) + panOffset;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pos = pivot - (rot * Vector3.forward) * distance;
        transform.position = pos;
        transform.rotation = rot;
    }
}
