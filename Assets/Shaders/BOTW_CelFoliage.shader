Shader "ZhongshengBOTW/CelFoliage"
{
    Properties
    {
        _BaseMap ("Leaf Texture", 2D) = "white" {}
        _LitColor ("Sunlit Canopy Color", Color) = (0.38, 0.52, 0.21, 1)
        _MidColor ("Midtone Foliage Color", Color) = (0.18, 0.34, 0.16, 1)
        _ShadowColor ("Deep Canopy AO Shadow", Color) = (0.08, 0.16, 0.15, 1)
        _RimColor ("Leaf Subsurface Translucency", Color) = (0.68, 0.76, 0.36, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.9)) = 0.32
        _NormalUpBias ("Canopy Normal Blend", Range(0.0, 1.0)) = 0.42
        _WindSpeed ("Wind Speed", Range(0.2, 4.0)) = 1.45
        _WindStrength ("Wind Sway", Range(0.0, 0.35)) = 0.08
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
                float  canopyAO   : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _LitColor;
                half4 _MidColor;
                half4 _ShadowColor;
                half4 _RimColor;
                float _Cutoff;
                float _NormalUpBias;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float windWave = sin(posWS.x * 0.42 + posWS.z * 0.34 + _Time.y * _WindSpeed)
                               + 0.35 * cos(posWS.x * 0.85 - _Time.y * _WindSpeed * 1.3);
                float mask = saturate(IN.positionOS.y * 0.35);
                posWS.x += windWave * _WindStrength * mask;
                posWS.z += windWave * _WindStrength * 0.42 * mask;

                float radialDist = length(float3(IN.positionOS.x, max(0.0, IN.positionOS.y - 0.5), IN.positionOS.z));
                float3 sphereN = normalize(float3(IN.positionOS.x, max(0.35, IN.positionOS.y), IN.positionOS.z));
                float3 smoothOS = normalize(lerp(IN.normalOS, sphereN, _NormalUpBias));

                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(smoothOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                // Volume self-occlusion inside leaf cluster creates natural depth
                OUT.canopyAO = saturate(0.42 + radialDist * 0.24 + saturate(IN.positionOS.y * 0.14));
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 N = normalize((half3)IN.normalWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.posWS));

                // Airy 3D canopy leaf-gap perforation (breaks solid foam-ball silhouettes into lacy foliage clusters)
                float gapWave = 0.50 + 0.30 * sin(IN.posWS.x * 5.8 + IN.posWS.y * 5.2) * cos(IN.posWS.z * 6.3 - IN.posWS.y * 4.7)
                                     + 0.20 * sin(IN.posWS.x * 13.7 - IN.posWS.z * 12.9 + IN.posWS.y * 9.1);
                float ndvEdge = saturate(abs((float)dot(N, V)));
                float edgeThin = lerp(0.46, 1.0, smoothstep(0.10, 0.65, ndvEdge));
                float lacyAlpha = (float)tex.a * lerp(0.74, 1.18, gapWave) * edgeThin;
                clip(lacyAlpha - _Cutoff);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                half3 L = normalize((half3)sun.direction);

                // Smooth physical wrap-diffuse + balanced leaf canopy AO (no crushed black or white blowout)
                half wrap = saturate((dot(N, L) + 0.40h) / 1.40h);
                half directTerm = wrap * lerp(0.32h, 1.0h, (half)sun.shadowAttenuation) * lerp(0.64h, 1.08h, (half)IN.canopyAO);

                half3 deepCol = lerp(_MidColor.rgb * 0.46h, _ShadowColor.rgb, 0.54h);
                half3 albedo = lerp(deepCol, _MidColor.rgb, saturate(directTerm * 1.30h));
                albedo = lerp(albedo, _LitColor.rgb, smoothstep(0.45h, 0.95h, directTerm));

                // Multi-octave 3D leaf-cluster micro-detail breakup + filmic desaturation
                half luma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = lerp(albedo, half3(luma, luma, luma), 0.20h);
                half leafDetail = lerp(0.62h, 1.20h, saturate(dot(tex.rgb, half3(0.30h, 0.60h, 0.10h))));
                half worldVar = 0.86h + 0.14h * (half)sin(IN.posWS.x * 0.17 + IN.posWS.z * 0.21)
                              + 0.10h * (half)cos(IN.posWS.x * 1.9 + IN.posWS.y * 2.3 + IN.posWS.z * 1.7)
                              + 0.08h * (half)sin(IN.posWS.x * 4.7 - IN.posWS.z * 4.3);
                albedo *= leafDetail * worldVar * lerp(0.76h, 1.06h, (half)IN.canopyAO);

                // Real sky spherical harmonics bounce + clamped HDR sun irradiance (prevents #FFFFFF sakura blowout)
                half3 skyEnv = max((half3)SampleSH(N), half3(0.10h, 0.13h, 0.18h));
                half3 clampedSun = min((half3)sun.color, half3(1.50h, 1.42h, 1.32h));
                half3 col = albedo * (skyEnv * lerp(0.68h, 1.02h, (half)IN.canopyAO) + clampedSun * (0.24h + 0.78h * directTerm));

                // Golden-hour backlit subsurface scattering + subtle waxy cuticle sky reflection
                half ndotv = saturate(dot(N, V));
                half rim = pow(1.0h - ndotv, 3.8h) * 0.08h * saturate(wrap + 0.2h);
                half backlight = pow(saturate(dot(V, -L + N * 0.35h)), 3.4h) * 0.38h * (half)sun.shadowAttenuation * (half)IN.canopyAO;
                col += _RimColor.rgb * clampedSun * (rim + backlight * 0.48h);
                col += skyEnv * (pow(1.0h - ndotv, 4.5h) * 0.12h * (half)IN.canopyAO);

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
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _LitColor;
                half4 _MidColor;
                half4 _ShadowColor;
                half4 _RimColor;
                float _Cutoff;
                float _NormalUpBias;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END

            Varyings vertShadow(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 fragShadow(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float gapWave = 0.50 + 0.30 * sin(IN.posWS.x * 5.8 + IN.posWS.y * 5.2) * cos(IN.posWS.z * 6.3 - IN.posWS.y * 4.7)
                                     + 0.20 * sin(IN.posWS.x * 13.7 - IN.posWS.z * 12.9 + IN.posWS.y * 9.1);
                float lacyAlpha = (float)SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * lerp(0.74, 1.18, gapWave);
                clip(lacyAlpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
