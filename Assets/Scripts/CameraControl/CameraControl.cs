using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class CameraControl : MonoBehaviour
{
    private Transform mainCamera;
    private WaitForEndOfFrame wait = new WaitForEndOfFrame();
    private Coroutine coro;
    private Vector3 cameraPos;
    private Quaternion cameraQuaternion;
   

    public void Start()
    {
        // 启动时绑定主相机；场景切换导致引用失效时，MoveCamera 会按需重新绑定
        if (Camera.main != null)
            mainCamera = Camera.main.transform;
    }

    public void MoveCamera(Transform tf, UnityAction action = null)
    {
        // mainCamera 为 null 或已随旧场景销毁时，就地重新指定（替代原先「打 Error + 递归重试」）
        if (mainCamera == null && Camera.main != null)
            mainCamera = Camera.main.transform;

        if (tf == null)
        {
            Debug.LogWarning("MoveCamera: 目标机位为空，直接执行回调");
            action?.Invoke();
            return;
        }

        if (mainCamera == null)
        {
            // 相机确实还没就绪：不递归（否则可能栈溢出）、不报 Error，直接放行流程
            Debug.LogWarning("MoveCamera: 主相机尚未就绪，跳过镜头移动并直接执行回调");
            action?.Invoke();
            return;
        }

        mainCamera.DOMove(tf.position, 1f);
        mainCamera.DORotateQuaternion(tf.rotation, 1f).OnComplete(() => {
            // 执行回调
            action?.Invoke();
        });
    }

    IEnumerator MoveCameraCoro(Vector3 pos, Quaternion rotation, UnityAction action)
    {
        bool notDone = true;
        while (notDone)
        {
            mainCamera.position = Vector3.Lerp(mainCamera.position, pos, Time.deltaTime * 5);
            mainCamera.rotation = Quaternion.Lerp(mainCamera.rotation, rotation, Time.deltaTime);
            notDone = Vector3.SqrMagnitude(mainCamera.position - pos) > 0.01f || Vector3.Dot(mainCamera.forward, (rotation * Vector3.forward).normalized) < 0.98f;
            yield return wait;
        }
        mainCamera.position = pos;
        mainCamera.rotation = rotation;

        Debug.Log("MoveCameraCoro() rotation: " + mainCamera.rotation);
        yield return wait;
        yield return wait;
        action?.Invoke();
    }
}