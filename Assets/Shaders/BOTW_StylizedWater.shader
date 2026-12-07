Shader "ZhongshengBOTW/StylizedWater"
{
    Properties
    {
        _ShallowColor ("BOTW Shallow Teal", Color) = (0.12, 0.52, 0.62, 0.88)
        _DeepColor ("Deep Sapphire Lake", Color) = (0.04, 0.24, 0.42, 0.95)
        _FoamColor ("Stylized Ripple Crest", Color) = (0.74, 0.90, 0.96, 1.0)
        _WaveSpeed ("Wave Speed", Range(0.2, 3.0)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                posWS.y += sin(posWS.x * 0.14 + t * 1.2) * 0.045 + cos(posWS.z * 0.17 - t * 0.95) * 0.04;
                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = IN.posWS.xz;

                // Domain-warped organic elongated wind ripples (ZERO polka-dot grid spots!)
                float warp = sin(p.x * 0.13 + p.y * 0.09 + t * 0.7) * 1.4;
                float s1 = sin(p.y * 0.85 + warp + t * 1.35);
                float s2 = sin(p.x * 0.38 - p.y * 0.62 - warp * 0.7 - t * 1.1);
                float s3 = sin((p.x * 0.25 + p.y * 0.72) * 1.7 + t * 1.6);
                float streak = smoothstep(0.76, 0.92, s1 * 0.45 + s2 * 0.35 + s3 * 0.20);

                float3 N = normalize(float3(
                    (s2 * 0.045 + s3 * 0.025),
                    1.0,
                    (s1 * 0.055 - s2 * 0.03)
                ));

                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                Light sun = GetMainLight();
                float3 L = normalize(sun.direction);
                float3 H = normalize(L + V);

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.0);
                float sparkle = smoothstep(0.986, 0.996, saturate(dot(N, H))) * 0.65;

                half3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.28 + fresnel * 0.62 + s1 * 0.08));
                half3 col = lerp(baseCol, _FoamColor.rgb, streak * 0.24);
                col += sun.color * sparkle * 0.45;

                col = MixFog(col, IN.fogFactor);
                return half4(col, lerp(_DeepColor.a, _ShallowColor.a, fresnel));
            }
            ENDHLSL
        }
    }
}
