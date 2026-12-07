Shader "ZhongshengBOTW/RealisticLakeWater"
{
    Properties
    {
        _ShallowColor ("Shallow Clear Emerald", Color) = (0.07, 0.42, 0.40, 1)
        _MidColor ("Mid Alpine Cerulean", Color) = (0.03, 0.24, 0.38, 1)
        _DeepColor ("Deep Mountain Lake", Color) = (0.014, 0.11, 0.22, 1)
        _FoamColor ("Shoreline Foam", Color) = (0.93, 0.96, 0.99, 1)
        _DepthFade ("Water Clarity Depth (m)", Range(0.5, 14.0)) = 3.6
        _FoamDistance ("Shore Foam Width (m)", Range(0.08, 1.8)) = 0.56
        _WaveSpeed ("Wave Speed", Range(0.2, 3.0)) = 0.90
        _NormalStrength ("Ripple Normal Strength", Range(0.05, 0.8)) = 0.34
        _ReflectStrength ("Sky Reflection Strength", Range(0.1, 1.2)) = 0.82
        _WaterDepthMap ("Baked Lakebed Depth Map", 2D) = "white" {}
        _SkyCube ("4K HDRI Sky Reflection", CUBE) = "" {}
        _SkyTint ("Sky Reflection Tint", Color) = (0.76, 0.88, 0.98, 1)
        _SkyRotation ("Sky Rotation (deg)", Range(0, 360)) = 155
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "RealisticWaterForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_WaterDepthMap);
            SAMPLER(sampler_WaterDepthMap);
            TEXTURECUBE(_SkyCube);
            SAMPLER(sampler_SkyCube);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _SkyTint;
                float _DepthFade;
                float _FoamDistance;
                float _WaveSpeed;
                float _NormalStrength;
                float _ReflectStrength;
                float _SkyRotation;
            CBUFFER_END

            // Optimized 4-octave golden-angle capillary wave field (~42% faster ALU than 7-octave!)
            float WaveHeight(float2 p, float t)
            {
                float2 q = p + float2(sin(p.y * 0.37) * 0.40, cos(p.x * 0.41) * 0.40);
                float h = 0.0;
                h += sin(dot(q, float2(0.84, 0.54)) + t * 1.12) * 0.24;
                h += cos(dot(q, float2(-0.62, 0.78)) - t * 0.96) * 0.20;
                h += sin(dot(q, float2(2.35, -1.65)) + t * 1.85) * 0.11;
                h += cos(dot(q, float2(-3.90, 2.85)) - t * 2.55) * 0.065;
                return h;
            }

            float3 RotateY(float3 v, float deg)
            {
                float rad = deg * 0.01745329;
                float c = cos(rad);
                float s = sin(rad);
                return float3(v.x * c - v.z * s, v.y, v.x * s + v.z * c);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                posWS.y += sin(posWS.x * 0.22 + posWS.z * 0.15 + t * 1.15) * 0.045
                         + cos(posWS.x * 0.14 - posWS.z * 0.24 - t * 0.92) * 0.035;

                OUT.posWS = posWS;
                OUT.uv = IN.uv;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = IN.posWS.xz;

                float eps = 0.085;
                float hC = WaveHeight(p, t);
                float hX = WaveHeight(p + float2(eps, 0.0), t);
                float hZ = WaveHeight(p + float2(0.0, eps), t);
                float3 N = normalize(float3((hC - hX) * _NormalStrength / eps, 1.0, (hC - hZ) * _NormalStrength / eps));

                float terrainDepth = SAMPLE_TEXTURE2D(_WaterDepthMap, sampler_WaterDepthMap, IN.uv).r * 6.0;

                float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float surfEyeDepth = IN.screenPos.w;
                float camDepth = sceneEyeDepth - surfEyeDepth;
                float validCamDepth = step(0.0001, rawDepth) * step(rawDepth, 0.9998) * step(0.02, camDepth) * step(camDepth, 35.0);
                float waterDepth = lerp(terrainDepth, min(terrainDepth, camDepth), validCamDepth);

                float dShallow = 1.0 - exp(-waterDepth / max(0.3, _DepthFade * 0.42));
                float dDeep = 1.0 - exp(-waterDepth / max(0.5, _DepthFade * 1.30));
                half3 waterBody = lerp(_ShallowColor.rgb, _MidColor.rgb, (half)dShallow);
                waterBody = lerp(waterBody, _DeepColor.rgb, (half)dDeep);

                Light sun = GetMainLight();
                float3 L = normalize(sun.direction);
                float3 viewVec = GetWorldSpaceViewDir(IN.posWS);
                float viewDist = length(viewVec);
                float3 V = viewVec / max(0.001, viewDist);
                float ndotl = saturate(dot(N, L));

                // Couple water body illumination to live Skybox SH + Sun color so sunset & moonlit nights look authentic!
                half3 skySH = max((half3)SampleSH(float3(0.0, 1.0, 0.0)), half3(0.10h, 0.14h, 0.22h));
                half3 sunCol = min((half3)sun.color, half3(1.40h, 1.32h, 1.20h));
                waterBody *= (skySH * 0.52h + sunCol * (half)lerp(0.58, 1.18, ndotl));

                float sss = pow(saturate(dot(V, -L + N * 0.65)), 3.0) * (0.35 + 0.65 * saturate(hC + 0.5));
                waterBody += half3(0.04h, 0.24h, 0.26h) * sunCol * (half)(sss * 0.65);

                // Organic non-repeating shallow underwater caustics (zero orthogonal polka-dot grid!)
                float shallowMask = smoothstep(1.45, 0.14, waterDepth);
                float2 wp = p * 0.55 + float2(hX - hC, hZ - hC) * 2.8;
                float c1 = sin(dot(wp, float2(1.73, 1.02)) + t * 1.15);
                float c2 = sin(dot(wp, float2(-0.84, 1.82)) - t * 0.92 + c1 * 0.65);
                float c3 = sin(dot(wp, float2(0.54, -1.91)) + t * 0.78 - c2 * 0.55);
                float ridge = 1.0 - saturate(abs(c1 + c2 + c3) * 0.42);
                float caustic = pow(ridge, 5.0);
                waterBody += half3(0.10h, 0.24h, 0.22h) * sunCol * (half)(caustic * shallowMask * 0.40);

                // Crisp 4K HDRI Sky & Cloud Reflection coupled with real Fresnel
                float3 R = reflect(-V, N);
                R.y = max(0.04, R.y);
                float3 rotR = RotateY(R, -_SkyRotation);
                half3 rawCube = SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, rotR, 0.85).rgb;
                half3 softCube = (rawCube / (1.0h + rawCube * 1.5h)) * _SkyTint.rgb * lerp(half3(0.35h, 0.42h, 0.56h), half3(1.05h, 1.02h, 1.00h), saturate(sunCol.r));
                half3 azureSky = lerp(half3(0.32h, 0.58h, 0.80h), half3(0.10h, 0.34h, 0.64h), (half)saturate(R.y * 1.7)) * max(skySH * 1.15h, half3(0.28h, 0.34h, 0.48h));
                float hasCube = step(0.002, dot(rawCube, half3(1, 1, 1)));
                half3 envRefl = lerp(azureSky, lerp(azureSky, softCube, 0.62h), (half)hasCube) * (half)_ReflectStrength;

                float ndotv = saturate(dot(N, V));
                half fresnel = (half)saturate(0.035 + 0.54 * pow(1.0 - ndotv, 4.2));

                float3 H = normalize(L + V);
                float ndoth = saturate(dot(N, H));
                float glintBreakup = smoothstep(-0.15, 0.45, sin(p.x * 7.1 - p.y * 5.7 + t * 2.1) * cos(p.x * 5.1 + p.y * 8.2 - t * 1.7));
                float distSpecFade = 1.0 - smoothstep(32.0, 165.0, viewDist);
                float specTight = pow(ndoth, 560.0) * 1.65 * (0.30 + 0.70 * glintBreakup);
                float specGlint = pow(ndoth, 115.0) * 0.18 * glintBreakup * distSpecFade;

                half3 col = lerp(waterBody, envRefl, fresnel) + sunCol * (half)(specTight + specGlint);

                float foamNoise = WaveHeight(p * 2.5, t * 1.35) * 0.5 + 0.5;
                float foamBreakup = saturate(0.45 + 0.55 * sin(p.x * 1.65 - p.y * 1.35 + t * 0.7) * cos(p.x * 0.85 + p.y * 1.95));
                float shoreMask = pow(saturate(1.0 - smoothstep(0.0, _FoamDistance, waterDepth)), 1.45);
                float waveBand = smoothstep(0.46, 0.86, sin(waterDepth * 13.0 - t * 2.6 + foamNoise * 4.8) * 0.5 + 0.5) * foamBreakup;
                float contactRing = smoothstep(0.22, 0.02, waterDepth) * (0.48 + 0.52 * foamNoise * foamBreakup);
                float foam = saturate(shoreMask * waveBand * 0.54 + contactRing * 0.72);
                col = lerp(col, _FoamColor.rgb * (skySH * 0.58h + sunCol * 0.52h), (half)(foam * 0.78));

                float alpha = saturate(smoothstep(0.0, 0.55, waterDepth) * 0.66 + dDeep * 0.30 + fresnel * 0.28 + foam * 0.72);
                alpha = clamp(alpha, 0.12, 0.94);

                col = MixFog(col, IN.fogFactor);
                return half4(col, (half)alpha);
            }
            ENDHLSL
        }
    }
}
