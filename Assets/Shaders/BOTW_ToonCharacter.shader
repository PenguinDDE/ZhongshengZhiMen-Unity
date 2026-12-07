Shader "ZhongshengBOTW/ToonCharacter"
{
    Properties
    {
        _BaseMap ("Character Albedo", 2D) = "white" {}
        _BaseColor ("Base / Wardrobe Color", Color) = (1, 1, 1, 1)
        _ColorMix ("Luminance-Preserving Recolor Mix", Range(0.0, 1.0)) = 0.0
        _ShadowColor ("Ambient Shadow Tint", Color) = (0.72, 0.75, 0.82, 1)
        _RimColor ("Sun Rim Glow", Color) = (1.0, 0.96, 0.88, 1)
        _RimPower ("Rim Sharpness", Range(1.5, 6.0)) = 3.6
        _RimIntensity ("Rim Strength", Range(0.0, 1.2)) = 0.24
        _OutlineWidth ("Ink Outline Width (Legacy Unused)", Range(0.0, 0.008)) = 0.0
        _OutlineColor ("Ink Outline Color", Color) = (0.12, 0.10, 0.14, 1)
        _Cutoff ("Alpha Cutoff", Range(0.0, 0.9)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 posWS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _ColorMix;
                half4 _ShadowColor;
                half4 _RimColor;
                float _RimPower;
                float _RimIntensity;
                float _OutlineWidth;
                half4 _OutlineColor;
                float _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                if (_Cutoff > 0.01) clip(tex.a - _Cutoff);

                half3 N = normalize((half3)IN.normalWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.posWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                half3 L = normalize((half3)sun.direction);
                half3 H = normalize(L + V);

                // Preserve fine cloth weave, armor scratches & hair strands during outfit recolor
                half luma = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half3 recolored = _BaseColor.rgb * lerp(0.55h, 1.25h, saturate(luma * 1.15h));
                half3 albedo = lerp(tex.rgb * _BaseColor.rgb, recolored, (half)_ColorMix);

                // Smooth physical wrapped Lambert + directional soft shadows + real sky SH hemisphere lighting
                half rawNdotL = saturate(dot(N, L));
                half wrapNdotL = saturate((dot(N, L) + 0.28h) / 1.28h);
                half shadowTerm = lerp(0.32h, 1.0h, (half)sun.shadowAttenuation);

                half3 skySH = max((half3)SampleSH(N), half3(0.08h, 0.10h, 0.14h));
                half3 sunCol = min((half3)sun.color, half3(1.45h, 1.38h, 1.28h));
                half3 indirectDiff = skySH * _ShadowColor.rgb * 1.12h;
                half3 directDiff = sunCol * (wrapNdotL * shadowTerm * 0.88h);

                // Subtle PBR GGX-like specular + skybox environment reflection (no plastic outline feel)
                half ndoth = saturate(dot(N, H));
                half glossBoost = lerp(0.10h, 0.34h, smoothstep(0.35h, 0.85h, luma));
                half spec = pow(ndoth, lerp(18.0h, 46.0h, glossBoost)) * glossBoost * sun.shadowAttenuation * rawNdotL;

                half ndotv = saturate(dot(N, V));
                half fresnel = 0.03h + 0.14h * pow(1.0h - ndotv, 4.0h);
                half3 envSpec = GlossyEnvironmentReflection(reflect(-V, N), 0.58h, 1.0h) * fresnel;

                // Subtle skin/cloth backlit scatter & warm grazing rim
                half rim = pow(1.0h - ndotv, (half)_RimPower) * saturate(rawNdotL + 0.22h);
                half3 col = albedo * (indirectDiff + directDiff)
                          + sunCol * spec
                          + envSpec
                          + lerp(_RimColor.rgb, sunCol, 0.45h) * rim * ((half)_RimIntensity * 0.58h);

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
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
            #pragma vertex vertS
            #pragma fragment fragS
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertS(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }
            half4 fragS(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return 0;
            }
            ENDHLSL
        }
    }
}
