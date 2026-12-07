Shader "ZhongshengBOTW/StylizedGrass"
{
    Properties
    {
        _BaseColor ("Soil AO Meadow Root", Color) = (0.07, 0.11, 0.05, 1)
        _MidColor ("Lush Meadow Mid", Color) = (0.17, 0.25, 0.11, 1)
        _TipColor ("Sunlit Realistic Meadow Tip", Color) = (0.31, 0.37, 0.17, 1)
        _DryTipColor ("Warm Golden Dry Tip", Color) = (0.48, 0.41, 0.22, 1)
        _ShadowTint ("Cool Natural Shadow", Color) = (0.36, 0.44, 0.50, 1)
        _WindSpeed ("Wind Speed", Range(0.5, 5.0)) = 1.85
        _WindBend ("Wind Bend", Range(0.05, 0.8)) = 0.24
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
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

            float4 _ZhongshengPlayerPos;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  bladeH     : TEXCOORD0;
                float  windGust   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float3 posWS      : TEXCOORD3;
                float  viewDist   : TEXCOORD4;
                float3 rootWS     : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _MidColor;
                half4 _TipColor;
                half4 _DryTipColor;
                half4 _ShadowTint;
                float _WindSpeed;
                float _WindBend;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 rootWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float h = saturate(IN.uv.y);

                float viewDist = length(_WorldSpaceCameraPos - rootWS);
                // Smoothly sink grass into matching terrain between 70m and 100m to eliminate distant sub-pixel aliasing!
                float distFade = 1.0 - smoothstep(70.0, 100.0, viewDist);
                posWS.y = lerp(rootWS.y - 0.06, posWS.y, distFade);
                h *= distFade;

                float bigWave = sin(rootWS.x * 0.13 + rootWS.z * 0.10 - _Time.y * _WindSpeed) * 0.5 + 0.5;
                float ripple = sin(rootWS.x * 0.48 - rootWS.z * 0.36 + _Time.y * _WindSpeed * 1.45) * 0.35;
                float gust = bigWave + ripple * 0.35;

                posWS.x += (gust - 0.3) * _WindBend * h * h;
                posWS.z += (gust - 0.3) * _WindBend * 0.52 * h * h;

                float3 toBlade = posWS - _ZhongshengPlayerPos.xyz;
                float distXZ2 = dot(toBlade.xz, toBlade.xz);
                float distXZ = sqrt(max(distXZ2, 1e-6));
                float pushMask = 1.0 - smoothstep(0.22, 1.75, distXZ);
                if (pushMask > 0.001)
                {
                    float2 pushDir = toBlade.xz * rsqrt(max(distXZ2, 1e-5));
                    posWS.xz += pushDir * pushMask * 0.56 * h;
                    posWS.y -= pushMask * 0.18 * h;
                }

                OUT.posWS = posWS;
                // Per-clump stable root position: all shading noise / shadow lookups use this (no per-pixel shimmer on thin blades!)
                OUT.rootWS = rootWS;
                OUT.viewDist = viewDist;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.bladeH = h;
                OUT.windGust = saturate(bigWave);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(IN.rootWS + float3(0.0, 0.35, 0.0));
                Light sun = GetMainLight(shadowCoord);
                half3 L = normalize((half3)sun.direction);
                half3 V = (half3)SafeNormalize(_WorldSpaceCameraPos - IN.posWS);

                // Multi-scale organic meadow color variation (olive, meadow green, warm straw tips)
                half patch = (half)(sin(IN.rootWS.x * 0.14 + IN.rootWS.z * 0.12) * cos(IN.rootWS.x * 0.08 - IN.rootWS.z * 0.17) * 0.5 + 0.5);
                half microVar = (half)(sin(IN.rootWS.x * 1.85 - IN.rootWS.z * 1.45) * 0.06 + 0.97);
                half3 tipCol = lerp(_TipColor.rgb, _DryTipColor.rgb, patch * 0.62h);
                tipCol = lerp(tipCol, tipCol * 1.12h, smoothstep(0.55h, 0.96h, (half)IN.windGust) * 0.38h);

                half3 albedo = lerp(_BaseColor.rgb, _MidColor.rgb, smoothstep(0.05h, 0.52h, (half)IN.bladeH));
                albedo = lerp(albedo, tipCol, smoothstep(0.42h, 1.0h, (half)IN.bladeH)) * microVar;

                // Coupled URP Skybox SH ambient + deep soil root AO (NaN-free: no pow/unclamped normalize!)
                half3 envAmbient = max((half3)SampleSH(half3(0.0h, 1.0h, 0.0h)), half3(0.08h, 0.11h, 0.16h));
                half3 sunCap = clamp((half3)sun.color, half3(0.18h, 0.22h, 0.30h), half3(1.18h, 1.10h, 0.98h));
                half3 shadowEnv = lerp(_ShadowTint.rgb * envAmbient, envAmbient * 1.02h, 0.50h);
                half shadowVis = smoothstep(0.15h, 0.85h, (half)sun.shadowAttenuation);

                half sssRaw = saturate(dot(V, -L));
                half backSSS = sssRaw * sssRaw * (half)IN.bladeH * shadowVis;

                half3 lightTint = lerp(shadowEnv, shadowEnv * 0.62h + sunCap * 0.84h, shadowVis);
                half rootAO = lerp(0.28h, 1.04h, (half)IN.bladeH);
                half3 col = albedo * lightTint * rootAO
                          + half3(0.32h, 0.38h, 0.14h) * sunCap * backSSS * 0.22h;

                half farBlend = smoothstep(68.0h, 98.0h, (half)IN.viewDist);
                col = lerp(col, _BaseColor.rgb * lightTint * 1.45h, farBlend * 0.65h);
                col = clamp(col, half3(0.0h, 0.0h, 0.0h), half3(2.2h, 2.2h, 2.2h));

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
