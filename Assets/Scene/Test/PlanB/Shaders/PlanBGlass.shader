Shader "BSL2/PlanBGlass"
{
    Properties
    {
        _Tint ("Glass Tint RGBA", 2D) = "white" {}
        _Sheen ("Glass Sheen", 2D) = "black" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Emis ("Emissive", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Tint; sampler2D _Sheen; fixed4 _BaseColor; fixed4 _Emis;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tint = tex2D(_Tint, i.uv);
                fixed3 sh = tex2D(_Sheen, i.uv).rgb;
                fixed3 col = tint.rgb * _BaseColor.rgb + sh * _Emis.rgb;
                fixed a = saturate(tint.a * _BaseColor.a);
                return fixed4(saturate(col), a);
            }
            ENDCG
        }
    }
}
