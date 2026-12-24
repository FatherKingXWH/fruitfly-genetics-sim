Shader "Hidden/ToneMapACES"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Exposure ("Exposure", Float) = 1.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Exposure;

            float3 ACESFilm(float3 x)
            {
                // Narkowicz ACES filmic approximation
                const float a = 2.51;
                const float b = 0.03;
                const float c = 2.43;
                const float d = 0.59;
                const float e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                // 工程为 Gamma 色彩空间：先转线性做曝光 + ACES 压缩高光，再转回显示 gamma
                float3 lin = pow(max(c.rgb, 0.0), 2.2) * _Exposure;
                lin = ACESFilm(lin);
                float3 outc = pow(lin, 1.0 / 2.2);
                return fixed4(outc, c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
