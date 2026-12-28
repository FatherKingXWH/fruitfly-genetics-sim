Shader "BSL2/PlanBLightmap"
{
    Properties
    {
        _MainTex ("LM", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Gain ("Gain", Float) = 1.05
        _Gamma ("Gamma (contrast, >1 darkens mids)", Float) = 1.35
        _Sat ("Saturation", Float) = 1.18
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _BaseColor; float _Gain; float _Gamma; float _Sat;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy; // 原版 2K 光图与网格共用第一套 UV0（整场景打包图集）
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 lm = tex2D(_MainTex, i.uv).rgb;
                fixed3 g = pow(max(lm * _BaseColor.rgb * _Gain, 0.0001), _Gamma);
                half lum = dot(g, half3(0.2126, 0.7152, 0.0722));
                fixed3 col = lerp(half3(lum, lum, lum), g, _Sat);
                return fixed4(saturate(col), 1);
            }
            ENDCG
        }
    }
}
