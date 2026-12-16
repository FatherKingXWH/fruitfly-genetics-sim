
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：TouMingDuTiaoZheng.cs
* 文件版本：1.0
* 创建时间：2023/03/08 05:16:08
* 作者名称：ZhaoMing
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using WisdomTree.Xuxiaohao.Function;

namespace WisdomTree.ZhaoMing.Function
{
    /// <summary>
    /// 
    /// </summary>
    public class TouMingDuTiaoZheng : MonoBehaviour
    {
        public Slider pi;
        public Slider jirou;
        public Slider jinmai;
        public Slider neizang;
        public Slider gutou;
        public Material[] M_pi;
        public Material[] M_jr;
        public Material[] M_jm;
        public Material[] M_nz;
        public Material[] M_gt;
        public GameObject G_pi;
        public GameObject G_jr;
        public GameObject G_jm;
        public GameObject G_nz;
        public GameObject G_gt;
        private void Start()
        {
            pi.value = 1f;
            jirou.value = 0.5f;
            jinmai.value = 1f;
            neizang.value = 1f;
            gutou.value = 0.5f;
            TouMing(G_pi, M_pi, 1f);
            TouMing(G_jr, M_jr, 0.5f);
            TouMing(G_jm, M_jm, 1f);
            TouMing(G_nz, M_nz, 1f);
            TouMing(G_gt, M_gt, 0.5f);

        }

        public void p_Change(float i)
        {
            i = pi.value;
            TouMing(G_pi, M_pi, i);            
        }
        public void jr_Change(float i)
        {
            i = jirou.value;
            TouMing(G_jr, M_jr, i);            
        }
        public void jm_Change(float i)
        {
            i=jinmai.value;
            TouMing(G_jm, M_jm, i);           
        }
        public void nz_Change(float i)
        {
            i = neizang.value;
            TouMing(G_nz, M_nz, i);                
        }
        public void gt_Change(float i)
        {
            i = gutou.value;
            TouMing(G_gt, M_gt, i);           
        }
        public void TouMing(GameObject go, Material[] mat, float value)
        {
            for (int i = 0; i < mat.Length; i++)
            {
                SetMaterialRenderingMode(mat[i], RenderingMode.Fade);
                go.SetActive(true);
                var r = mat[i].color.r;
                var g = mat[i].color.g;
                var b = mat[i].color.b;
                mat[i].color = new Color(r, g, b, value);                
                if (value == 0)
                {
                    go.SetActive(false);
                }
                if (value == 1)
                {
                    SetMaterialRenderingMode(mat[i], RenderingMode.Opaque);
                }
            }
        }
        public enum RenderingMode
        {
            Opaque,
            Cutout,
            Fade,
            Transparent,
        }

        public static void SetMaterialRenderingMode(Material material, RenderingMode renderingMode)
        {
            switch (renderingMode)
            {
                case RenderingMode.Opaque:
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    material.SetInt("_ZWrite", 1);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHABLEND_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = -1;
                    break;
                case RenderingMode.Cutout:
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    material.SetInt("_ZWrite", 1);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHABLEND_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = 2450;
                    break;
                case RenderingMode.Fade:
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.EnableKeyword("_ALPHABLEND_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = 3000;
                    break;
                case RenderingMode.Transparent:
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHABLEND_ON");
                    material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = 3000;
                    break;
            }
        }


    }
}