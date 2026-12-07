Shader "ZhongshengBOTW/TriplanarArch"
{
    Properties
    {
        _BaseMap ("Albedo Texture", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BaseColor ("Base Color", Color) = (0.85, 0.84, 0.80, 1)
        _TileScale ("World Tile Scale", Float) = 0.36
        _BumpScale ("Normal Scale", Float) = 1.0
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.16
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.0
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _SkyTint ("Ambient Sky Bounce Tint", Color) = (0.64, 0.78, 0.96, 1)
        _GroundTint ("Ground Weathering Tint", Color) = (0.38, 0.36, 0.32, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _TileScale;
                float _BumpScale;
                float _Smoothness;
                float _Metallic;
                half4 _EmissionColor;
                half4 _SkyTint;
                half4 _GroundTint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 geomN = normalize((half3)IN.normalWS);
                half3 blend = pow(abs(geomN), 4.0h);
                blend /= max(dot(blend, half3(1.0h, 1.0h, 1.0h)), 1e-4h);

                float2 uvX = IN.posWS.zy * _TileScale;
                float2 uvY = IN.posWS.xz * _TileScale;
                float2 uvZ = IN.posWS.xy * _TileScale;

                half3 colX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb;
                half3 colY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb;
                half3 colZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb;
                half3 texAlbedo = colX * blend.x + colY * blend.y + colZ * blend.z;

                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), (half)_BumpScale);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), (half)_BumpScale);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), (half)_BumpScale);

                tX = half3(tX.xy + geomN.zy, abs(tX.z) * geomN.x);
                tY = half3(tY.xy + geomN.xz, abs(tY.z) * geomN.y);
                tZ = half3(tZ.xy + geomN.xy, abs(tZ.z) * geomN.z);
                half3 N = normalize(tX.zyx * blend.x + tY.xzy * blend.y + tZ.xyz * blend.z + half3(0.0h, 1e-4h, 0.0h));

                // Subtle macro world variation + mossy/ground weathering contrast so flat geometry reads sculpted
                float macroWave = sin(IN.posWS.x * 0.21 + IN.posWS.z * 0.17) * cos(IN.posWS.y * 0.31);
                half macroVar = (half)(0.94 + 0.08 * macroWave);
                half upwardMask = saturate(N.y * 0.5h + 0.5h);
                half3 baseCol = max(_BaseColor.rgb, half3(0.18h, 0.18h, 0.19h));
                half3 albedo = texAlbedo * baseCol * macroVar;
                albedo = lerp(albedo * lerp(_GroundTint.rgb * 1.45h, half3(1.0h, 1.0h, 1.0h), 0.72h), albedo, upwardMask);

                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.posWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                half3 L = normalize((half3)sun.direction);
                half3 H = normalize(L + V);

                // Soft architectural half-lambert + luminous sky-blue ambient bounce (prevents pitch-black roofs)
                half rawNdotL = saturate(dot(N, L));
                half wrapNdotL = saturate((dot(N, L) + 0.24h) / 1.24h);
                half shadowTerm = lerp(0.36h, 1.0h, (half)sun.shadowAttenuation);

                half3 skySH = max((half3)SampleSH(N), half3(0.16h, 0.20h, 0.26h));
                half3 indirectDiff = lerp(_GroundTint.rgb, _SkyTint.rgb, upwardMask) * 0.26h + skySH * 0.92h;
                half3 sunCol = min((half3)sun.color, half3(1.45h, 1.38h, 1.28h));
                half3 directDiff = sunCol * (wrapNdotL * shadowTerm * 0.94h);

                half metallic = saturate((half)_Metallic);
                half smooth = saturate((half)_Smoothness);
                half3 diffColor = albedo * (1.0h - metallic * 0.78h);
                half3 specColor = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);

                half ndoth = saturate(dot(N, H));
                half specPow = lerp(12.0h, 96.0h, smooth);
                half specStrength = pow(ndoth, specPow) * lerp(0.04h, 0.55h, smooth) * shadowTerm * rawNdotL;

                half ndotv = saturate(dot(N, V));
                half fresnel = 0.025h + 0.16h * pow(1.0h - ndotv, 4.0h) * lerp(0.25h, 1.0h, smooth);
                half3 envSpec = GlossyEnvironmentReflection(reflect(-V, N), 1.0h - smooth, 1.0h) * specColor * (fresnel * 4.5h);

                half3 col = diffColor * (indirectDiff + directDiff)
                          + sunCol * specColor * specStrength * 3.0h
                          + envSpec
                          + _EmissionColor.rgb;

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
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertShadow(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lDir = normalize(_LightPosition - posWS);
            #else
                float3 lDir = _LightDirection;
            #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lDir));
                OUT.positionCS = ApplyShadowClamping(posCS);
                return OUT;
            }

            half4 fragShadow(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vertDepth(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half fragDepth(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return IN.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertDN(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 fragDN(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
            #if defined(_GBUFFER_NORMALS_OCT)
                float3 normalWS = normalize(IN.normalWS);
                float2 oct = PackNormalOctQuadEncode(normalWS);
                half3 packedN = PackFloat2To888(saturate(oct * 0.5 + 0.5));
                return half4(packedN, 0.0h);
            #else
                float3 normalWS = NormalizeNormalPerPixel(IN.normalWS);
                return half4(normalWS, 0.0h);
            #endif
            }
            ENDHLSL
        }
    }
}
