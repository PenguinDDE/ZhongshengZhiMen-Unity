Shader "ZhongshengAAA/SwayingAnimeGrass"
{
    Properties
    {
        _BaseColor ("Root Meadow Color", Color) = (0.14, 0.19, 0.08, 1)
        _TipColor ("Sunlit Meadow Tip", Color) = (0.31, 0.39, 0.15, 1)
        _DryTipColor ("Golden Dry Tip", Color) = (0.44, 0.41, 0.19, 1)
        _WindSpeed ("Wind Speed", Range(0.5, 5.0)) = 1.6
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
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  bladeH     : TEXCOORD0;
                float  windVar    : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float3 posWS      : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _DryTipColor;
                float _WindSpeed;
                float _WindBend;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float h = saturate(IN.uv.y);

                float gust = sin(posWS.x * 0.22 + posWS.z * 0.16 + _Time.y * _WindSpeed)
                           + 0.45 * cos(posWS.x * 0.48 - _Time.y * _WindSpeed * 1.25);
                posWS.x += gust * _WindBend * h * h;
                posWS.z += gust * _WindBend * 0.42 * h * h;

                float3 toBlade = posWS - _ZhongshengPlayerPos.xyz;
                float distXZ = length(toBlade.xz);
                float pushMask = 1.0 - smoothstep(0.25, 1.85, distXZ);
                if (pushMask > 0.001)
                {
                    float2 pushDir = normalize(toBlade.xz + float2(0.0001, 0.0001));
                    posWS.xz += pushDir * pushMask * 0.65 * h;
                    posWS.y -= pushMask * 0.22 * h;
                }

                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.bladeH = h;
                OUT.windVar = saturate(gust * 0.2 + 0.6);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light sun = GetMainLight(shadowCoord);
                float patchMix = saturate(sin(IN.posWS.x * 0.13 + IN.posWS.z * 0.11) * 0.5 + 0.5);
                half3 tip = lerp(_TipColor.rgb, _DryTipColor.rgb, patchMix * 0.48);
                half3 albedo = lerp(_BaseColor.rgb, tip, pow(IN.bladeH, 0.85));

                float shadowFactor = lerp(0.45, 1.0, sun.shadowAttenuation);
                half3 lighting = sun.color * (0.82 * shadowFactor) + SampleSH(float3(0, 1, 0)) * 0.55;
                half3 col = albedo * lighting * (0.84 + 0.18 * IN.windVar);

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
