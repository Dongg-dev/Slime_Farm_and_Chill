Shader "Custom/AdvancedWaterURP"
{
    Properties
    {
        [Header(Colors and Depth Fade)]
        _ShallowColor ("Shallow Water Color", Color) = (0.14, 0.78, 0.80, 1.0)
        _MidColor ("Mid Water Color", Color) = (0.05, 0.44, 0.68, 1.0)
        _DeepColor ("Deep Water Color", Color) = (0.02, 0.14, 0.34, 1.0)
        _SubsurfaceColor ("Subsurface Crest Glow", Color) = (0.12, 0.88, 0.78, 1.0)
        _SubsurfaceStrength ("Subsurface Strength", Range(0.0, 2.0)) = 0.48
        _DepthDensity ("Depth Absorption Density", Range(0.05, 4.0)) = 0.65
        _ShallowDepthRange ("Shallow To Mid Range (m)", Range(0.2, 12.0)) = 2.6
        _DeepDepthRange ("Mid To Deep Range (m)", Range(1.0, 30.0)) = 8.5
        _EdgeSoftness ("Shoreline Soft Fade (m)", Range(0.02, 1.5)) = 0.24
        _WaterOpacity ("Base Opacity", Range(0.2, 1.0)) = 0.94
        _MaxDepth ("Max Depth Fallback (m)", Range(5.0, 60.0)) = 25.0

        [Header(Refraction and Caustics)]
        _RefractionStrength ("Refraction Strength", Range(0.0, 0.15)) = 0.032
        _CausticsColor ("Caustics Color", Color) = (0.80, 0.99, 1.0, 1.0)
        _CausticsStrength ("Underwater Caustics Strength (Optional)", Range(0.0, 2.0)) = 0.0
        _CausticsScale ("Caustics Scale", Range(0.1, 3.0)) = 0.55
        _CausticsSpeed ("Caustics Speed", Range(0.0, 3.0)) = 0.75
        _CausticsDepthFade ("Caustics Depth Fade (m)", Range(0.5, 10.0)) = 3.5

        [Header(Gerstner Vertex Waves)]
        _WaveAmplitude ("Wave Amplitude Scale", Range(0.0, 2.0)) = 1.0
        _WaveHorizontalScale ("Wave Horizontal Pinch", Range(0.0, 1.5)) = 0.85
        _WaveSpeed ("Wave Time Speed", Range(0.0, 3.0)) = 1.05
        _WaveA ("Wave A (DirX, DirZ, Steep, Len)", Vector) = (0.18, 0.98, 0.12, 16.0)
        _WaveB ("Wave B (DirX, DirZ, Steep, Len)", Vector) = (-0.52, 0.85, 0.09, 10.5)
        _WaveC ("Wave C (DirX, DirZ, Steep, Len)", Vector) = (0.76, 0.65, 0.07, 6.2)
        _WaveD ("Wave D (DirX, DirZ, Steep, Len)", Vector) = (-0.82, -0.57, 0.05, 3.8)
        _HorizonWaveFadeStart ("Horizon Wave Fade Start", Range(20.0, 300.0)) = 90.0
        _HorizonWaveFadeEnd ("Horizon Wave Fade End", Range(50.0, 600.0)) = 260.0

        [Header(Surface Detail Ripples)]
        _RippleScale ("Ripple World Scale", Range(0.1, 4.0)) = 0.85
        _RippleSpeed ("Ripple Speed", Range(0.0, 3.0)) = 0.65
        _RippleStrength ("Ripple Normal Strength", Range(0.0, 1.5)) = 0.42
        _MicroRippleScale ("Micro Ripple Scale", Range(0.5, 8.0)) = 2.6
        _MicroRippleStrength ("Micro Ripple Strength", Range(0.0, 1.0)) = 0.22

        [Header(Automatic Shore and Pier Contact Foam)]
        _FoamColor ("Foam Color", Color) = (0.94, 0.98, 1.0, 1.0)
        _ShoreFoamDepth ("Shore Foam Depth (m)", Range(0.05, 4.0)) = 1.15
        _ContactRingWidth ("Tight Contact Ring (m)", Range(0.02, 1.2)) = 0.34
        _ObstacleProbeRadius ("Pier and Rock 3D Probe Radius (m)", Range(0.0, 1.5)) = 0.55
        _ShoreWaveFreq ("Shore Surf Ripple Freq", Range(1.0, 20.0)) = 6.5
        _ShoreWaveSpeed ("Shore Surf Ripple Speed", Range(0.0, 6.0)) = 2.1
        _FoamNoiseScale ("Foam Cellular Scale", Range(0.2, 6.0)) = 1.45
        _FoamCutoff ("Foam Breakup Cutoff", Range(0.0, 0.9)) = 0.36
        _FoamSoftness ("Foam Edge Softness", Range(0.02, 0.5)) = 0.16
        _CrestFoamStrength ("Wave Crest Whitecap Strength", Range(0.0, 2.0)) = 0.38
        _CrestFoamThreshold ("Wave Crest Threshold", Range(0.02, 0.6)) = 0.16

        [Header(Sun and Moon Reflections and Fresnel)]
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.2
        _FresnelStrength ("Sky Reflection Strength", Range(0.0, 1.5)) = 0.82
        _HorizonReflectTint ("Horizon Reflection Tint", Color) = (0.68, 0.84, 0.96, 1.0)
        _NightReflectTint ("Night Sky Reflection Tint", Color) = (0.09, 0.16, 0.30, 1.0)

        _SunSpecIntensity ("Sun Glitter Intensity", Range(0.0, 6.0)) = 2.4
        _SunSparklePower ("Sun Tight Glitter Power", Range(32.0, 1024.0)) = 380.0
        _SunBroadPower ("Sun Broad Sheen Power", Range(8.0, 128.0)) = 36.0
        _SunBroadIntensity ("Sun Broad Sheen Intensity", Range(0.0, 2.0)) = 0.45

        _MoonSpecIntensity ("Moon Glitter Intensity", Range(0.0, 6.0)) = 2.8
        _MoonSparklePower ("Moon Tight Glitter Power", Range(32.0, 1024.0)) = 300.0
        _MoonBroadPower ("Moon Broad Sheen Power", Range(8.0, 128.0)) = 28.0
        _MoonBroadIntensity ("Moon Broad Sheen Intensity", Range(0.0, 2.0)) = 0.55
        _MoonFallbackDir ("Fallback Moon Dir (Edit Mode)", Vector) = (0.12, 0.42, -0.90, 0.0)
        _MoonFallbackColor ("Fallback Moon Color", Color) = (0.70, 0.84, 1.0, 1.0)
        _MoonFallbackIntensity ("Fallback Moon Intensity", Range(0.0, 2.0)) = 0.25

        _ShadowStrength ("Water Shadow Strength", Range(0.0, 1.0)) = 0.45
        _DepthFadeEnabled ("Use Scene Depth (1=Yes, 0=Horizon)", Range(0.0, 1.0)) = 1.0
        _AnimeStylize ("Anime Cel Ocean Stylization", Range(0.0, 1.0)) = 1.0
        _PetitPlanetStyle ("Petit Planet Cozy Wave Style", Range(0.0, 1.0)) = 1.0
        _ClarityBoost ("Crystal Underwater Clarity", Range(0.0, 1.0)) = 0.85
        _AnimeWebStrength ("Anime Surface Light-Web Strength", Range(0.0, 1.0)) = 0.20
        _AnimeWebScale ("Anime Surface Light-Web Scale", Range(0.1, 2.5)) = 0.42
        _AnimeSparkleStrength ("Anime 4-Point Star Glints", Range(0.0, 3.0)) = 1.45
        _WaveStrokeStrength ("Petit Planet Painted Wave Strokes", Range(0.0, 1.5)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "AdvancedWaterForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            // Global lighting uniforms pushed by NightSkyAndHorizonController (safe defaults if unset)
            float4 _WaterMoonDir;       // xyz = direction TO moon, w = 1 when synced
            float4 _WaterMoonColor;     // rgb = moon color
            float  _WaterMoonIntensity; // 0..1+
            float  _WaterNightFactor;   // 0 = day, 1 = night

            // Global rain intensity pushed by SeasonWeatherManager (0 = dry, 1 = heavy storm)
            float  _GlobalRainIntensity;

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _SubsurfaceColor;
                half  _SubsurfaceStrength;
                half  _DepthDensity;
                half  _ShallowDepthRange;
                half  _DeepDepthRange;
                half  _EdgeSoftness;
                half  _WaterOpacity;
                half  _MaxDepth;

                half  _RefractionStrength;
                half4 _CausticsColor;
                half  _CausticsStrength;
                half  _CausticsScale;
                half  _CausticsSpeed;
                half  _CausticsDepthFade;

                half  _WaveAmplitude;
                half  _WaveHorizontalScale;
                half  _WaveSpeed;
                float4 _WaveA;
                float4 _WaveB;
                float4 _WaveC;
                float4 _WaveD;
                float _HorizonWaveFadeStart;
                float _HorizonWaveFadeEnd;

                half  _RippleScale;
                half  _RippleSpeed;
                half  _RippleStrength;
                half  _MicroRippleScale;
                half  _MicroRippleStrength;

                half4 _FoamColor;
                half  _ShoreFoamDepth;
                half  _ContactRingWidth;
                half  _ObstacleProbeRadius;
                half  _ShoreWaveFreq;
                half  _ShoreWaveSpeed;
                half  _FoamNoiseScale;
                half  _FoamCutoff;
                half  _FoamSoftness;
                half  _CrestFoamStrength;
                half  _CrestFoamThreshold;

                half  _FresnelPower;
                half  _FresnelStrength;
                half4 _HorizonReflectTint;
                half4 _NightReflectTint;

                half  _SunSpecIntensity;
                half  _SunSparklePower;
                half  _SunBroadPower;
                half  _SunBroadIntensity;

                half  _MoonSpecIntensity;
                half  _MoonSparklePower;
                half  _MoonBroadPower;
                half  _MoonBroadIntensity;
                float4 _MoonFallbackDir;
                half4 _MoonFallbackColor;
                half  _MoonFallbackIntensity;

                half  _ShadowStrength;
                half  _DepthFadeEnabled;
                half  _AnimeStylize;
                half  _PetitPlanetStyle;
                half  _ClarityBoost;
                half  _AnimeWebStrength;
                half  _AnimeWebScale;
                half  _AnimeSparkleStrength;
                half  _WaveStrokeStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float  waveHeight : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // ============================================================
            // Procedural Noise & Cellular Helpers (Zero Texture Dependency)
            // ============================================================
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                // C2-continuous quintic interpolation eliminates grid creases in analytic ripple normals
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float FbmNoise(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(p);
                    p = mul(rot, p) * 2.05 + float2(17.1, 31.7);
                    a *= 0.5;
                }
                return v;
            }

            // Cellular Voronoi F1 distance (used for bubbly organic shore foam)
            float VoronoiDist(float2 p, float phase)
            {
                float2 n = floor(p);
                float2 f = frac(p);
                float minDist = 1.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 o = Hash22(n + g);
                        o = 0.5 + 0.42 * sin(phase + 6.2831853 * o);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        minDist = min(minDist, d);
                    }
                }
                return sqrt(minDist);
            }

            // True Voronoi Cell-Border Distance (F2 - F1): 0.0 exactly along thin, continuous connected anime water web lines!
            float VoronoiEdge(float2 p, float phase)
            {
                float2 n = floor(p);
                float2 f = frac(p);
                float f1 = 8.0;
                float f2 = 8.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 o = Hash22(n + g);
                        o = 0.5 + 0.40 * sin(phase + 6.2831853 * o);
                        float2 r = g + o - f;
                        float d = length(r);
                        if (d < f1)
                        {
                            f2 = f1;
                            f1 = d;
                        }
                        else if (d < f2)
                        {
                            f2 = d;
                        }
                    }
                }
                return max(0.0, f2 - f1);
            }

            // Multi-layer smooth procedural water ripple height with distance pre-filtering
            float SampleRippleHeight(float2 xz, float t, float microFade)
            {
                float2 uv1 = xz * _RippleScale + float2(0.14, 0.38) * t;
                float2 uv2 = xz * (_RippleScale * 1.43) + float2(-0.29, 0.21) * t;

                float h1 = ValueNoise(uv1) * 0.62 + ValueNoise(uv1 * 2.07 + float2(3.1, 7.4)) * (0.24 * microFade);
                float h2 = ValueNoise(uv2) * 0.62 + ValueNoise(uv2 * 1.97 - float2(5.2, 2.9)) * (0.24 * microFade);

                // Subtle directional micro-wavelets (fade cleanly before horizon to prevent shimmering noise)
                float micro = 0.0;
                if (microFade > 0.01)
                {
                    float2 m1 = xz * _MicroRippleScale + float2(0.35, 0.82) * (t * 1.30);
                    float2 m2 = xz * (_MicroRippleScale * 1.29) + float2(-0.62, 0.48) * (t * 1.15);
                    micro = (ValueNoise(m1) + ValueNoise(m2) - 1.0) * (_MicroRippleStrength * microFade);
                }

                return (h1 + h2 - 0.86) * _RippleStrength + micro;
            }

            float3 ComputeRippleNormalWS(float2 xz, float t, float3 baseNormalWS, float camDist)
            {
                float microFade = 1.0 - smoothstep(18.0, 68.0, camDist);
                float rippleFade = lerp(0.05, 1.0, 1.0 - smoothstep(32.0, 175.0, camDist));
                float eps = lerp(0.18, 0.65, saturate(camDist / 160.0));

                float hC = SampleRippleHeight(xz, t, microFade);
                float hX = SampleRippleHeight(xz + float2(eps, 0.0), t, microFade);
                float hZ = SampleRippleHeight(xz + float2(0.0, eps), t, microFade);

                float dX = (hX - hC) / eps;
                float dZ = (hZ - hC) / eps;

                float3 rippleN = normalize(float3(-dX * rippleFade, 1.0, -dZ * rippleFade));
                // Reoriented blend onto Gerstner wave normal
                return normalize(float3(
                    baseNormalWS.x + rippleN.x,
                    baseNormalWS.y * rippleN.y,
                    baseNormalWS.z + rippleN.z
                ));
            }

            // Concentric procedural raindrop ripple rings on water surface (zero-particle GPU ripples)
            float3 ComputeRainRippleLayer(float2 xz, float scale, float speed, float timeSec)
            {
                float2 p = xz * scale;
                float2 cell = floor(p);
                float2 local = frac(p);

                float2 accumN = float2(0.0, 0.0);
                float splash = 0.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 id = cell + g;
                        float2 rnd = Hash22(id);
                        float age = frac(timeSec * speed + rnd.x * 1.73 + rnd.y * 2.41);

                        float2 center = g + lerp(float2(0.18, 0.18), float2(0.82, 0.82), rnd);
                        float2 diff = local - center;
                        float dist = length(diff);
                        float maxR = 0.46;
                        float radius = age * maxR;
                        float fade = (1.0 - age) * (1.0 - age) * smoothstep(0.0, 0.06, age);

                        float band = exp(-pow((dist - radius) * 18.0, 2.0)) * fade;
                        float wave = sin((dist - radius) * 42.0) * band;
                        float2 dir2 = diff / max(dist, 0.001);

                        accumN += dir2 * wave;
                        splash += smoothstep(0.09, 0.0, dist) * smoothstep(0.18, 0.0, age) * 0.55 + band * 0.22;
                    }
                }
                return float3(accumN, saturate(splash));
            }

            // ============================================================
            // Gerstner Vertex Wave (World-Space Seamless)
            // ============================================================
            float3 GerstnerWave(float4 wave, float3 posWS, float t, float ampScale, float horizScale, inout float3 tangent, inout float3 binormal)
            {
                float steepness = clamp(wave.z * ampScale, 0.0, 0.28);
                float wavelength = max(wave.w, 0.75);
                float k = 6.28318530718 / wavelength;
                float c = sqrt(9.8 / k);
                float2 d = normalize(wave.xy + float2(1e-5, 0.0));
                float f = k * (dot(d, posWS.xz) - c * t);
                float a = steepness / k;

                float sinF = sin(f);
                float cosF = cos(f);

                tangent += float3(
                    -d.x * d.x * (steepness * sinF) * horizScale,
                    d.x * (steepness * cosF),
                    -d.x * d.y * (steepness * sinF) * horizScale
                );
                binormal += float3(
                    -d.x * d.y * (steepness * sinF) * horizScale,
                    d.y * (steepness * cosF),
                    -d.y * d.y * (steepness * sinF) * horizScale
                );

                return float3(
                    d.x * (a * cosF) * horizScale,
                    a * sinF,
                    d.y * (a * cosF) * horizScale
                );
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                // Gently calm distant waves near horizon to prevent sub-pixel shimmer
                float camDist = length(_WorldSpaceCameraPos.xz - posWS.xz);
                float horizonAtten = 1.0 - smoothstep(_HorizonWaveFadeStart, max(_HorizonWaveFadeEnd, _HorizonWaveFadeStart + 1.0), camDist);
                float amp = _WaveAmplitude * lerp(0.18, 1.0, horizonAtten);

                float t = _Time.y * _WaveSpeed;
                float3 tangent = float3(1.0, 0.0, 0.0);
                float3 binormal = float3(0.0, 0.0, 1.0);
                float3 disp = float3(0.0, 0.0, 0.0);

                if (amp > 0.0005)
                {
                    disp += GerstnerWave(_WaveA, posWS, t, amp, _WaveHorizontalScale, tangent, binormal);
                    disp += GerstnerWave(_WaveB, posWS, t * 1.08, amp, _WaveHorizontalScale, tangent, binormal);
                    disp += GerstnerWave(_WaveC, posWS, t * 1.17, amp, _WaveHorizontalScale, tangent, binormal);
                    disp += GerstnerWave(_WaveD, posWS, t * 1.28, amp, _WaveHorizontalScale, tangent, binormal);
                }

                posWS += disp;
                float3 normalWS = normalize(cross(binormal, tangent));

                OUT.positionWS = posWS;
                OUT.normalWS = normalWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.waveHeight = disp.y;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);

                return OUT;
            }

            // ============================================================
            // Helper: Check Skybox Raw Depth
            // ============================================================
            bool IsSkyDepth(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return (rawDepth <= 0.00001);
                #else
                    return (rawDepth >= 0.99999);
                #endif
            }

            // ============================================================
            // Dual-Lobe Celestial Specular (Sun or Moon Glitter Path)
            // ============================================================
            half3 ComputeCelestialSpecular(float3 normalWS, float3 viewDirWS, float3 lightDirWS, half3 lightColor, half intensity, half sparklePow, half broadPow, half broadInt)
            {
                // Suppress reflections when celestial body is below the horizon
                half elevationFade = smoothstep(-0.02, 0.14, lightDirWS.y);
                if (elevationFade <= 0.001 || intensity <= 0.001)
                    return half3(0, 0, 0);

                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfVec));

                // Tight dancing glitter sparkles on wave facets
                half sparkle = pow(NdotH, sparklePow) * intensity * 1.35;

                // Elongated shimmer path across gently tilting waves (classic sun/moon river of light)
                float3 pathNormal = normalize(lerp(float3(0.0, 1.0, 0.0), normalWS, 0.42));
                float pathNdotH = saturate(dot(pathNormal, halfVec));
                half broad = pow(pathNdotH, broadPow) * broadInt * intensity;

                return lightColor * (sparkle + broad) * elevationFade;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 viewVec = _WorldSpaceCameraPos - IN.positionWS;
                float camDist = length(viewVec);
                float3 viewDirWS = viewVec / max(camDist, 1e-5);

                // Distance-filtered ripple normal (crisp up close, silky smooth at the horizon)
                float rippleTime = _Time.y * _RippleSpeed;
                float3 normalWS = ComputeRippleNormalWS(IN.positionWS.xz, rippleTime, normalize(IN.normalWS), camDist);

                // Animated concentric raindrop ripples across Ocean & Lake during Rain/Storm
                half rainSplashGlow = 0.0;
                if (_GlobalRainIntensity > 0.01)
                {
                    float rainDistFade = (1.0 - smoothstep(18.0, 62.0, camDist)) * saturate(_GlobalRainIntensity);
                    if (rainDistFade > 0.005)
                    {
                        float3 rLayerA = ComputeRainRippleLayer(IN.positionWS.xz, 0.95, 1.35, _Time.y);
                        float3 rLayerB = ComputeRainRippleLayer(IN.positionWS.xz + float2(5.7, 3.1), 1.48, 1.65, _Time.y + 0.37);
                        float2 rainN = (rLayerA.xy * 0.65 + rLayerB.xy * 0.50) * (0.42 * rainDistFade);
                        normalWS = normalize(float3(normalWS.x + rainN.x, normalWS.y, normalWS.z + rainN.y));
                        rainSplashGlow = saturate((rLayerA.z * 0.65 + rLayerB.z * 0.55) * rainDistFade * 0.48);
                    }
                }

                // ============================================================
                // 1. Scene Depth, Vertical Water Depth & 3D Obstacle Contact Probe
                // ============================================================
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float surfaceEyeDepth = IN.screenPos.w;

                float verticalDepth = _MaxDepth;
                float viewDepth = _MaxDepth;
                float contactDist3D = _MaxDepth;
                float3 seabedPosWS = IN.positionWS - float3(0.0, _MaxDepth, 0.0);
                bool hitSky = true;

                if (_DepthFadeEnabled > 0.5)
                {
                    float rawDepth = SampleSceneDepth(screenUV);
                    hitSky = IsSkyDepth(rawDepth);

                    if (!hitSky)
                    {
                        float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                        viewDepth = max(0.0, sceneEyeDepth - surfaceEyeDepth);
                        seabedPosWS = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
                        verticalDepth = max(0.0, IN.positionWS.y - seabedPosWS.y);
                        contactDist3D = min(verticalDepth, length(seabedPosWS - IN.positionWS));
                    }

                    // 3D World-Space Proximity Probe around pier pilings, rocks & bridge posts (all 360 deg sides)
                    if (_ObstacleProbeRadius > 0.01 && surfaceEyeDepth < 120.0)
                    {
                        float2 projScale = float2(abs(UNITY_MATRIX_P[0][0]), abs(UNITY_MATRIX_P[1][1])) * 0.5;
                        float2 uvRadius = clamp((_ObstacleProbeRadius * projScale) / max(surfaceEyeDepth, 0.6), float2(0.001, 0.001), float2(0.022, 0.022));

                        static const float2 kProbeOffsets[8] = {
                            float2( 1.0,  0.0), float2(-1.0,  0.0),
                            float2( 0.0,  1.0), float2( 0.0, -1.0),
                            float2( 0.707,  0.707), float2(-0.707,  0.707),
                            float2( 0.707, -0.707), float2(-0.707, -0.707)
                        };

                        [unroll]
                        for (int i = 0; i < 8; i++)
                        {
                            float2 tapUV = clamp(screenUV + kProbeOffsets[i] * uvRadius, float2(0.001, 0.001), float2(0.999, 0.999));
                            float tapRaw = SampleSceneDepth(tapUV);
                            if (!IsSkyDepth(tapRaw))
                            {
                                float3 tapPosWS = ComputeWorldSpacePosition(tapUV, tapRaw, UNITY_MATRIX_I_VP);
                                // Only count geometry close to the water surface plane (filters out overhead palm fronds / pier deck)
                                if (abs(tapPosWS.y - IN.positionWS.y) < (_ObstacleProbeRadius * 1.15))
                                {
                                    float d3 = length(tapPosWS - IN.positionWS);
                                    contactDist3D = min(contactDist3D, d3);
                                }
                            }
                        }
                    }
                }

                // Effective optical depth blends vertical depth with view-ray depth smoothly
                float opticalDepth = lerp(verticalDepth, min(viewDepth, verticalDepth * 1.35 + 0.25), 0.35);

                // ============================================================
                // 2. Shallow-to-Deep Color Gradient (Luminous Anime Depth Bands)
                // ============================================================
                float shallowToMid = saturate(opticalDepth / max(_ShallowDepthRange, 0.05));
                float midToDeep = saturate((opticalDepth - _ShallowDepthRange * 0.45) / max(_DeepDepthRange, 0.2));
                float beerAbsorb = 1.0 - exp(-opticalDepth * _DepthDensity);

                // Soft painterly anime band shaping (clean turquoise -> azure -> cobalt transition)
                float s2mBlend = lerp(smoothstep(0.0, 1.0, shallowToMid), smoothstep(0.12, 0.88, shallowToMid), _AnimeStylize);
                float m2dBlend = lerp(smoothstep(0.0, 1.0, max(midToDeep, beerAbsorb * 0.85)), smoothstep(0.15, 0.85, max(midToDeep, beerAbsorb * 0.65)), _AnimeStylize);

                half3 waterBodyColor = lerp(_ShallowColor.rgb, _MidColor.rgb, s2mBlend);
                waterBodyColor = lerp(waterBodyColor, _DeepColor.rgb, m2dBlend);

                // ============================================================
                // 3. Crystal-Clear Refraction & Crisp Anime Underwater Caustics
                // ============================================================
                half3 refractedScene = waterBodyColor;
                half sceneVisibility = 0.0;

                if (_DepthFadeEnabled > 0.5)
                {
                    float refractMask = saturate(opticalDepth * 1.15) * (1.0 - smoothstep(35.0, 90.0, camDist));
                    float2 refractOffset = normalWS.xz * (_RefractionStrength * refractMask);
                    float2 refractUV = clamp(screenUV + refractOffset, float2(0.001, 0.001), float2(0.999, 0.999));

                    // Foreground guard: do not bleed pier posts or palm trees that are in front of water
                    float refractRawDepth = SampleSceneDepth(refractUV);
                    if (!IsSkyDepth(refractRawDepth))
                    {
                        float refractEyeDepth = LinearEyeDepth(refractRawDepth, _ZBufferParams);
                        if (refractEyeDepth < surfaceEyeDepth)
                        {
                            refractUV = screenUV;
                        }
                    }
                    else
                    {
                        refractUV = screenUV;
                    }

                    refractedScene = SampleSceneColor(refractUV);

                    // Crystal-clear optical visibility: sand, stones, pier legs & fish stay clearly visible through shallows!
                    float clearDensity = _DepthDensity * lerp(1.15, 0.52, _ClarityBoost);
                    float opacityPenalty = lerp(_WaterOpacity * 0.28, _WaterOpacity * 0.10, _ClarityBoost);
                    sceneVisibility = saturate(exp(-opticalDepth * clearDensity) * (1.0 - opacityPenalty));
                }

                // Compute underwater floor upward slope unconditionally (safe 2x2 quad derivatives, prevents streaks on vertical walls!)
                float3 bedDx = ddx(seabedPosWS);
                float3 bedDy = ddy(seabedPosWS);
                float3 bedCross = cross(bedDy, bedDx);
                float bedCrossLen = length(bedCross);
                float bedUpMask = (bedCrossLen > 1e-6) ? smoothstep(0.20, 0.65, abs(bedCross.y) / bedCrossLen) : 1.0;

                // ============================================================
                // 4. Lighting: Main Sun Light, Shadows, Moon Light & Ambient
                // ============================================================
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadowAtten = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);

                float3 sunDir = normalize(mainLight.direction);
                half3 sunColor = mainLight.color;
                half sunLum = dot(sunColor, half3(0.299, 0.587, 0.114));

                // Resolve Moon Light (synced from NightSkyAndHorizonController or Edit Mode fallback)
                float3 moonDir;
                half3 moonColor;
                half moonIntensity;
                half nightFactor;

                if (_WaterMoonDir.w > 0.5)
                {
                    moonDir = normalize(_WaterMoonDir.xyz);
                    moonColor = _WaterMoonColor.rgb;
                    moonIntensity = _WaterMoonIntensity;
                    nightFactor = saturate(_WaterNightFactor);
                }
                else
                {
                    moonDir = normalize(_MoonFallbackDir.xyz + float3(0.0, 1e-4, 0.0));
                    moonColor = _MoonFallbackColor.rgb;
                    moonIntensity = _MoonFallbackIntensity;
                    // Estimate night factor gracefully in Edit Mode from sun elevation/color
                    nightFactor = saturate(1.0 - smoothstep(0.08, 0.35, sunDir.y) * saturate(sunLum * 1.4));
                }

                // Ambient hemisphere light (automatically adapts to day/dusk/night)
                half3 skySH = SampleSH(normalWS);
                half3 diffuseSun = sunColor * (saturate(dot(normalWS, sunDir)) * 0.65 + 0.35) * shadowAtten;
                half3 diffuseMoon = moonColor * (saturate(dot(normalWS, moonDir)) * 0.6 + 0.4) * (moonIntensity * 0.75);
                half3 waterLighting = max(skySH * 0.85, half3(0.06, 0.09, 0.16)) + diffuseSun * 0.55 + diffuseMoon * 0.55;
                // Anime Ocean Mode: keep turquoise-cobalt colors fresh, bright, and clean (zero muddy grey!)
                half3 animeLit = max(waterLighting, lerp(half3(0.20, 0.28, 0.44), half3(0.98, 1.0, 1.02), 1.0 - nightFactor));
                waterLighting = lerp(waterLighting, animeLit, _AnimeStylize * 0.78);

                // Single clean sunlit Voronoi caustic web projected along sun rays onto the underwater floor & shallow sand!
                if (_DepthFadeEnabled > 0.5 && !hitSky && _CausticsStrength > 0.001)
                {
                    float shallowBoost = (1.0 - smoothstep(0.15, max(_CausticsDepthFade, 0.5), verticalDepth)) * smoothstep(0.02, 0.18, verticalDepth);
                    if (shallowBoost > 0.005 && bedUpMask > 0.005)
                    {
                        // Sample real directional shadow right on the underwater floor so caustics disappear cleanly inside bridge/tree shadows!
                        float4 bedShadowCoord = TransformWorldToShadowCoord(seabedPosWS);
                        Light bedLight = GetMainLight(bedShadowCoord);
                        float sunHitFloor = saturate(bedLight.shadowAttenuation) * saturate(sunDir.y * 3.5);
                        float moonHitFloor = moonIntensity * 0.45;
                        float lightEnergy = saturate(sunHitFloor + moonHitFloor);

                        // Project caustics along sunlight rays onto seabed (real underwater depth parallax!)
                        float2 sunProjXZ = seabedPosWS.xz - seabedPosWS.y * (sunDir.xz / max(sunDir.y, 0.35));
                        float cTime = _Time.y * _CausticsSpeed;
                        float2 cUV = sunProjXZ * _CausticsScale + normalWS.xz * 0.28 + float2(cTime * 0.12, cTime * 0.16);
                        float edgeDist = VoronoiEdge(cUV, cTime * 0.72);
                        float causticLine = 1.0 - smoothstep(0.008, 0.068, edgeDist);

                        // Subtle warm sunlight glow halo around the caustic lines on shallow bottoms
                        float causticGlow = (1.0 - smoothstep(0.02, 0.18, edgeDist)) * 0.22;
                        half3 sunlitCausticCol = lerp(_CausticsColor.rgb, max(sunColor, half3(0.85, 0.94, 1.0)) * 1.18, 0.38);
                        half3 nightCausticCol = moonColor * 0.75;
                        half3 finalCausticCol = lerp(sunlitCausticCol, nightCausticCol, nightFactor);

                        // Keep a tiny soft hint (0.12) in ambient shade so water still feels alive, full bright sparkle in direct sunlight!
                        float litMask = lerp(0.10, 1.0, lightEnergy);
                        refractedScene += finalCausticCol * ((causticLine + causticGlow) * _CausticsStrength * shallowBoost * bedUpMask * litMask);
                    }
                }

                // Blend crystal-clear underwater refracted bed (with sunlit caustics on floor) with vibrant anime water volume
                half3 litWaterBody = waterBodyColor * waterLighting;
                half3 clearTint = lerp(half3(1.0, 1.0, 1.0), lerp(half3(0.76, 1.0, 1.04), _ShallowColor.rgb * 1.35, 0.42), saturate(opticalDepth * 0.52 + 0.15));
                half3 baseWater = lerp(litWaterBody, refractedScene * clearTint, saturate(sceneVisibility));

                // Signature Anime Stylized Voronoi Surface Light-Web (ultra-thin connected F2-F1 water lines!)
                if (_AnimeStylize > 0.01 && _AnimeWebStrength > 0.001)
                {
                    float webFade = (1.0 - smoothstep(18.0, 95.0, camDist));
                    if (webFade > 0.01)
                    {
                        float wt = _Time.y * (_RippleSpeed * 0.52);
                        float2 wUV = IN.positionWS.xz * _AnimeWebScale + normalWS.xz * 0.42;
                        float wEdge = VoronoiEdge(wUV + float2(wt * 0.12, wt * 0.18), wt * 0.75);
                        float webLine = 1.0 - smoothstep(0.006, 0.055, wEdge);
                        half3 webCol = lerp(_CausticsColor.rgb, half3(1.0, 1.0, 1.0), 0.72) * lerp(half3(0.35, 0.52, 0.78), half3(1.0, 1.0, 1.0), 1.0 - nightFactor);
                        baseWater += webCol * (webLine * _AnimeWebStrength * _AnimeStylize * webFade * 0.85);
                    }
                }

                // Subsurface Scattering (turquoise glow through backlit wave crests)
                float sssHeight = saturate((IN.waveHeight + 0.04) * 3.8);
                float sunBack = pow(saturate(dot(viewDirWS, -sunDir + normalWS * 0.45)), 3.0);
                float moonBack = pow(saturate(dot(viewDirWS, -moonDir + normalWS * 0.45)), 3.0);
                half3 sssContrib = _SubsurfaceColor.rgb * _SubsurfaceStrength * (
                    sunColor * (sunBack * 0.65 + sssHeight * 0.50) * shadowAtten * saturate(sunDir.y * 4.0) +
                    moonColor * (moonBack * 0.55 + sssHeight * 0.35) * moonIntensity * 0.65
                );
                baseWater += sssContrib * (1.0 - saturate(sceneVisibility * 0.55));

                // ============================================================
                // 5. Sky Fresnel + Crisp Anime Specular & Twinkling Star Glints
                // ============================================================
                float NdotV = saturate(dot(normalWS, viewDirWS));
                float fresnel = saturate(0.02 + 0.98 * pow(1.0 - NdotV, _FresnelPower));

                float3 reflectDir = reflect(-viewDirWS, normalWS);
                reflectDir.y = abs(reflectDir.y);

                // Clean Anime sky reflection (keeps water crystal-clear when looking down, luminous sky tint at horizon!)
                half3 envReflect = GlossyEnvironmentReflection(reflectDir, IN.positionWS, 0.08, 1.0, screenUV);
                half3 horizonTint = lerp(_HorizonReflectTint.rgb, _NightReflectTint.rgb, nightFactor);
                half3 skyReflect = lerp(envReflect, horizonTint, lerp(0.25, 0.58, _AnimeStylize));

                // Suppress murky reflection in clear shallows so crystal transparency shines!
                float reflMask = fresnel * _FresnelStrength * lerp(1.0, 0.48, saturate(sceneVisibility * _ClarityBoost));
                half3 surfaceColor = lerp(baseWater, skyReflect, reflMask);

                // Sun Glitter Path (with crisp anime cel specular bands!)
                half3 sunSpec = ComputeCelestialSpecular(
                    normalWS, viewDirWS, sunDir,
                    sunColor, _SunSpecIntensity * shadowAtten,
                    _SunSparklePower, _SunBroadPower, _SunBroadIntensity
                );

                // Cute 4-point cross star glints (✦) dancing across Petit Planet's sunlit/starry sea!
                if (_AnimeStylize > 0.01 && _AnimeSparkleStrength > 0.005)
                {
                    float glintDistFade = 1.0 - smoothstep(14.0, 115.0, camDist);
                    float3 sunHalf = normalize(sunDir + viewDirWS);
                    float sunZone = pow(saturate(dot(normalWS, sunHalf)), lerp(28.0, 10.0, _PetitPlanetStyle)) * saturate(sunDir.y * 4.0) * shadowAtten;
                    float3 moonHalf = normalize(moonDir + viewDirWS);
                    float moonZone = pow(saturate(dot(normalWS, moonHalf)), 10.0) * moonIntensity;
                    // Gentle ambient star-sea twinkles across open water even outside direct sun path
                    float cozyAmbientZone = _PetitPlanetStyle * lerp(0.24, 0.42, nightFactor);

                    float2 sUV = IN.positionWS.xz * 1.65 + normalWS.xz * 1.45;
                    float2 gCell = floor(sUV);
                    float2 gFrac = frac(sUV) - 0.5;
                    float2 gRnd2 = Hash22(gCell);
                    float2 starPos = (gRnd2 - 0.5) * 0.48;
                    float2 d = gFrac - starPos;

                    float twinkle = sin(_Time.y * 3.6 + gRnd2.x * 37.0 + gRnd2.y * 19.0) * 0.5 + 0.5;
                    twinkle = pow(twinkle, 2.2);
                    float starMask = smoothstep(0.58, 0.96, gRnd2.x * (0.55 + 0.45 * twinkle));

                    // Crisp 4-point diamond cross star shape (✦)
                    float crossH = exp(-abs(d.x) * 14.0) * exp(-abs(d.y) * 52.0);
                    float crossV = exp(-abs(d.y) * 14.0) * exp(-abs(d.x) * 52.0);
                    float coreDot = exp(-dot(d, d) * 180.0);
                    float starShape = saturate(coreDot * 1.15 + (crossH + crossV) * 0.95);

                    half3 dayStarCol = lerp(sunColor, half3(1.0, 0.99, 0.88), 0.55);
                    half3 nightStarCol = half3(0.86, 0.90, 1.0);
                    half3 starColor = lerp(dayStarCol, nightStarCol, nightFactor);

                    float zoneBoost = saturate(sunZone * 2.2 + moonZone * 2.0 + cozyAmbientZone);
                    sunSpec += starColor * (starShape * starMask * zoneBoost * _AnimeSparkleStrength * _AnimeStylize * glintDistFade * 1.9);
                }

                // Moon Shimmer Path (Night / Twilight)
                half3 moonSpec = ComputeCelestialSpecular(
                    normalWS, viewDirWS, moonDir,
                    moonColor, _MoonSpecIntensity * moonIntensity,
                    _MoonSparklePower, _MoonBroadPower, _MoonBroadIntensity
                );

                // Additional point/spot lights (e.g., pier lanterns reflecting on the water in Forward/Forward+!)
                half3 addLightSpec = half3(0, 0, 0);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        float3 halfV = normalize(addLight.direction + viewDirWS);
                        half spec = pow(saturate(dot(normalWS, halfV)), 96.0) * 1.45;
                        addLightSpec += addLight.color * (spec * atten);
                    LIGHT_LOOP_END
                #endif

                surfaceColor += sunSpec + moonSpec + addLightSpec;

                // ============================================================
                // 6. Petit Planet Scalloped Swash Waves, Painted Crests & Soft Contact Foam
                // ============================================================
                half foamMask = 0.0;
                half softFoamTintMask = 0.0;

                // Soft rounded cellular bubble pattern for creamy toy-box foam cutouts
                float2 foamUV = IN.positionWS.xz * _FoamNoiseScale + normalWS.xz * 0.32;
                float foamNoiseA = FbmNoise(foamUV + float2(_Time.y * 0.14, _Time.y * 0.20));
                float foamCells = 1.0 - VoronoiDist(foamUV * 1.35 - float2(_Time.y * 0.10, -_Time.y * 0.14), _Time.y * 0.55);
                float foamPattern = saturate(foamNoiseA * 0.52 + foamCells * 0.56);

                if (_DepthFadeEnabled > 0.5)
                {
                    if (_PetitPlanetStyle > 0.5)
                    {
                        // Playful scalloped beach contour curve (smooth sinusoidal bays & curves along the coastline!)
                        float scallop = sin(IN.positionWS.x * 0.34 + _Time.y * 0.55) * 0.24
                                      + sin(IN.positionWS.x * 0.78 - _Time.y * 0.42 + IN.positionWS.z * 0.25) * 0.10;
                        float shapedDist = max(0.0, contactDist3D + scallop * saturate(contactDist3D * 1.4));

                        // (a) Soft pillowy cream contact ring hugging the waterline, pier pilings & rocks
                        float ringEdge = 1.0 - smoothstep(0.0, max(_ContactRingWidth, 0.06), shapedDist);
                        float softRing = smoothstep(0.28, 0.42, ringEdge + (foamCells - 0.45) * 0.22);

                        // (b) Dual rhythmic surging scalloped swash ribbons rolling gracefully onto the beach!
                        float shoreZone = 1.0 - smoothstep(0.0, max(_ShoreFoamDepth * 1.35, 0.2), contactDist3D);
                        float normDist = saturate(shapedDist / max(_ShoreFoamDepth * 1.25, 0.15));

                        // Ribbon 1: Primary creamy swash lip + lacy pastel bubble wake
                        float tWave1 = frac(_Time.y * (_ShoreWaveSpeed * 0.155));
                        float surgePos1 = lerp(0.98, 0.04, 1.0 - pow(1.0 - tWave1, 2.2)); // rolls inward & eases softly at sand
                        float fade1 = smoothstep(0.0, 0.14, tWave1) * (1.0 - smoothstep(0.72, 1.0, tWave1));
                        float distToLip1 = normDist - surgePos1;
                        float lip1 = (1.0 - smoothstep(0.025, 0.085, abs(distToLip1))) * fade1;
                        float wake1 = (1.0 - smoothstep(0.0, 0.26, distToLip1)) * smoothstep(-0.02, 0.04, distToLip1)
                                    * smoothstep(0.46, 0.60, foamCells) * fade1 * 0.75;

                        // Ribbon 2: Secondary staggered swash wave half a cycle behind (continuous cozy rhythm!)
                        float tWave2 = frac(_Time.y * (_ShoreWaveSpeed * 0.155) + 0.5);
                        float surgePos2 = lerp(0.98, 0.04, 1.0 - pow(1.0 - tWave2, 2.2));
                        float fade2 = smoothstep(0.0, 0.14, tWave2) * (1.0 - smoothstep(0.72, 1.0, tWave2));
                        float distToLip2 = normDist - surgePos2;
                        float lip2 = (1.0 - smoothstep(0.022, 0.075, abs(distToLip2))) * fade2;
                        float wake2 = (1.0 - smoothstep(0.0, 0.22, distToLip2)) * smoothstep(-0.02, 0.04, distToLip2)
                                    * smoothstep(0.48, 0.62, foamCells) * fade2 * 0.68;

                        // Crisp creamy cel-cut foam silhouette (storybook Petit Planet feel!)
                        float swashRaw = max(max(lip1, wake1), max(lip2, wake2)) * shoreZone;
                        float swashFoam = smoothstep(0.24, 0.34, swashRaw + (foamNoiseA - 0.5) * 0.12);
                        softFoamTintMask = saturate(max(wake1, wake2) * shoreZone * 0.65);

                        foamMask = max(softRing, swashFoam);
                    }
                    else
                    {
                        float crispSoft = lerp(_FoamSoftness, max(_FoamSoftness * 0.26, 0.022), _AnimeStylize);
                        float tightFactor = 1.0 - smoothstep(0.0, max(_ContactRingWidth, 0.04), contactDist3D);
                        float tightFoam = smoothstep(_FoamCutoff * 0.52, _FoamCutoff * 0.52 + crispSoft, foamPattern * 0.65 + tightFactor * 0.82) * tightFactor;

                        float shoreFactor = 1.0 - smoothstep(0.0, max(_ShoreFoamDepth, 0.1), contactDist3D);
                        float surfPhase = contactDist3D * _ShoreWaveFreq - _Time.y * _ShoreWaveSpeed + foamNoiseA * 2.2;
                        float surfBands = saturate(sin(surfPhase) * 0.5 + 0.5);
                        surfBands = pow(surfBands, lerp(2.2, 3.4, _AnimeStylize)) * shoreFactor;

                        float shoreFoam = smoothstep(_FoamCutoff, _FoamCutoff + crispSoft, foamPattern * 0.55 + surfBands * 0.88) * shoreFactor;
                        foamMask = max(tightFoam, shoreFoam * lerp(0.92, 1.0, _AnimeStylize));
                    }
                }

                // (c) Petit Planet Painted Crescent Wave-Crest Brush Strokes across open ocean swells!
                if (_PetitPlanetStyle > 0.5 && _WaveStrokeStrength > 0.005)
                {
                    float strokeDistFade = 1.0 - smoothstep(28.0, 145.0, camDist);
                    float crestBand = smoothstep(_CrestFoamThreshold * 0.75, _CrestFoamThreshold + 0.12, IN.waveHeight);
                    // Elongated soft hand-painted crescent brush strokes riding along the rolling wave crests
                    float2 strokeUV = float2(IN.positionWS.x * 0.22 + sin(IN.positionWS.z * 0.25) * 0.35, IN.positionWS.z * 0.58 - _Time.y * 0.65);
                    float strokeNoise = ValueNoise(strokeUV) * 0.65 + ValueNoise(strokeUV * 2.1 + float2(4.2, 1.9)) * 0.35;
                    float paintedStroke = smoothstep(0.60, 0.72, strokeNoise) * crestBand * _WaveStrokeStrength * strokeDistFade;
                    foamMask = max(foamMask, saturate(paintedStroke));
                }
                else if (_CrestFoamStrength > 0.001)
                {
                    float crestSoft = lerp(0.26, 0.08, _AnimeStylize);
                    float crestFactor = smoothstep(_CrestFoamThreshold, _CrestFoamThreshold + 0.14, IN.waveHeight);
                    float crestFoam = smoothstep(0.46, 0.46 + crestSoft, foamPattern) * crestFactor * _CrestFoamStrength;
                    foamMask = max(foamMask, saturate(crestFoam));
                }

                // Creamy pastel storybook foam (warm milk-white by day, soft lavender-silver under starry night)
                half3 animeDayFoam = lerp(half3(0.56, 0.64, 0.90), half3(1.0, 0.995, 0.98), 1.0 - nightFactor);
                half3 foamLit = _FoamColor.rgb * lerp(
                    saturate(
                        max(skySH * 1.05, half3(0.14, 0.18, 0.28)) +
                        sunColor * (0.68 * shadowAtten * saturate(sunDir.y * 4.0 + 0.15)) +
                        moonColor * (0.75 * moonIntensity)
                    ),
                    animeDayFoam,
                    _AnimeStylize * 0.80
                );
                // Soft pastel mint-white glow halo right beneath lacy foam wake
                surfaceColor = lerp(surfaceColor, lerp(surfaceColor, foamLit, 0.45), softFoamTintMask * (1.0 - foamMask));
                surfaceColor = lerp(surfaceColor, foamLit, saturate(max(foamMask, rainSplashGlow * 0.65)));

                // ============================================================
                // 7. Crystal-Clear Edge Alpha & Atmospheric Horizon Fog
                // ============================================================
                half edgeAlpha = (_DepthFadeEnabled > 0.5)
                    ? saturate(contactDist3D / max(_EdgeSoftness, 0.02))
                    : 1.0;

                // Let shallow & mid anime water stay genuinely crystal-clear while foam & deep ocean stay solid!
                half minBodyAlpha = lerp(0.82, 0.58, _ClarityBoost);
                half depthAlpha = lerp(minBodyAlpha, 0.98, saturate(opticalDepth * 0.32 + fresnel * 0.55));
                half finalAlpha = saturate(max(edgeAlpha * depthAlpha, foamMask * 0.98));
                if (_DepthFadeEnabled > 0.5)
                {
                    finalAlpha *= saturate(contactDist3D / max(_EdgeSoftness * 0.22, 0.015));
                }

                surfaceColor = MixFog(surfaceColor, IN.fogFactor);
                return half4(surfaceColor, finalAlpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
