Shader "Custom/AnimeSkyboxURP"
{
    Properties
    {
        [Header(Day Sky Palette)]
        _DayZenithColor ("Day Zenith Color", Color) = (0.10, 0.40, 0.84, 1.0)
        _DayMidColor ("Day Mid-Sky Color", Color) = (0.31, 0.66, 0.96, 1.0)
        _DayHorizonColor ("Day Horizon Color", Color) = (0.76, 0.91, 0.99, 1.0)

        [Header(Sunset and Dawn Palette)]
        _SunsetZenithColor ("Sunset Zenith Color", Color) = (0.14, 0.17, 0.44, 1.0)
        _SunsetMidColor ("Sunset Mid-Sky Color", Color) = (0.86, 0.38, 0.50, 1.0)
        _SunsetHorizonColor ("Sunset Horizon Color", Color) = (1.00, 0.68, 0.36, 1.0)
        _SunsetSunSideGlow ("Sunset Sun-Side Glow", Color) = (1.00, 0.54, 0.24, 1.0)
        _SunsetGlowStrength ("Sunset Azimuth Glow Strength", Range(0.0, 2.0)) = 0.78

        [Header(Night Sky Palette)]
        _NightZenithColor ("Night Zenith Color", Color) = (0.015, 0.032, 0.11, 1.0)
        _NightMidColor ("Night Mid-Sky Color", Color) = (0.048, 0.095, 0.24, 1.0)
        _NightHorizonColor ("Night Horizon Color", Color) = (0.11, 0.18, 0.34, 1.0)

        [Header(Gradient Shaping)]
        _MidBandHeight ("Mid-Sky Band Height", Range(0.08, 0.65)) = 0.28
        _ZenithCurve ("Zenith Transition Curve", Range(0.3, 3.0)) = 0.85

        [Header(Sun Settings)]
        _SunColor ("Sun Core Color", Color) = (1.0, 0.97, 0.88, 1.0)
        _SunHaloColor ("Sun Halo Color", Color) = (1.0, 0.78, 0.46, 1.0)
        _SunRadius ("Sun Disc Radius", Range(0.008, 0.12)) = 0.034
        _SunSoftness ("Sun Edge Softness", Range(0.001, 0.04)) = 0.008
        _SunHaloIntensity ("Sun Halo Intensity", Range(0.0, 3.0)) = 1.25
        _SunHaloPower ("Sun Halo Tightness", Range(4.0, 128.0)) = 22.0
        _SunCoreIntensity ("Sun Core Brightness", Range(0.5, 5.0)) = 2.4

        [Header(Moon and Lunar Phase Settings)]
        _MoonBrightColor ("Moon Lit Color", Color) = (1.0, 0.97, 0.88, 1.0)
        _MoonCraterColor ("Moon Maria Shade Color", Color) = (0.76, 0.82, 0.92, 1.0)
        _MoonEarthshineColor ("Moon Dark Side Earthshine", Color) = (0.07, 0.11, 0.22, 1.0)
        _MoonHaloColor ("Moon Halo Color", Color) = (0.64, 0.80, 1.0, 1.0)
        _MoonRadius ("Moon Disc Radius", Range(0.01, 0.16)) = 0.056
        _MoonSoftness ("Moon Edge Softness", Range(0.001, 0.03)) = 0.004
        _MoonPhase ("Lunar Phase (0=New 0.25=Crescent 0.5=Full)", Range(0.0, 1.0)) = 0.24
        _MoonPhaseSoftness ("Lunar Terminator Softness", Range(0.02, 0.45)) = 0.11
        _MoonBrightness ("Moon Disc Brightness", Range(0.5, 4.0)) = 2.0
        _MoonHaloIntensity ("Moon Halo Intensity", Range(0.0, 2.5)) = 0.82
        _MoonHaloPower ("Moon Halo Tightness", Range(4.0, 128.0)) = 26.0
        _MoonCraterStrength ("Moon Surface Detail", Range(0.0, 1.0)) = 0.34
        _MoonFallbackDir ("Fallback Moon Dir (Edit Mode)", Vector) = (0.16, 0.41, -0.90, 0.0)

        [Header(Twinkling Starfield and Milky Way)]
        _StarIntensity ("Star Brightness", Range(0.0, 3.0)) = 1.45
        _StarDensity ("Star Grid Density", Range(30.0, 220.0)) = 115.0
        _StarTwinkleSpeed ("Star Twinkle Speed", Range(0.0, 8.0)) = 2.4
        _StarThreshold ("Star Rarity Threshold", Range(0.65, 0.98)) = 0.86
        _StarHorizonFade ("Star Horizon Fade Height", Range(0.02, 0.45)) = 0.20

        _MilkyWayColorA ("Milky Way Inner Glow", Color) = (0.28, 0.44, 0.82, 1.0)
        _MilkyWayColorB ("Milky Way Nebula Tint", Color) = (0.56, 0.40, 0.78, 1.0)
        _MilkyWayIntensity ("Milky Way Intensity", Range(0.0, 1.5)) = 0.42
        _MilkyWayWidth ("Milky Way Band Width", Range(0.1, 0.8)) = 0.34

        [Header(High Altitude Anime Wisps)]
        _CirrusStrength ("Wispy Cirrus Strength", Range(0.0, 1.0)) = 0.24
        _CirrusScale ("Wispy Cirrus Scale", Range(0.5, 6.0)) = 2.1
        _CirrusSpeed ("Wispy Cirrus Drift Speed", Range(0.0, 0.2)) = 0.015

        [Header(Horizon Fog Dissolution)]
        _GroundColor ("Horizon Fog / Ground Color", Color) = (0.74, 0.84, 0.94, 1.0)
        _HorizonFogHeight ("Horizon Mist Height", Range(0.02, 0.55)) = 0.18
        _HorizonFogStrength ("Horizon Fog Blend", Range(0.0, 1.0)) = 0.92
        _HorizonFogCurve ("Horizon Fog Falloff Curve", Range(0.5, 5.0)) = 2.1
        _UseUnityFogColor ("Blend With RenderSettings Fog", Range(0.0, 1.0)) = 0.85

        [Header(Weather Overcast Integration)]
        _OvercastTint ("Overcast Cloud Tint", Color) = (0.48, 0.54, 0.62, 1.0)
        _OvercastAmount ("Manual Overcast Amount", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "AnimeSkyboxPass"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Global uniforms driven live by NightSkyAndHorizonController (safe defaults when unset)
            float4 _AnimeSunDir;       // xyz = direction TO sun, w = 1 when driven by controller
            float4 _AnimeMoonDir;      // xyz = direction TO moon, w = 1 when driven by controller
            float4 _AnimeSkyWeights;   // x = day, y = sunset/dawn, z = night, w = 1 when driven
            float4 _AnimeSkyParams;    // x = moonPhase (0..1), y = weatherClear (0..1), z = moonVisibility (0..1), w = 1 when driven

            CBUFFER_START(UnityPerMaterial)
                half4 _DayZenithColor;
                half4 _DayMidColor;
                half4 _DayHorizonColor;

                half4 _SunsetZenithColor;
                half4 _SunsetMidColor;
                half4 _SunsetHorizonColor;
                half4 _SunsetSunSideGlow;
                half  _SunsetGlowStrength;

                half4 _NightZenithColor;
                half4 _NightMidColor;
                half4 _NightHorizonColor;

                half  _MidBandHeight;
                half  _ZenithCurve;

                half4 _SunColor;
                half4 _SunHaloColor;
                float _SunRadius;
                float _SunSoftness;
                half  _SunHaloIntensity;
                half  _SunHaloPower;
                half  _SunCoreIntensity;

                half4 _MoonBrightColor;
                half4 _MoonCraterColor;
                half4 _MoonEarthshineColor;
                half4 _MoonHaloColor;
                float _MoonRadius;
                float _MoonSoftness;
                float _MoonPhase;
                float _MoonPhaseSoftness;
                half  _MoonBrightness;
                half  _MoonHaloIntensity;
                half  _MoonHaloPower;
                half  _MoonCraterStrength;
                float4 _MoonFallbackDir;

                half  _StarIntensity;
                float _StarDensity;
                float _StarTwinkleSpeed;
                float _StarThreshold;
                float _StarHorizonFade;

                half4 _MilkyWayColorA;
                half4 _MilkyWayColorB;
                half  _MilkyWayIntensity;
                float _MilkyWayWidth;

                half  _CirrusStrength;
                float _CirrusScale;
                float _CirrusSpeed;

                half4 _GroundColor;
                float _HorizonFogHeight;
                half  _HorizonFogStrength;
                float _HorizonFogCurve;
                half  _UseUnityFogColor;

                half4 _OvercastTint;
                half  _OvercastAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // ============================================================
            // Procedural Hash & Noise Helpers (Seamless 3D & 2D)
            // ============================================================
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float ValueNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm2D(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                for (int i = 0; i < 4; i++)
                {
                    v += a * ValueNoise2D(p);
                    p = mul(rot, p) * 2.06 + float2(13.7, 29.3);
                    a *= 0.5;
                }
                return v;
            }

            // ============================================================
            // Seamless 3D Spherical Starfield Layer (No Pole Pinching)
            // ============================================================
            half3 EvaluateStarLayer(float3 dir, float density, float threshold, float timeSec, float sizeScale)
            {
                float3 p = dir * density;
                float3 cell = floor(p);
                float3 local = frac(p);

                half3 accum = half3(0.0, 0.0, 0.0);

                // Check 3x3x3 neighborhood? A single cell with margin gives ultra-crisp pinpoint stars at 1/27th cost!
                float3 rnd = Hash33(cell);
                if (rnd.x > threshold)
                {
                    float3 starPos = lerp(float3(0.20, 0.20, 0.20), float3(0.80, 0.80, 0.80), Hash33(cell + 17.3));
                    float3 diff = local - starPos;
                    float dist = length(diff);

                    float rarity = (rnd.x - threshold) / max(1.0 - threshold, 0.01);
                    float starSize = lerp(0.055, 0.175, rarity) * sizeScale;
                    float core = smoothstep(starSize, 0.0, dist);
                    core = core * core;

                    // Subtle anime twinkle
                    float twinklePhase = timeSec * (_StarTwinkleSpeed * lerp(0.65, 1.75, rnd.y)) + rnd.z * 6.2831853;
                    float twinkle = lerp(0.40, 1.25, sin(twinklePhase) * 0.5 + 0.5);

                    // Subtle anime pastel star colors (ice blue, warm gold, soft white-pink)
                    half3 tint = lerp(half3(0.76, 0.89, 1.0), half3(1.0, 0.93, 0.80), rnd.y);
                    tint = lerp(tint, half3(1.0, 0.86, 0.96), step(0.82, rnd.z) * 0.45);

                    // Extra crisp glow on brightest hero stars
                    float brightness = lerp(0.55, 2.2, pow(rarity, 1.4));
                    accum += tint * (core * twinkle * brightness);
                }

                return accum;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 dir = normalize(IN.dirWS);
                float elev = dir.y;
                float upMask = saturate(elev);

                // ============================================================
                // 1. Resolve Sun, Moon, Time Weights, Lunar Phase & Weather
                // ============================================================
                float3 sunDir = (_AnimeSunDir.w > 0.5)
                    ? normalize(_AnimeSunDir.xyz)
                    : normalize(_MainLightPosition.xyz + float3(0.0, 1e-4, 0.0));

                float3 moonDir = (_AnimeMoonDir.w > 0.5)
                    ? normalize(_AnimeMoonDir.xyz)
                    : normalize(_MoonFallbackDir.xyz + float3(0.0, 1e-4, 0.0));

                float dayW, sunsetW, nightW;
                if (_AnimeSkyWeights.w > 0.5)
                {
                    dayW = saturate(_AnimeSkyWeights.x);
                    sunsetW = saturate(_AnimeSkyWeights.y);
                    nightW = saturate(_AnimeSkyWeights.z);
                }
                else
                {
                    dayW = smoothstep(0.06, 0.34, sunDir.y);
                    nightW = smoothstep(0.03, -0.18, sunDir.y);
                    sunsetW = saturate(1.0 - dayW - nightW);
                }

                // Normalize weights cleanly
                float wSum = max(dayW + sunsetW + nightW, 0.001);
                dayW /= wSum;
                sunsetW /= wSum;
                nightW /= wSum;

                float moonPhase = (_AnimeSkyParams.w > 0.5) ? frac(_AnimeSkyParams.x) : frac(_MoonPhase);
                float weatherClear = (_AnimeSkyParams.w > 0.5) ? saturate(_AnimeSkyParams.y) : (1.0 - _OvercastAmount);
                float moonVis = (_AnimeSkyParams.w > 0.5) ? saturate(_AnimeSkyParams.z) : smoothstep(-0.04, 0.16, moonDir.y);

                // ============================================================
                // 2. Three-Band Anime Sky Gradient (Day / Sunset / Night)
                // ============================================================
                float midT = smoothstep(0.0, max(_MidBandHeight, 0.05), upMask);
                float zenT = pow(smoothstep(_MidBandHeight * 0.55, 1.0, upMask), _ZenithCurve);

                half3 daySky = lerp(_DayHorizonColor.rgb, _DayMidColor.rgb, midT);
                daySky = lerp(daySky, _DayZenithColor.rgb, zenT);

                half3 sunsetSky = lerp(_SunsetHorizonColor.rgb, _SunsetMidColor.rgb, midT);
                sunsetSky = lerp(sunsetSky, _SunsetZenithColor.rgb, zenT);

                half3 nightSky = lerp(_NightHorizonColor.rgb, _NightMidColor.rgb, midT);
                nightSky = lerp(nightSky, _NightZenithColor.rgb, zenT);

                half3 skyColor = daySky * dayW + sunsetSky * sunsetW + nightSky * nightW;

                // Makoto Shinkai directional sunset glow concentrated along Sun's azimuth
                float2 dirHoriz = normalize(dir.xz + float2(1e-5, 0.0));
                float2 sunHoriz = normalize(sunDir.xz + float2(1e-5, 0.0));
                float sunAzimuthAlign = saturate(dot(dirHoriz, sunHoriz) * 0.5 + 0.5);
                float horizonBand = exp(-max(elev, 0.0) * 4.8);
                skyColor += _SunsetSunSideGlow.rgb * (pow(sunAzimuthAlign, 3.0) * horizonBand * sunsetW * _SunsetGlowStrength * weatherClear);

                // Weather overcast desaturation (Rain / Storm / Fog)
                float overcastFactor = saturate(1.0 - weatherClear);
                half3 weatherFogTarget = lerp(_OvercastTint.rgb, _NightHorizonColor.rgb * 0.75, nightW);
                skyColor = lerp(skyColor, weatherFogTarget, overcastFactor * 0.68);

                // ============================================================
                // 3. Ethereal Milky Way & Twinkling 3D Starfield (Night)
                // ============================================================
                float starVisibility = saturate((nightW * 1.15 + sunsetW * 0.18) * weatherClear) * smoothstep(0.01, max(_StarHorizonFade, 0.04), elev);

                // Pre-compute Moon disc mask early so Moon's dark side occludes stars realistically!
                float3 worldUpRef = abs(moonDir.y) > 0.97 ? float3(1.0, 0.0, 0.0) : float3(0.0, 1.0, 0.0);
                float3 moonRight = normalize(cross(worldUpRef, moonDir));
                float3 moonUp = normalize(cross(moonDir, moonRight));

                float moonFacing = dot(dir, moonDir);
                float2 moonLocal = float2(dot(dir, moonRight), dot(dir, moonUp)) / max(_MoonRadius, 0.004);
                float moonR2 = dot(moonLocal, moonLocal);
                float moonHorizonClip = smoothstep(-0.02, 0.04, elev);
                float moonDiscMask = (moonFacing > 0.0)
                    ? smoothstep(1.0 + _MoonSoftness * 8.0, 1.0 - _MoonSoftness * 8.0, sqrt(moonR2)) * moonHorizonClip * moonVis
                    : 0.0;

                if (starVisibility > 0.005)
                {
                    // Slowly rotate sky dome slightly for subtle living cosmos
                    float3 starDir = dir;

                    // Tilted Anime Milky Way Galactic Band (orthonormal tangent coords = zero seams or striping)
                    float3 galacticNormal = normalize(float3(0.52, 0.44, -0.73));
                    float3 mwTangentA = normalize(cross(galacticNormal, float3(0.0, 1.0, 0.0)));
                    float3 mwTangentB = normalize(cross(galacticNormal, mwTangentA));

                    float galDist = abs(dot(starDir, galacticNormal));
                    float galBand = exp(-pow(galDist / max(_MilkyWayWidth, 0.05), 2.0));

                    float2 galUV = float2(dot(starDir, mwTangentA), dot(starDir, mwTangentB)) * 3.1;
                    float mwNoiseA = Fbm2D(galUV + float2(1.4, 3.7));
                    float mwNoiseB = Fbm2D(galUV * 2.35 - float2(2.8, 1.1));
                    float mwDustLane = smoothstep(0.30, 0.70, mwNoiseB);

                    half3 mwColor = lerp(_MilkyWayColorA.rgb, _MilkyWayColorB.rgb, mwNoiseA);
                    float mwMask = galBand * smoothstep(0.28, 0.82, mwNoiseA) * lerp(0.50, 1.0, mwDustLane);

                    // Hero stars + fine star dust (occluded by Moon's body!)
                    half3 starsHero = EvaluateStarLayer(starDir, _StarDensity * 0.56, _StarThreshold, _Time.y, 1.25);
                    half3 starsFine = EvaluateStarLayer(starDir + float3(0.37, 0.19, 0.53), _StarDensity * 1.18, lerp(_StarThreshold, 0.95, 0.22), _Time.y * 0.85, 0.80);
                    half3 starsMilky = EvaluateStarLayer(starDir + float3(0.71, 0.43, 0.11), _StarDensity * 1.65, 0.82, _Time.y * 0.7, 0.72) * (galBand * 0.95);

                    float starOcc = 1.0 - saturate(moonDiscMask * 1.2);
                    skyColor += (mwColor * (mwMask * _MilkyWayIntensity) + (starsHero + starsFine + starsMilky) * _StarIntensity) * (starVisibility * starOcc);
                }

                // ============================================================
                // 4. Stylized Anime Sun (Disc + Dual Atmospheric Corona)
                // ============================================================
                float sunHorizonVis = smoothstep(-0.06, 0.08, sunDir.y) * smoothstep(-0.02, 0.03, elev) * weatherClear;
                if (sunHorizonVis > 0.001)
                {
                    float sunDot = saturate(dot(dir, sunDir));
                    float sunAng = acos(clamp(dot(dir, sunDir), -1.0, 1.0));

                    float sunDisc = smoothstep(_SunRadius + _SunSoftness, _SunRadius - _SunSoftness, sunAng);
                    float sunInnerGlow = pow(sunDot, 160.0) * 1.2;
                    float sunOuterHalo = pow(sunDot, lerp(_SunHaloPower * 0.45, _SunHaloPower, dayW)) * _SunHaloIntensity;

                    half3 curSunCore = lerp(_SunHaloColor.rgb * 1.15, _SunColor.rgb, saturate(dayW + 0.35));
                    half3 curSunHalo = lerp(_SunsetSunSideGlow.rgb, _SunHaloColor.rgb, dayW);

                    skyColor += curSunHalo * (sunOuterHalo + sunInnerGlow * 0.65) * sunHorizonVis;
                    skyColor = lerp(skyColor, curSunCore * _SunCoreIntensity, saturate(sunDisc * sunHorizonVis));
                }

                // ============================================================
                // 5. True 3D-Lit Procedural Moon with Lunar Phases (Tròn / Khuyết)
                // ============================================================
                if (moonVis > 0.005 && moonHorizonClip > 0.001)
                {
                    // Phase illumination factor: 0 at New Moon (0.0), 1 at Full Moon (0.5)
                    float phaseAngle = moonPhase * 6.28318530718;
                    float moonIllumFactor = 0.5 - 0.5 * cos(phaseAngle);

                    // Soft ethereal moonlight halo scaling naturally with lunar phase
                    float moonDot = saturate(moonFacing);
                    float moonHalo = pow(moonDot, _MoonHaloPower) * _MoonHaloIntensity * lerp(0.18, 1.0, moonIllumFactor);
                    float moonWideGlow = pow(moonDot, 6.0) * 0.14 * lerp(0.15, 1.0, moonIllumFactor);
                    skyColor += _MoonHaloColor.rgb * (moonHalo + moonWideGlow) * moonVis * moonHorizonClip * weatherClear;

                    // Crisp 3D spherical Moon disc with lunar phase terminator & anime maria detail
                    if (moonDiscMask > 0.001)
                    {
                        float clampedR2 = min(moonR2, 0.9999);
                        float3 sphereN = float3(moonLocal.x, moonLocal.y, sqrt(max(0.0, 1.0 - clampedR2)));

                        // Phase light direction: 0 = backlit (New), 0.25 = right half (First Qtr), 0.5 = frontlit (Full), 0.75 = left half (Last Qtr)
                        float3 phaseLightDir = normalize(float3(sin(phaseAngle), 0.18 * sin(phaseAngle), -cos(phaseAngle)));
                        float NdotL = dot(sphereN, phaseLightDir);
                        float litMask = smoothstep(-_MoonPhaseSoftness, _MoonPhaseSoftness, NdotL);

                        // Gentle hand-painted lunar maria (subtle anime surface shading)
                        float maria = Fbm2D(moonLocal * 2.35 + float2(3.4, 1.9));
                        float mariaMask = smoothstep(0.38, 0.72, maria) * _MoonCraterStrength;
                        half3 litSurface = lerp(_MoonBrightColor.rgb, _MoonCraterColor.rgb, mariaMask) * _MoonBrightness;

                        // Subtle limb glow on lit edge
                        float limb = pow(1.0 - sphereN.z, 2.2) * 0.22;
                        litSurface += _MoonHaloColor.rgb * limb;

                        // Dark side of crescent moon blends gracefully with night sky + subtle earthshine
                        half3 darkSide = lerp(skyColor * 0.95, _MoonEarthshineColor.rgb, 0.22);
                        half3 finalMoon = lerp(darkSide, litSurface, litMask);

                        // During daytime or twilight, unlit side blends seamlessly into bright sky (just like real daytime crescent moon!)
                        float discBlend = lerp(moonDiscMask * (0.25 + 0.75 * litMask), moonDiscMask, nightW);
                        skyColor = lerp(skyColor, finalMoon, saturate(discBlend * weatherClear));
                    }
                }

                // ============================================================
                // 6. Subtle High-Altitude Anime Wispy Cirrus Clouds
                // ============================================================
                if (_CirrusStrength > 0.001 && elev > 0.01)
                {
                    // Project onto high sky plane cleanly
                    float2 cloudUV = (dir.xz / (elev + 0.22)) * _CirrusScale + float2(_Time.y * _CirrusSpeed, _Time.y * _CirrusSpeed * 0.4);
                    float c1 = Fbm2D(cloudUV);
                    float c2 = Fbm2D(cloudUV * 2.15 + float2(c1 * 1.4, -_Time.y * _CirrusSpeed * 0.7));
                    float wisp = smoothstep(0.48, 0.84, c1 * 0.62 + c2 * 0.48) * smoothstep(0.02, 0.22, elev) * smoothstep(0.95, 0.35, elev);

                    half3 cirrusDay = half3(0.98, 0.99, 1.0);
                    half3 cirrusSunset = lerp(half3(1.0, 0.66, 0.56), half3(1.0, 0.84, 0.52), sunAzimuthAlign);
                    half3 cirrusNight = half3(0.18, 0.26, 0.44);
                    half3 cirrusColor = cirrusDay * dayW + cirrusSunset * sunsetW + cirrusNight * nightW;

                    skyColor = lerp(skyColor, cirrusColor, wisp * _CirrusStrength * weatherClear);
                }

                // ============================================================
                // 7. Seamless Horizon Fog Dissolution (Chân trời hòa tan sương mù)
                // ============================================================
                half3 fogTarget = lerp(_GroundColor.rgb, unity_FogColor.rgb, _UseUnityFogColor);
                float horizonMist = pow(1.0 - smoothstep(-0.02, max(_HorizonFogHeight, 0.02), elev), _HorizonFogCurve);
                skyColor = lerp(skyColor, fogTarget, saturate(horizonMist * _HorizonFogStrength));

                // Smoothly fill below-horizon hemisphere with exact horizon fog color for clean water reflections
                float belowHorizon = smoothstep(0.01, -0.05, elev);
                skyColor = lerp(skyColor, fogTarget, belowHorizon);

                return half4(skyColor, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
