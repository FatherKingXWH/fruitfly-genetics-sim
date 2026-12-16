using UnityEngine;

/// <summary>
/// 呼吸灯效果：让带 Emission（自发光）的材质，发光强度周期性呼吸变化，吸引玩家点击。
/// 自动检测 Renderer 上所有「有发光」的材质（_EmissionColor 非黑），只呼吸这些材质，
/// 不影响无发光的主体材质。挂到展台等物体的 Renderer 上即可。
/// </summary>
public class BreathLight : MonoBehaviour
{
    [Header("呼吸灯参数")]
    [Tooltip("呼吸速度（越大越快）")]
    public float speed = 2f;

    [Tooltip("发光强度最小值（1 为材质原强度）")]
    public float minIntensity = 0.5f;

    [Tooltip("发光强度最大值（1 为材质原强度）")]
    public float maxIntensity = 2.5f;

    private Material[] mats;
    private Color[] baseEmissions;
    private bool[] isEmissive;

    void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend == null)
            return;

        // 实例化所有材质，避免影响共用同一材质的其他物体
        mats = rend.materials;
        baseEmissions = new Color[mats.Length];
        isEmissive = new bool[mats.Length];

        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != null && mats[i].HasProperty("_EmissionColor"))
            {
                Color e = mats[i].GetColor("_EmissionColor");
                // 只呼吸「有发光」的材质（Emission 非黑），例如展台灯带；主体材质无发光，不处理
                if (e.r > 0f || e.g > 0f || e.b > 0f)
                {
                    baseEmissions[i] = e;
                    isEmissive[i] = true;
                }
            }
        }
    }

    void Update()
    {
        if (mats == null)
            return;

        float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f; // 0 ~ 1
        float intensity = Mathf.Lerp(minIntensity, maxIntensity, t);

        for (int i = 0; i < mats.Length; i++)
        {
            if (isEmissive[i])
                mats[i].SetColor("_EmissionColor", baseEmissions[i] * intensity);
        }
    }

    void OnDestroy()
    {
        if (mats != null)
        {
            foreach (Material m in mats)
                if (m != null) Destroy(m);
        }
    }

    /// <summary>
    /// 给指定物体（及其子物体）的 Renderer 添加呼吸灯。
    /// BreathLight 会自动只呼吸「有发光」的材质，无需按材质名匹配。
    /// </summary>
    public static void AddToTarget(GameObject target)
    {
        if (target == null)
            return;

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r != null && r.GetComponent<BreathLight>() == null)
            {
                r.gameObject.AddComponent<BreathLight>();
            }
        }
    }
}
