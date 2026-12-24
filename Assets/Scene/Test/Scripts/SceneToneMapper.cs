using UnityEngine;

/// <summary>挂到主相机上：用 ACES filmic 曲线压缩高光，解决 Gamma 空间里灯光叠加导致的过曝（黄色柜子/白墙发白）。</summary>
[RequireComponent(typeof(Camera))]
public class SceneToneMapper : MonoBehaviour
{
    public float exposure = 1.0f;

    Material mat;

    void OnEnable()
    {
        var sh = Resources.Load<Shader>("ToneMapACES");
        if (sh != null) mat = new Material(sh);
    }

    void OnDisable()
    {
        if (mat != null) Destroy(mat);
        mat = null;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        mat.SetFloat("_Exposure", exposure);
        Graphics.Blit(src, dst, mat);
    }
}
