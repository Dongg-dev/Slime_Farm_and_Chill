Shader "Custom/AnimeRainParticleURP"
{
    Properties
    {
        _BaseColor ("Rain Tint Color", Color) = (0.80, 0.91, 1.0, 0.62)
        _HighlightColor ("Silver Backlit Core", Color) = (0.98, 0.99, 1.0, 1.0)
        _Mode ("Mode (0=SilverNeedle, 1=SplashRing, 2=RainCurtain, 3=SprayBead, 4=Snowflake)", Range(0, 4)) = 0
        _SoftParticlesFade ("Soft Particle Depth Fade (m)", Range(0.05, 4.0)) = 0.55
        _NearCameraFade ("Near Camera Fade Distance (m)", Range(0.0, 8.0)) = 1.6
        _LightResponse ("Sky & Lightning Brightness Boost", Range(0.0, 2.0)) = 0.75
        _CurtainTiling ("Curtain Streak Tiling (XY) & Speed (ZW)", Vector) = (8.0, 1.4, 0.38, 4.2)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+12"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "AnimeRainParticlePass"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // Global indoor shelter volumes (clips ALL rain, snow, splash & rain curtain pixels inside roofs/houses!)
            float  _ShelterBoxCount;
            float4 _ShelterBoxMin[8];
            float4 _ShelterBoxMax[8];

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                half4  _HighlightColor;
                float  _Mode;
                float  _SoftParticlesFade;
                float  _NearCameraFade;
                half   _LightResponse;
                float4 _CurtainTiling;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                float  camDist    : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float3 positionWS : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float RainHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float RainNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(RainHash21(i), RainHash21(i + float2(1, 0)), u.x),
                    lerp(RainHash21(i + float2(0, 1)), RainHash21(i + float2(1, 1)), u.x),
                    u.y
                );
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.camDist = length(_WorldSpaceCameraPos - posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.positionWS = posWS;
                return OUT;
            }

            float EvaluateParticleOutdoorMask(float3 posWS)
            {
                float exposure = 1.0;
                int count = min((int)round(_ShelterBoxCount), 8);
                [loop]
                for (int i = 0; i < count; i++)
                {
                    float3 bMin = _ShelterBoxMin[i].xyz;
                    float3 bMax = _ShelterBoxMax[i].xyz;
                    float3 dLow = posWS - bMin;
                    float3 dHigh = bMax - posWS;
                    float insideX = smoothstep(-0.15, 0.15, min(dLow.x, dHigh.x));
                    float insideZ = smoothstep(-0.15, 0.15, min(dLow.z, dHigh.z));
                    float insideY = smoothstep(-0.15, 0.15, min(dLow.y, dHigh.y));
                    exposure = min(exposure, 1.0 - insideX * insideZ * insideY);
                }
                return exposure;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                // Never render rain, snow, splash, or rain curtain inside a roofed house interior!
                float outdoorMask = EvaluateParticleOutdoorMask(IN.positionWS);
                if (outdoorMask <= 0.01)
                    discard;

                float2 uv = IN.uv;
                half alphaShape = 0.0;
                half coreGlow = 0.0;

                if (_Mode < 0.5)
                {
                    // Mode 0: Makoto Shinkai luminous crystal rain needle
                    // Stretched billboard: uv.x = across thickness, uv.y = along streak (0=head, 1=tail)
                    float dx = abs(uv.x - 0.5) * 2.0;
                    // Razor-fine luminous center + soft glassy outer glow
                    float coreLine = smoothstep(0.62, 0.0, dx);
                    float softHalo = smoothstep(1.0, 0.0, dx) * 0.45;
                    float widthMask = saturate(coreLine * coreLine + softHalo * softHalo);

                    // Teardrop head slightly brighter near bottom, long silky tapered tail upward
                    float headRound = smoothstep(0.0, 0.07, uv.y);
                    float tailTaper = pow(smoothstep(1.0, 0.05, uv.y), 1.65);
                    float headSpark = smoothstep(0.24, 0.03, uv.y) * smoothstep(0.75, 0.0, dx) * headRound;

                    alphaShape = saturate(widthMask * headRound * tailTaper + headSpark * 0.45);
                    coreGlow = saturate(coreLine * tailTaper * 0.7 + headSpark * 1.15);
                }
                else if (_Mode < 1.5)
                {
                    // Mode 1: Crisp expanding anime splash ring on impact
                    float2 centered = (uv - 0.5) * 2.0;
                    float r = length(centered);
                    float outerRing = exp(-pow((r - 0.72) * 7.5, 2.0));
                    float innerRing = exp(-pow((r - 0.40) * 9.0, 2.0)) * 0.45;
                    alphaShape = saturate(outerRing + innerRing) * smoothstep(1.0, 0.88, r);
                    coreGlow = outerRing * 0.9;
                }
                else if (_Mode < 2.5)
                {
                    // Mode 2: Soft scrolling distant anime rain curtain sheets
                    float2 centered = (uv - 0.5) * 2.0;
                    float radialSoft = smoothstep(1.0, 0.22, length(centered));

                    float2 sUV1 = uv * _CurtainTiling.xy + float2(uv.y * _CurtainTiling.z, _Time.y * _CurtainTiling.w);
                    float2 sUV2 = uv * (_CurtainTiling.xy * 1.72) + float2(uv.y * _CurtainTiling.z * 1.25 + 3.1, _Time.y * (_CurtainTiling.w * 1.35));

                    float streak1 = pow(RainNoise(float2(sUV1.x * 3.0, sUV1.y * 0.28)), 2.5);
                    float streak2 = pow(RainNoise(float2(sUV2.x * 3.6, sUV2.y * 0.34)), 2.7);
                    float sheetMist = 0.14 + (streak1 * 0.72 + streak2 * 0.58);

                    alphaShape = saturate(sheetMist * radialSoft);
                    coreGlow = saturate((streak1 + streak2) * 0.55);
                }
                else if (_Mode < 3.5)
                {
                    // Mode 3: Luminous bouncing micro-spray droplet (Weathering With You ground crown!)
                    float2 centered = (uv - 0.5) * 2.0;
                    float r = length(centered);
                    float bead = smoothstep(1.0, 0.12, r);
                    alphaShape = bead * bead;
                    coreGlow = smoothstep(0.65, 0.0, r);
                }
                else
                {
                    // Mode 4: Soft fluffy anime snowflake
                    float2 centered = (uv - 0.5) * 2.0;
                    float r = length(centered);
                    float puff = pow(smoothstep(1.0, 0.0, r), 1.65);
                    alphaShape = puff;
                    coreGlow = smoothstep(0.55, 0.0, r);
                }

                // Soft depth fade so rain never cuts harshly through roofs/ground
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthFade = saturate((sceneEyeDepth - IN.screenPos.w) / max(_SoftParticlesFade, 0.05));

                float nearFade = (_NearCameraFade > 0.01)
                    ? smoothstep(_NearCameraFade * 0.35, _NearCameraFade, IN.camDist)
                    : 1.0;

                // Respond gently to live Sun/Moon/Storm Lightning brightness so rain catches flashes!
                Light mainLight = GetMainLight();
                half3 envLit = max(half3(0.45, 0.54, 0.68), mainLight.color * 0.85 + half3(0.32, 0.38, 0.48));
                half3 litTint = lerp(half3(1.0, 1.0, 1.0), envLit, _LightResponse);

                half3 col = lerp(_BaseColor.rgb, _HighlightColor.rgb, coreGlow * 0.75) * IN.color.rgb * litTint;
                half finalAlpha = saturate(alphaShape * _BaseColor.a * IN.color.a * depthFade * nearFade * outdoorMask);

                col = MixFog(col, IN.fogFactor);
                return half4(col, finalAlpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
