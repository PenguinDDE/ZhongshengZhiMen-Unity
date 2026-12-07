Shader "ZhongshengAAA/DangerTelegraphDecal"
{
    Properties
    {
        [HDR] _MainColor ("Fill Color", Color) = (1.0, 0.16, 0.22, 0.34)
        [HDR] _RingColor ("Outer Ring Color", Color) = (1.8, 0.32, 0.25, 0.95)
        _Progress ("Charge Progress", Range(0.0, 1.0)) = 0.0
        _Pulse ("Pulse", Range(0.0, 1.0)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Offset -2, -2

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _MainColor;
                half4 _RingColor;
                float _Progress;
                float _Pulse;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 1.0) discard;

                float angle = atan2(p.y, p.x);
                float ticks = smoothstep(-0.15, 0.35, sin(angle * 12.0));

                // Whisper-thin grounded dust/ember shockwave fill
                float emberNoise = 0.65 + 0.35 * sin(angle * 23.0 + r * 40.0) * cos(angle * 11.0 - r * 24.0);
                float baseMask = smoothstep(0.98, 0.88, r) * 0.06;

                float progR = max(0.05, _Progress * 0.95);
                float chargeFill = smoothstep(progR + 0.03, progR - 0.02, r) * (0.08 + 0.08 * _Progress);
                float chargeEdge = smoothstep(0.04, 0.0, abs(r - progR)) * 0.42 * emberNoise;

                // Broken organic shockwave perimeter instead of solid arcade neon ring
                float outerRing = smoothstep(0.91, 0.945, r) * smoothstep(1.0, 0.97, r) * emberNoise;
                float innerTicks = smoothstep(0.84, 0.865, r) * smoothstep(0.90, 0.875, r) * ticks * 0.35;

                half3 fillCol = _MainColor.rgb * (baseMask + chargeFill);
                half3 ringCol = _RingColor.rgb * (outerRing + chargeEdge + innerTicks) * (0.85 + 0.18 * _Pulse);
                float alpha = saturate((baseMask + chargeFill) * _MainColor.a + (outerRing + chargeEdge + innerTicks) * _RingColor.a * 0.78);

                return half4(fillCol + ringCol, alpha);
            }
            ENDHLSL
        }
    }
}
