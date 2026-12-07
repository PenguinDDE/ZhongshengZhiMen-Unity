Shader "ZhongshengAAA/ParryStarburstGlint"
{
    Properties
    {
        [HDR] _MainColor ("Glint Color", Color) = (2.8, 2.0, 0.45, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+12" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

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

                float core = exp(-dot(p, p) * 20.0);
                float hBeam = exp(-abs(p.y) * 24.0) * exp(-abs(p.x) * 2.2);
                float vBeam = exp(-abs(p.x) * 24.0) * exp(-abs(p.y) * 2.6);
                float diag1 = exp(-abs(p.x + p.y) * 20.0) * exp(-r * 3.8) * 0.45;
                float diag2 = exp(-abs(p.x - p.y) * 20.0) * exp(-r * 3.8) * 0.45;

                float edgeMask = smoothstep(1.0, 0.72, r);
                float intensity = saturate(core * 1.4 + hBeam * 1.1 + vBeam * 0.95 + diag1 + diag2) * edgeMask;

                half3 col = _MainColor.rgb * intensity + half3(1.0h, 0.98h, 0.90h) * (half)(core * edgeMask);
                return half4(col, intensity);
            }
            ENDHLSL
        }
    }
}
