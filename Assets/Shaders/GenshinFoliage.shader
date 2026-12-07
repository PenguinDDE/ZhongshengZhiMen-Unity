Shader "ZhongshengAAA/GenshinBacklitFoliage"
{
    Properties
    {
        _TopColor ("Sunlit Canopy Color", Color) = (0.48, 0.86, 0.36, 1)
        _BottomColor ("Shadow Canopy Color", Color) = (0.12, 0.34, 0.28, 1)
        _TranslucencyColor ("Sun Backlight Glow", Color) = (0.85, 1.0, 0.45, 1)
        _WindSpeed ("Wind Speed", Range(0.2, 4.0)) = 1.6
        _WindStrength ("Wind Sway Strength", Range(0.0, 0.6)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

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
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  localY     : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half4 _TranslucencyColor;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WindSpeed;
                float wave = sin(posWS.x * 0.35 + posWS.z * 0.25 + t) * cos(posWS.y * 0.5 + t * 0.7);
                posWS.x += wave * _WindStrength;
                posWS.z += cos(posWS.z * 0.4 - t * 1.1) * _WindStrength * 0.7;

                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.localY = saturate(IN.positionOS.y * 0.5 + 0.5);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                float3 L = normalize(sun.direction);

                float ndotl = dot(N, L) * 0.5 + 0.5;
                float litBand = smoothstep(0.32, 0.68, ndotl * lerp(0.55, 1.0, sun.shadowAttenuation));

                // Painterly Genshin foliage gradient + sunlit leaf translucency
                half3 albedo = lerp(_BottomColor.rgb, _TopColor.rgb, saturate(IN.localY * 0.6 + litBand * 0.55));
                float backlight = pow(saturate(dot(V, -L)), 3.2) * (0.35 + 0.65 * IN.localY);
                float rim = pow(1.0 - saturate(dot(N, V)), 3.0) * 0.25 * litBand;

                half3 ambient = SampleSH(N) * 0.42;
                half3 finalCol = albedo * (sun.color * (0.55 + 0.55 * litBand) + ambient)
                               + _TranslucencyColor.rgb * backlight * 0.65 * sun.color
                               + _TopColor.rgb * rim;

                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
