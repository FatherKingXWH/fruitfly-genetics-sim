// -*- coding: utf-8 -*-
using UnityEngine;

namespace GeneticsLab
{
    /// <summary>生物危害垃圾桶铰链盖：绕桶口后沿旋转打开，开盖可见桶内。</summary>
    public class BiohazardBinLid : MonoBehaviour
    {
        [Header("铰链节点（pivot 位于桶口后沿）")]
        public Transform lidHinge;
        [Tooltip("开盖角度（度，绕世界 X 轴向上向后掀开）")]
        public float openAngle = 100f;
        public bool isOpen;

        Quaternion _closedLocal;

        void Awake()
        {
            if (lidHinge != null) _closedLocal = lidHinge.localRotation;
        }

        public void SetOpen(bool open)
        {
            if (lidHinge == null) return;
            isOpen = open;
            if (open)
            {
                Quaternion worldOpen = Quaternion.Euler(openAngle, 0f, 0f);
                lidHinge.localRotation = Quaternion.Inverse(transform.rotation) * worldOpen * transform.rotation;
            }
            else
            {
                lidHinge.localRotation = _closedLocal;
            }
        }

        public void Open() => SetOpen(true);
        public void Close() => SetOpen(false);
        public void Toggle() => SetOpen(!isOpen);
    }
}
