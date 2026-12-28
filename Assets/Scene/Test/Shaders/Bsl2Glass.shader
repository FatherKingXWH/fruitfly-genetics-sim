// BSL2 专用玻璃着色器（URP 14 / Forward）
// 设计目标：
//   1) 不依赖网格法线与绕序 —— 法线一律翻转朝向观察者。
//      URP Lit 双面渲染(Cull Off)时不会翻转背面法线，薄盒玻璃的背面会以 NoV=0 把菲涅尔拉满，
//      环境反射满强度叠加 => 整块"白板"。本着色器从根上消除这个问题。
//   2) 反射强度可调且有上限（ReflectionStrength / F0 / FresnelPower），保证"透明 + 略微反光"，
//      不可能再变成不透明白板。
//   3) 预乘输出（Blend One OneMinusSrcAlpha）：底色乘 alpha，反射不乘 alpha（真实玻璃的观感）。
Shader "BSL2/Glass"
{
    Properties
    {
        [Header(Tint)]
        _Tint ("Tint RGB + Opacity A", Color) = (0.72, 0.84, 0.90, 0.06)
        _TintBrightness ("Tint Brightness (ambient multiplier)", Range(0, 4)) = 1.0
        _EdgeOpacity ("Edge Opacity (fresnel)", Range(0, 1)) = 0.12
        [Header(Reflection)]
        _ReflectionStrength ("Reflection Strength", Range(0, 3)) = 1.0
        _F0 ("Base Reflectance F0", Range(0, 1)) = 0.04
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 5.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        [Header(Render)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull [_Cull]
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _TintBrightness;
                float _EdgeOpacity;
                float _ReflectionStrength;
                float _F0;
                float _FresnelPower;
                float _Smoothness;
                float _Cull;
                float _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = nrm.normalWS;
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 p = IN.positionWS;
                float3 V = GetWorldSpaceNormalizeViewDir(p);

                // 关键：法线一律朝向观察者（不依赖网格法线 / 绕序）
                float3 N = normalize(IN.normalWS);
                if (dot(N, V) < 0.0) N = -N;

                half NoV = saturate(dot(N, V));
                half fres = _F0 + (1.0h - _F0) * pow(1.0h - NoV, _FresnelPower);

                half perceptualRoughness = 1.0h - _Smoothness;
                float3 R = reflect(-V, N);
                half3 refl = GlossyEnvironmentReflection(R, p, perceptualRoughness, 1.0h, GetNormalizedScreenSpaceUV(IN.positionCS));
                half3 spec = refl * fres * _ReflectionStrength;

                // 底色按环境光(SH)照亮，避免玻璃在暗处发白、亮处发灰
                half3 ambient = SampleSH(N);
                half3 tintLit = _Tint.rgb * ambient * _TintBrightness;

                half a = saturate(_Tint.a + fres * _EdgeOpacity);
                half3 rgb = tintLit * _Tint.a + spec;   // 预乘：底色乘 alpha，反射不乘
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
