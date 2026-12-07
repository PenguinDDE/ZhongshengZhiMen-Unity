Shader "ZhongshengZhiMen/LanxiSpiritWater"
{
    Properties
    {
        _ShallowColor ("Shallow Lake Color", Color) = (0.06, 0.17, 0.16, 0.88)
        _DeepColor ("Deep Lake Color", Color) = (0.02, 0.08, 0.11, 0.96)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.20, 0.34, 0.44, 1.0)
        _WaveSpeed ("Wave Speed", Range(0.1, 3.0)) = 0.55
        _WaveScale ("Wave Scale", Range(0.05, 1.5)) = 0.24
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float fogFactor : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _SkyReflectColor;
                float _WaveSpeed;
                float _WaveScale;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                posWS.y += sin(posWS.x * 0.3 + t) * 0.05 + cos(posWS.z * 0.25 - t * 1.1) * 0.04;
                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = IN.posWS.xz * _WaveScale;

                float nx = cos(p.x * 3.1 + t * 1.3) * 0.06 + sin((p.x + p.y) * 5.7 - t * 1.8) * 0.035;
                float nz = sin(p.y * 2.8 - t * 1.1) * 0.06 + cos((p.x - p.y) * 4.9 + t * 1.5) * 0.035;
                float3 N = normalize(float3(nx, 1.0, nz));
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                Light sun = GetMainLight();
                float3 L = normalize(sun.direction);
                float3 H = normalize(L + V);

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.6);
                float spec = pow(saturate(dot(N, H)), 240.0) * 1.35;

                half3 baseWater = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.35 + nx * 3.5));
                half3 refl = lerp(baseWater, _SkyReflectColor.rgb * (0.45 + 0.55 * sun.color), saturate(fresnel * 0.72 + 0.08));
                half3 col = refl + sun.color * spec;
                col = MixFog(col, IN.fogFactor);
                return half4(col, lerp(_DeepColor.a, 0.97, fresnel));
            }
            ENDHLSL
        }
    }
}
