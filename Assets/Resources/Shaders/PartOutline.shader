// 零件外轮廓描边：反向外壳（inverted hull）。
// 只渲染背面、按视图空间法线在屏幕空间外扩固定像素，
// 由物体自身正面写下的深度把内部遮住，因此只剩一圈外轮廓。
// 不依赖 CommandBuffer / stencil / 后处理，WebGL 与多子 mesh 零件都可用。
Shader "Custom/PartOutline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.62, 0.12, 1)
        _OutlinePixels ("Outline Width (px)", Float) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Front
        ZWrite Off
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlinePixels;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // 视图空间法线投影到屏幕方向，乘 clip.w 补偿透视，保证宽度恒定像素
                float3 n = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, v.normal));
                float2 offset = n.xy * (_OutlinePixels * 2.0 / _ScreenParams.xy) * o.pos.w;
                o.pos.xy += offset;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }
    FallBack Off
}
