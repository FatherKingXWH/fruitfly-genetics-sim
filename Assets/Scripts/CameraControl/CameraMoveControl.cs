using UnityEngine;

public class CameraMoveControl : MonoBehaviour
{
    void Update()
    {
        if (Input.GetMouseButton(1))
        {
            Vector3 euler = transform.GetChild(0).localRotation.eulerAngles;
            if (euler.x > 40)
            {
                euler.x -= 360;
            }
            if (euler.y > 40)
            {
                euler.y -= 360;
            }

            euler += new Vector3(Input.GetAxis("Mouse Y"), -Input.GetAxis("Mouse X"), 0);
            euler = new Vector3(Mathf.Clamp(euler.x, -30, 30), Mathf.Clamp(euler.y, -30, 30), euler.z);
            transform.GetChild(0).localRotation = Quaternion.Euler(euler);
        }
    }
}
