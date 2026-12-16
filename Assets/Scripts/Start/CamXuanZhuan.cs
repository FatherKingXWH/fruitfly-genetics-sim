
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：CamXuanZhuan.cs
* 文件版本：1.0
* 创建时间：2022/08/01 09:23:37
* 作者名称：ZhaoMing
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace WisdomTree.ZhaoMing.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class CamXuanZhuan : MonoBehaviour
    {
        public static CamXuanZhuan instance;

        public Transform CenObj;
        private Vector3 offsetPosition; //位置偏移
        private bool isRotate;

        public float distance;
        public float min;
        public float max;
        public float scrollSpeed = 10;
        public float RotateSpeed = 5;
        public void Awake()
        {
            instance = this;
        }
        // Use this for initialization
        public void Start()
        {

            offsetPosition = transform.position - CenObj.position;
        }

        // Update is called once per frame
        void Update()
        {
            transform.position = offsetPosition + CenObj.position;

            RotateView();

            ScrollView();
        }

        void ScrollView()
        {
            //鼠标滑轮拉近拉远视野
            distance = offsetPosition.magnitude;
            distance -= Input.GetAxis("Mouse ScrollWheel") * scrollSpeed;
            distance = Mathf.Clamp(distance, min, max);//限制镜头缩放最远以及最近距离
            offsetPosition = offsetPosition.normalized * distance;
        }

        void RotateView()
        {
            if (Input.GetMouseButtonDown(1))
            {
                isRotate = true;
            }
            if (Input.GetMouseButtonUp(1))
            {
                isRotate = false;
            }

            if (isRotate)
            {
                transform.RotateAround(CenObj.position, CenObj.up, RotateSpeed * Input.GetAxis("Mouse X"));

                Vector3 originalPos = transform.position;
                Quaternion originalRotation = transform.rotation;

                transform.RotateAround(CenObj.position, transform.right, -RotateSpeed * Input.GetAxis("Mouse Y"));
                //垂直和水平都会影响两个值

                float x = transform.eulerAngles.x;


                //transform.position = originalPos;
                //transform.rotation = originalRotation;

            }
            offsetPosition = transform.position - CenObj.position;
        }
    }
}
