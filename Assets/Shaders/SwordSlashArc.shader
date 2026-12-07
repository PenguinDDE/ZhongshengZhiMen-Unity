Shader "ZhongshengAAA/SwordSlashArc"
{
    Properties
    {
        [HDR] _MainColor ("Slash Core Color", Color) = (0.4, 2.2, 1.8, 1)
        [HDR] _EdgeColor ("Slash Edge Color", Color) = (1.6, 2.4, 2.0, 1)
        _Progress ("Swipe Progress", Range(0.0, 1.0)) = 0.5
        _Alpha ("Opacity", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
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
                half4 _EdgeColor;
                float _Progress;
                float _Alpha;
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
                float head = max(0.18, _Progress);
                float tail = saturate(head - 0.72);
                float along = smoothstep(tail, head, IN.uv.x);
                float tipFalloff = 1.0 - smoothstep(max(0.1, head - 0.08), min(1.0, head + 0.04), IN.uv.x);
                float endTaper = smoothstep(0.0, 0.14, IN.uv.x) * smoothstep(1.0, 0.86, IN.uv.x);
                float arcMask = along * tipFalloff * endTaper;

                float streak1 = pow(sin(IN.uv.y * 54.0 + IN.uv.x * 16.0) * 0.5 + 0.5, 2.4);
                float streak2 = cos(IN.uv.x * 22.0 - IN.uv.y * 18.0) * 0.5 + 0.5;
                float streaks = lerp(0.32, 1.48, streak1 * 0.70 + streak2 * 0.30);

                float radialMask = pow(saturate(IN.uv.y), 2.1) * (1.0 - smoothstep(0.90, 1.0, IN.uv.y));
                float razorEdge = smoothstep(0.82, 0.93, IN.uv.y) * (1.0 - smoothstep(0.94, 1.0, IN.uv.y));
                float leadingTip = smoothstep(max(0.0, head - 0.16), head, IN.uv.x) * tipFalloff * smoothstep(0.55, 0.92, IN.uv.y) * endTaper;

                half3 steelWhite = half3(1.85h, 2.15h, 2.45h);
                half3 sparkGold = half3(2.80h, 1.35h, 0.32h);
                half3 col = lerp(_MainColor.rgb * streaks * 0.72h, _EdgeColor.rgb * 1.10h, saturate(razorEdge * 0.85));
                col = lerp(col, steelWhite, saturate(razorEdge * 0.72 + leadingTip * 0.45));
                col += sparkGold * (half)(leadingTip * 0.48);

                float alpha = saturate(pow(along, 1.35) * tipFalloff * endTaper * radialMask * streaks * 1.08) * _Alpha;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
