Shader "ZhongshengBOTW/FountainPoolWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.18, 0.64, 0.68, 1)
        _DeepColor ("Deep Sapphire", Color) = (0.06, 0.32, 0.48, 1)
        _FoamColor ("Foam Rim Tint", Color) = (0.94, 0.97, 1.0, 1)
        _SkyCube ("4K HDRI Sky Reflection", CUBE) = "white" {}
        _WaveSpeed ("Wave Speed", Range(0.2, 3.0)) = 1.15
        _NormalStrength ("Ripple Strength", Range(0.05, 1.2)) = 0.35
        _ReflectStrength ("Sky Reflection", Range(0.0, 1.2)) = 0.78
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+2" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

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
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            TEXTURECUBE(_SkyCube);
            SAMPLER(sampler_SkyCube);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _NormalStrength;
                float _ReflectStrength;
            CBUFFER_END

            float PoolWave(float2 uv, float2 p, float t)
            {
                float distC = length(uv - 0.5);
                float ring1 = sin(distC * 32.0 - t * 2.4) * 0.48;
                float ring2 = sin(distC * 54.0 - t * 3.1 + 1.2) * 0.24;
                float cross1 = sin(p.x * 5.2 + p.y * 4.4 - t * 1.4) * 0.22;
                float cross2 = cos(p.x * 6.8 - p.y * 5.6 + t * 1.1) * 0.16;
                return ring1 + ring2 + cross1 + cross2;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                posWS.y += PoolWave(IN.uv, posWS.xz, t) * 0.012;
                OUT.posWS = posWS;
                OUT.uv = IN.uv;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = IN.posWS.xz;

                float eps = 0.035;
                float hC = PoolWave(IN.uv, p, t);
                float hX = PoolWave(IN.uv + float2(0.01, 0.0), p + float2(eps, 0.0), t);
                float hZ = PoolWave(IN.uv + float2(0.0, 0.01), p + float2(0.0, eps), t);
                float3 N = normalize(float3((hC - hX) * _NormalStrength * 1.6, 1.0, (hC - hZ) * _NormalStrength * 1.6));

                // Smooth radial depth gradient: deeper near center, luminous turquoise toward stone basin rim
                float2 centered = abs(IN.uv - 0.5) * 2.0;
                float edgeBox = max(centered.x, centered.y);
                float radialDist = length(IN.uv - 0.5) * 2.0;
                float depthMix = saturate(1.0 - radialDist * 0.85);
                half3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, (half)depthMix);

                Light sun = GetMainLight();
                float3 L = normalize(sun.direction);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                half3 skySH = max((half3)SampleSH(float3(0.0, 1.0, 0.0)), half3(0.18h, 0.22h, 0.30h));
                half3 sunCol = min((half3)sun.color, half3(1.35h, 1.25h, 1.15h));
                waterBody *= (skySH * 0.62h + sunCol * 0.68h);

                // Subtle underwater caustic shimmer
                float caust = pow(saturate((sin(p.x * 4.5 + p.y * 3.1 + t * 1.8) + sin(p.x * -3.6 + p.y * 5.2 - t * 1.5)) * 0.45 + 0.45), 3.0);
                waterBody += half3(0.10h, 0.26h, 0.28h) * sunCol * (half)(caust * 0.55);

                // Clean Fresnel sky reflection
                float3 R = reflect(-V, N);
                R.y = max(0.05, R.y);
                half3 rawCube = SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, R, 1.0).rgb;
                half3 softCube = rawCube / (1.0h + rawCube * 1.4h);
                half3 skyFallback = lerp(half3(0.45h, 0.64h, 0.82h), half3(0.18h, 0.40h, 0.66h), (half)saturate(R.y * 1.5)) * max(skySH * 1.1h, half3(0.32h, 0.36h, 0.45h));
                float hasCube = step(0.002, dot(rawCube, half3(1, 1, 1)));
                half3 envRefl = lerp(skyFallback, lerp(skyFallback, softCube, 0.65h), (half)hasCube) * (half)_ReflectStrength;

                float ndotv = saturate(dot(N, V));
                half fresnel = (half)saturate(0.08 + 0.48 * pow(1.0 - ndotv, 3.6));

                // Sun specular sparkle
                float3 H = normalize(L + V);
                float ndoth = saturate(dot(N, H));
                float spec = pow(ndoth, 180.0) * 1.25;

                // Soft feathered basin rim foam + center splash ring
                float centerFoam = smoothstep(0.22, 0.08, radialDist) * (0.35 + 0.25 * sin(t * 3.0 + hC * 4.0));
                float rimNoise = 0.65 + 0.35 * sin(p.x * 7.0 + p.y * 6.0 - t * 2.0);
                float rimFoam = smoothstep(0.84, 0.98, edgeBox) * rimNoise * 0.52;
                float foam = saturate(centerFoam + rimFoam);

                half3 col = lerp(waterBody, envRefl, fresnel) + sunCol * (half)spec;
                col = lerp(col, _FoamColor.rgb * (skySH * 0.55h + sunCol * 0.55h), (half)(foam * 0.78));

                float alpha = clamp(0.72 + depthMix * 0.14 + fresnel * 0.16 + foam * 0.22, 0.68, 0.92);
                col = MixFog(col, IN.fogFactor);
                return half4(col, (half)alpha);
            }
            ENDHLSL
        }
    }
}
