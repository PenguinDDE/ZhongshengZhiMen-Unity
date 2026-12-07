Shader "ZhongshengBOTW/StylizedWildflower"
{
    Properties
    {
        _FlowerColA ("Daisy Ivory", Color) = (0.92, 0.90, 0.82, 1)
        _FlowerColB ("Buttercup Gold", Color) = (0.88, 0.72, 0.22, 1)
        _FlowerColC ("Sky Flax Blue", Color) = (0.48, 0.66, 0.86, 1)
        _FlowerColD ("Sakura Rose", Color) = (0.86, 0.56, 0.66, 1)
        _WindSpeed ("Wind Speed", Range(0.5, 5.0)) = 1.85
        _WindBend ("Wind Bend", Range(0.05, 0.8)) = 0.20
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float  colorHash  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _FlowerColA;
                half4 _FlowerColB;
                half4 _FlowerColC;
                half4 _FlowerColD;
                float _WindSpeed;
                float _WindBend;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 originWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float h = saturate((IN.positionOS.y - 0.30) * 6.5);

                float bigWave = sin(posWS.x * 0.13 + posWS.z * 0.10 - _Time.y * _WindSpeed) * 0.5 + 0.5;
                float ripple = sin(posWS.x * 0.48 - posWS.z * 0.36 + _Time.y * _WindSpeed * 1.45) * 0.35;
                float gust = bigWave + ripple * 0.35;
                posWS.x += (gust - 0.3) * _WindBend * h;
                posWS.z += (gust - 0.3) * _WindBend * 0.52 * h;

                float3 toFlower = posWS - _ZhongshengPlayerPos.xyz;
                float distXZ = length(toFlower.xz);
                float pushMask = 1.0 - smoothstep(0.22, 1.75, distXZ);
                if (pushMask > 0.001)
                {
                    float2 pushDir = normalize(toFlower.xz + float2(0.0001, 0.0001));
                    posWS.xz += pushDir * pushMask * 0.52 * h;
                    posWS.y -= pushMask * 0.16 * h;
                }

                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.colorHash = frac(sin(dot(originWS.xz, float2(12.9898, 78.233))) * 43758.5453);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);

                half3 petal = _FlowerColB.rgb;
                if (IN.colorHash < 0.28) petal = _FlowerColA.rgb;
                else if (IN.colorHash < 0.52) petal = _FlowerColB.rgb;
                else if (IN.colorHash < 0.78) petal = _FlowerColC.rgb;
                else petal = _FlowerColD.rgb;

                half3 skySH = max((half3)SampleSH(half3(0.0h, 1.0h, 0.0h)), half3(0.08h, 0.11h, 0.16h));
                half3 lightTint = skySH * 0.78h + min((half3)sun.color, half3(1.20h, 1.15h, 1.05h)) * (half)(sun.shadowAttenuation * 0.72 + 0.18);
                half3 col = petal * lightTint;

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
