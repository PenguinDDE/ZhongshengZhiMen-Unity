Shader "ZhongshengAAA/PhotorealFoliage"
{
    Properties
    {
        _BaseMap ("Diffuse Albedo", 2D) = "white" {}
        _AlphaMap ("Alpha Mask (White=Opaque)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BaseColor ("Tint", Color) = (0.94, 0.98, 0.90, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.9)) = 0.24
        _Translucency ("Backlight Translucency", Range(0.0, 1.2)) = 0.48
        _WindStrength ("Wind Sway", Range(0.0, 0.35)) = 0.07
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 posWS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AlphaMap); SAMPLER(sampler_AlphaMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cutoff;
                float _Translucency;
                float _WindStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float sway = sin(posWS.x * 0.65 + posWS.z * 0.48 + _Time.y * 1.75) * _WindStrength;
                posWS.x += sway * saturate(IN.positionOS.y);
                posWS.z += sway * 0.45 * saturate(IN.positionOS.y);

                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 diff = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alphaMask = SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, IN.uv).r;
                // Slight coverage boost preserves lush full canopy silhouettes across distant mipmaps!
                half finalAlpha = saturate(diff.a * alphaMask * 1.25);
                clip(finalAlpha - _Cutoff);

                float3 N = normalize(IN.normalWS) * (isFrontFace ? 1.0 : -1.0);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                float3 L = normalize(sun.direction);

                float ndotl = saturate(dot(N, L)) * sun.shadowAttenuation;
                float wrap = saturate((dot(N, L) + 0.45) / 1.45) * lerp(0.50, 1.0, sun.shadowAttenuation);
                float backlight = pow(saturate(dot(V, -L)), 2.8) * _Translucency * lerp(0.35, 1.0, sun.shadowAttenuation);

                // Subtle organic per-leaf tonal richness based on world position
                float toneVar = 0.88 + 0.24 * sin(IN.posWS.x * 0.19 + IN.posWS.z * 0.23 + IN.posWS.y * 0.31);
                half3 albedo = diff.rgb * _BaseColor.rgb * toneVar;
                half3 ambient = SampleSH(N) * 0.58;
                half3 col = albedo * (sun.color * (wrap * 0.88 + ndotl * 0.34) + ambient)
                          + albedo * sun.color * backlight * half3(1.12, 1.28, 0.58);

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AlphaMap); SAMPLER(sampler_AlphaMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cutoff;
                float _Translucency;
                float _WindStrength;
            CBUFFER_END

            Varyings vertShadow(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 fragShadow(Varyings IN) : SV_Target
            {
                half a = saturate(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, IN.uv).r * 1.25);
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
