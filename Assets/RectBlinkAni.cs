using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RectBlinkAni : MonoBehaviour
{
    private Image image;
    private Color originalColor;

    // 可调整参数
    [Header("闪烁设置")]
    public float fadeOutDuration = 1f;   // 淡出耗时
    public float fadeInDuration = 1f;    // 淡入耗时
    public float holdOnFullDuration = 1f; // 完全显示后停留时间

    private float totalCycleTime;

    void Start()
    {
        image = GetComponent<Image>();
        if (image != null)
        {
            originalColor = image.color;
        }
        totalCycleTime = fadeOutDuration + fadeInDuration + holdOnFullDuration;
    }

    void Update()
    {
        if (image == null) return;

        // 当前周期的进度 (0 到 totalCycleTime)
        float timeInCycle = Time.time % totalCycleTime;
        float alpha;

        if (timeInCycle < fadeOutDuration)
        {
            // 阶段1：淡出 (1 → 0)
            alpha = 1f - (timeInCycle / fadeOutDuration);
        }
        else if (timeInCycle < fadeOutDuration + fadeInDuration)
        {
            // 阶段2：淡入 (0 → 1)
            float progress = (timeInCycle - fadeOutDuration) / fadeInDuration;
            alpha = progress;
        }
        else
        {
            // 阶段3：完全显示并停留
            alpha = 1f;
        }

        Color newColor = originalColor;
        newColor.a = alpha;
        image.color = newColor;
    }
}