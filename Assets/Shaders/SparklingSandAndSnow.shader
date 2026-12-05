Shader "Custom/SparklingSandAndSnowURP"
{
    Properties
    {
        [Header(Base Surface)]
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.94, 0.84, 0.58, 1.0)
        _Smoothness ("Base Smoothness", Range(0.0, 1.0)) = 0.18
        _ShadowTint ("Stylized Shadow Tint", Color) = (0.58, 0.66, 0.82, 1.0)

        [Header(Sand Micro Ripples and Wet Shoreline)]
        _AnimeSandBlend ("Anime Stylized Sand Mode (0..1)", Range(0.0, 1.0)) = 0.0
        _SandWarmColor ("Anime Sand Warm Trough Color", Color) = (0.94, 0.79, 0.56, 1.0)
        _SandRippleStrength ("Sand Wind Ripple Strength", Range(0.0, 1.0)) = 0.0
        _SandRippleScale ("Sand Wind Ripple Scale", Range(0.2, 8.0)) = 1.8
        _EnableWetSand ("Enable Wet Shoreline Sand (0 or 1)", Range(0.0, 1.0)) = 0.0
        _WetSandLevel ("Water Surface World Y", Float) = -0.55
        _WetSandRange ("Wet Sand Height Range (m)", Range(0.05, 2.5)) = 0.55
        _WetSandColor ("Wet Sand Tint", Color) = (0.52, 0.44, 0.30, 1.0)
        _WetSandSmoothness ("Wet Sand Smoothness", Range(0.0, 1.0)) = 0.72

        [Header(Sunlit Micro Facet Sparkles)]
        _SparkleColor ("Sand Sparkle Color", Color) = (1.0, 0.96, 0.82, 1.0)
        _SparkleIntensity ("Sand Sparkle Intensity", Range(0.0, 6.0)) = 0.0
        _SparkleDensity ("Sparkle Grain Density", Range(4.0, 60.0)) = 22.0
        _SparkleSharpness ("Sparkle Glint Sharpness", Range(4.0, 64.0)) = 22.0
        _SparkleThreshold ("Sparkle Rarity Threshold", Range(0.3, 0.96)) = 0.74
        _SparkleFadeDistance ("Sparkle Fade Distance (m)", Range(10.0, 120.0)) = 55.0

        [Header(Automatic Winter Snow Accumulation)]
        _SnowColor ("Snow Lit Color", Color) = (0.97, 0.99, 1.0, 1.0)
        _SnowShadowTint ("Snow Cool Shadow Tint", Color) = (0.64, 0.78, 0.96, 1.0)
        _SnowRimColor ("Snow Soft Rim Glow", Color) = (0.85, 0.94, 1.0, 1.0)
        _SnowRimStrength ("Snow Rim Strength", Range(0.0, 1.0)) = 0.32
        _SnowSmoothness ("Snow Smoothness", Range(0.0, 1.0)) = 0.36
        _SnowReceiveScale ("Snow Accumulation Scale", Range(0.0, 1.5)) = 1.0
        _LocalSnowOverride ("Manual Local Snow Override", Range(0.0, 1.0)) = 0.0
        _SnowSlopeThreshold ("Snow Up-Facing Threshold", Range(-0.2, 0.95)) = 0.42
        _SnowEdgeSoftness ("Snow Edge Softness", Range(0.02, 0.45)) = 0.14
        _SnowNoiseScale ("Snow Drift Noise Scale", Range(0.05, 2.0)) = 0.28
        _SnowNoiseStrength ("Snow Drift Edge Variation", Range(0.0, 0.6)) = 0.22
        _SnowDisplacement ("Snow Plush Height Offset (m)", Range(0.0, 0.12)) = 0.0
        _SnowSparkleIntensity ("Snow Crystal Glint Intensity", Range(0.0, 6.0)) = 2.4
        _SnowSparkleColor ("Snow Crystal Glint Color", Color) = (0.86, 0.96, 1.0, 1.0)
        _SnowMinWorldY ("Min Snow World Y (Above Water)", Float) = -0.35
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        // ============================================================
        // Pass 1: Forward Lit (SRP Batcher + Forward / Forward+ + Fog)
        // ============================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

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

            // Global seasonal snow coverage driven by SeasonalVisualController (0 = no snow, 1 = full winter snow)
            float _GlobalSnowCoverage;
            float _GlobalSnowSparkleBoost;

            // Global rain wetness & active rainfall intensity pushed by SeasonWeatherManager
            float _GlobalRainWetness;
            float _GlobalRainIntensity;

            // Global indoor shelter volumes (keeps house floors & interiors 100% dry and snow-free while roofs still collect snow/rain!)
            float  _ShelterBoxCount;
            float4 _ShelterBoxMin[8];
            float4 _ShelterBoxMax[8];

            // Optional moon globals from NightSkyAndHorizonController for moonlit sand/snow sparkles
            float4 _WaterMoonDir;
            float4 _WaterMoonColor;
            float  _WaterMoonIntensity;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half   _Smoothness;
                half4  _ShadowTint;

                half   _AnimeSandBlend;
                half4  _SandWarmColor;
                half   _SandRippleStrength;
                float  _SandRippleScale;
                half   _EnableWetSand;
                float  _WetSandLevel;
                float  _WetSandRange;
                half4  _WetSandColor;
                half   _WetSandSmoothness;

                half4  _SparkleColor;
                half   _SparkleIntensity;
                float  _SparkleDensity;
                float  _SparkleSharpness;
                float  _SparkleThreshold;
                float  _SparkleFadeDistance;

                half4  _SnowColor;
                half4  _SnowShadowTint;
                half4  _SnowRimColor;
                half   _SnowRimStrength;
                half   _SnowSmoothness;
                half   _SnowReceiveScale;
                half   _LocalSnowOverride;
                float  _SnowSlopeThreshold;
                float  _SnowEdgeSoftness;
                float  _SnowNoiseScale;
                float  _SnowNoiseStrength;
                float  _SnowDisplacement;
                half   _SnowSparkleIntensity;
                half4  _SnowSparkleColor;
                float  _SnowMinWorldY;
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
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // ============================================================
            // Procedural Hash & Smooth Noise Helpers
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
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise2D(p);
                    p = mul(rot, p) * 2.04 + float2(11.3, 27.9);
                    a *= 0.5;
                }
                return v;
            }

            // View-dependent pinpoint micro-facet sparkle (round tiny diamond specks, never square cells!)
            float ComputeMicroSparkle(float3 posWS, float3 normalWS, float3 viewDirWS, float3 lightDirWS, float density, float threshold, float sharpness)
            {
                // Half-vector between light and camera: grains whose random micro-facet mirrors the light flash cleanly!
                float3 halfVec = normalize(lightDirWS + viewDirWS);

                // Layer 1: Ultra-fine crisp pinpoint sand grains / snow crystals
                float3 p1 = posWS * density;
                float3 cell1 = floor(p1);
                float3 local1 = frac(p1);
                float3 r1 = Hash33(cell1);
                float glint1 = 0.0;
                if (r1.x > threshold)
                {
                    float3 grainPos = lerp(float3(0.24, 0.24, 0.24), float3(0.76, 0.76, 0.76), Hash33(cell1 + 7.13));
                    float grainDist = length(local1 - grainPos);
                    float speck = smoothstep(0.21, 0.0, grainDist);
                    speck = speck * speck;

                    // Subtle shimmer phase shifts smoothly as the player moves the camera
                    float3 jitterN = normalize(normalWS + (r1 * 2.0 - 1.0) * 0.72 + viewDirWS * 0.12);
                    float flash = pow(saturate(dot(jitterN, halfVec)), sharpness);
                    float rarity = (r1.x - threshold) / max(1.0 - threshold, 0.01);
                    glint1 = speck * flash * lerp(0.65, 1.65, rarity);
                }

                // Layer 2: Slightly wider secondary pinpoint glints for parallax sparkle
                float3 p2 = posWS * (density * 0.62) + float3(19.7, 5.3, 31.1);
                float3 cell2 = floor(p2);
                float3 local2 = frac(p2);
                float3 r2 = Hash33(cell2);
                float glint2 = 0.0;
                if (r2.x > lerp(threshold, 0.96, 0.30))
                {
                    float3 grainPos2 = lerp(float3(0.24, 0.24, 0.24), float3(0.76, 0.76, 0.76), Hash33(cell2 + 13.7));
                    float grainDist2 = length(local2 - grainPos2);
                    float speck2 = smoothstep(0.18, 0.0, grainDist2);
                    speck2 = speck2 * speck2;

                    float3 jitterN2 = normalize(normalWS + (r2 * 2.0 - 1.0) * 0.65 - viewDirWS * 0.08);
                    float flash2 = pow(saturate(dot(jitterN2, halfVec)), sharpness * 0.80);
                    glint2 = speck2 * flash2 * 1.15;
                }

                return saturate(glint1 + glint2);
            }

            // Subtle wind-blown beach sand ripples
            float3 PerturbSandNormal(float3 posWS, float3 normalWS, float strength, float scale, float camDist)
            {
                float fade = 1.0 - smoothstep(20.0, 75.0, camDist);
                float eff = strength * fade;
                if (eff <= 0.001) return normalWS;

                float2 p = posWS.xz * scale;
                float warp = ValueNoise2D(p * 0.35) * 2.2;
                float eps = 0.12;
                float hC = sin(p.y * 3.1 + p.x * 0.55 + warp) * 0.5 + ValueNoise2D(p * 3.8) * 0.28;
                float hX = sin((p.y) * 3.1 + (p.x + eps) * 0.55 + warp) * 0.5 + ValueNoise2D((p + float2(eps, 0.0)) * 3.8) * 0.28;
                float hZ = sin((p.y + eps) * 3.1 + p.x * 0.55 + warp) * 0.5 + ValueNoise2D((p + float2(0.0, eps)) * 3.8) * 0.28;

                float3 rippleN = normalize(float3(-(hX - hC) / eps * eff * 0.32, 1.0, -(hZ - hC) / eps * eff * 0.32));
                return normalize(float3(normalWS.x + rippleN.x, normalWS.y * rippleN.y, normalWS.z + rippleN.z));
            }

            // Concentric raindrop ripples for wet ground & reflective puddles
            float3 ComputePuddleRainRipples(float2 xz, float timeSec)
            {
                float2 p = xz * 1.35;
                float2 cell = floor(p);
                float2 local = frac(p);

                float2 accumN = float2(0.0, 0.0);
                float ringMask = 0.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 id = cell + g;
                        float2 rnd = float2(Hash21(id), Hash21(id + float2(17.3, 41.9)));
                        float age = frac(timeSec * 1.45 + rnd.x * 2.17 + rnd.y * 1.31);
                        float2 center = g + lerp(float2(0.2, 0.2), float2(0.8, 0.8), rnd);
                        float2 diff = local - center;
                        float dist = length(diff);
                        float radius = age * 0.45;
                        float fade = (1.0 - age) * (1.0 - age) * smoothstep(0.0, 0.05, age);

                        float band = exp(-pow((dist - radius) * 20.0, 2.0)) * fade;
                        float wave = sin((dist - radius) * 44.0) * band;
                        accumN += (diff / max(dist, 0.001)) * wave;
                        ringMask += band * 0.45 + smoothstep(0.07, 0.0, dist) * smoothstep(0.14, 0.0, age) * 0.45;
                    }
                }
                return float3(accumN, saturate(ringMask));
            }

            // Returns 1.0 when exposed outdoors, 0.0 inside a roofed shelter interior (smooth 25cm feather at doorway)
            float EvaluateOutdoorExposure(float3 posWS)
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
                    float insideX = smoothstep(-0.18, 0.12, min(dLow.x, dHigh.x));
                    float insideZ = smoothstep(-0.18, 0.12, min(dLow.z, dHigh.z));
                    float insideY = smoothstep(-0.10, 0.15, min(dLow.y, dHigh.y));
                    float inShelter = insideX * insideZ * insideY;
                    exposure = min(exposure, 1.0 - inShelter);
                }
                return exposure;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);

                // Subtle plush snow pillow lift on upward-facing outdoor roof/rock vertices during Winter
                float outdoorMask = EvaluateOutdoorExposure(posWS);
                float snowAmount = saturate(_GlobalSnowCoverage * _SnowReceiveScale + _LocalSnowOverride) * outdoorMask;
                if (_SnowDisplacement > 0.0005 && snowAmount > 0.01 && posWS.y > _SnowMinWorldY)
                {
                    float upMask = smoothstep(_SnowSlopeThreshold, _SnowSlopeThreshold + 0.25, normWS.y);
                    posWS += normWS * (_SnowDisplacement * snowAmount * upMask);
                }

                OUT.positionWS = posWS;
                OUT.normalWS = normWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 geomNormalWS = normalize(IN.normalWS);
                float3 viewVec = _WorldSpaceCameraPos - IN.positionWS;
                float camDist = length(viewVec);
                float3 viewDirWS = viewVec / max(camDist, 1e-5);

                // ============================================================
                // 1. Base Albedo, Anime Sand Dunes, Ripples & Wet Shoreline
                // ============================================================
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = baseTex.rgb * _BaseColor.rgb;
                half smoothness = _Smoothness;

                // Soft painterly multi-tone anime beach sand (sweeping warm dune bands + creamy sunlit crests!)
                if (_AnimeSandBlend > 0.005)
                {
                    float duneWarp = Fbm2D(IN.positionWS.xz * 0.08 + float2(2.3, 6.1)) * 2.4;
                    float duneWave = sin(IN.positionWS.z * 0.42 + IN.positionWS.x * 0.14 + duneWarp) * 0.5 + 0.5;
                    float fineWave = sin(IN.positionWS.z * 2.4 + duneWarp * 1.4) * 0.5 + 0.5;
                    float softDune = saturate(duneWave * 0.72 + fineWave * 0.28);
                    half3 animeSandCol = lerp(_SandWarmColor.rgb, _BaseColor.rgb, smoothstep(0.18, 0.85, softDune));
                    albedo = lerp(albedo, baseTex.rgb * animeSandCol, _AnimeSandBlend);
                }

                float3 normalWS = (_SandRippleStrength > 0.001)
                    ? PerturbSandNormal(IN.positionWS, geomNormalWS, _SandRippleStrength, _SandRippleScale, camDist)
                    : geomNormalWS;

                float wetMask = 0.0;
                if (_EnableWetSand > 0.5)
                {
                    float heightAboveWater = IN.positionWS.y - _WetSandLevel;
                    float shoreNoise = (ValueNoise2D(IN.positionWS.xz * 0.42) - 0.5) * 0.18;
                    wetMask = 1.0 - smoothstep(-0.08, max(_WetSandRange, 0.05), heightAboveWater + shoreNoise);
                    // Clean warm caramelized wet tide-line in Anime Sand mode
                    half3 wetTarget = lerp(albedo * _WetSandColor.rgb * 1.45, _WetSandColor.rgb, _AnimeSandBlend * 0.75);
                    albedo = lerp(albedo, wetTarget, wetMask * 0.78);
                    smoothness = lerp(smoothness, _WetSandSmoothness, wetMask);
                }

                // ============================================================
                // 2. Automatic World-Up Winter Snow Accumulation Mask (Outdoor Only!)
                // ============================================================
                float outdoorMask = EvaluateOutdoorExposure(IN.positionWS);
                float snowAmount = saturate(_GlobalSnowCoverage * _SnowReceiveScale + _LocalSnowOverride) * outdoorMask;
                float snowMask = 0.0;

                if (snowAmount > 0.005)
                {
                    float snowNoise = Fbm2D(IN.positionWS.xz * _SnowNoiseScale) * 2.0 - 1.0;
                    float upDot = geomNormalWS.y;

                    // Threshold descends smoothly as winter snow deepens
                    float effThreshold = lerp(1.02, _SnowSlopeThreshold, snowAmount);
                    float rawSnow = smoothstep(effThreshold - _SnowEdgeSoftness, effThreshold + _SnowEdgeSoftness, upDot + snowNoise * _SnowNoiseStrength);

                    // Keep submerged underwater seabed snow-free
                    float aboveWaterFade = smoothstep(_SnowMinWorldY - 0.18, _SnowMinWorldY + 0.22, IN.positionWS.y);
                    snowMask = saturate(rawSnow * saturate(snowAmount * 1.35) * aboveWaterFade * (1.0 - wetMask * 0.85));

                    if (snowMask > 0.001)
                    {
                        // Soft subtle snowdrift micro-shading so snow blanket feels pillowy, not flat
                        float driftBump = Fbm2D(IN.positionWS.xz * (_SnowNoiseScale * 2.6));
                        half3 snowAlbedo = lerp(_SnowColor.rgb * 0.94, _SnowColor.rgb, driftBump);
                        albedo = lerp(albedo, snowAlbedo, snowMask);
                        smoothness = lerp(smoothness, _SnowSmoothness, snowMask);
                    }
                }

                // ============================================================
                // 2b. Rain Wetness Darkening, Reflective Puddles & Rain Ripples (Outdoor Only!)
                // ============================================================
                float rainWet = saturate(_GlobalRainWetness) * outdoorMask * (1.0 - snowMask) * smoothstep(0.12, 0.68, geomNormalWS.y);
                float puddleMask = 0.0;
                half puddleRippleFlash = 0.0;

                if (rainWet > 0.005)
                {
                    // Wet surfaces absorb more light (richer darker tone) and gain glossy sheen
                    albedo *= lerp(1.0, 0.64, rainWet);
                    smoothness = lerp(smoothness, 0.82, rainWet);

                    // Organic flat puddles form in low spots on horizontal ground, paths, bridges & flat stones
                    float flatMask = smoothstep(0.86, 0.96, geomNormalWS.y) * (1.0 - _EnableWetSand * 0.75);
                    if (flatMask > 0.01 && rainWet > 0.12)
                    {
                        float puddleNoise = Fbm2D(IN.positionWS.xz * 0.14 + float2(4.2, 9.7));
                        float puddleThresh = lerp(0.82, 0.48, rainWet);
                        puddleMask = smoothstep(puddleThresh, puddleThresh + 0.10, puddleNoise) * flatMask;

                        if (puddleMask > 0.01)
                        {
                            // Mirror-flat puddle water with subtle darkening
                            albedo *= lerp(1.0, 0.74, puddleMask);
                            smoothness = lerp(smoothness, 0.96, puddleMask);
                            normalWS = normalize(lerp(normalWS, float3(0.0, 1.0, 0.0), puddleMask));

                            // Concentric raindrop ripples dancing across every puddle while rain falls!
                            float rainDistFade = (1.0 - smoothstep(16.0, 48.0, camDist)) * saturate(_GlobalRainIntensity);
                            if (rainDistFade > 0.01)
                            {
                                float3 rData = ComputePuddleRainRipples(IN.positionWS.xz, _Time.y);
                                float2 rN = rData.xy * (0.34 * puddleMask * rainDistFade);
                                normalWS = normalize(float3(normalWS.x + rN.x, normalWS.y, normalWS.z + rN.y));
                                puddleRippleFlash = rData.z * puddleMask * rainDistFade;
                            }
                        }
                    }
                }

                // ============================================================
                // 3. Stylized URP Lighting (Main Light, Shadows, Additional Lights, SH)
                // ============================================================
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDirWS = normalize(mainLight.direction);

                float NdotL = saturate(dot(normalWS, lightDirWS));
                // In Anime Sand mode, soften into a clean stylized cel ramp with pastel lilac-blue shadows!
                float celNdotL = lerp(NdotL, smoothstep(0.06, 0.42, NdotL), _AnimeSandBlend * 0.65);
                float litFactor = celNdotL * mainLight.shadowAttenuation;

                // Cool periwinkle-blue shadows on snow & anime sand, clean stylized shadow tint on stone/roof
                half3 activeShadowTint = lerp(_ShadowTint.rgb, _SnowShadowTint.rgb, snowMask);
                half3 ambientSH = max(SampleSH(normalWS), half3(0.08, 0.10, 0.16));

                half3 directDiffuse = mainLight.color * litFactor;
                half3 indirectDiffuse = ambientSH * lerp(activeShadowTint, half3(1.0, 1.0, 1.0), 0.45 + 0.55 * litFactor);
                half3 finalColor = albedo * (directDiffuse + indirectDiffuse);

                // Broad specular sheen (glossy wet surfaces, puddles, wet sand or icy snow)
                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfVec));
                float specPow = lerp(18.0, 220.0, smoothness * smoothness);
                half specStrength = lerp(0.08, 0.72, smoothness) * mainLight.shadowAttenuation;
                finalColor += mainLight.color * (pow(NdotH, specPow) * specStrength * saturate(NdotL * 4.0));

                // Sky & environment reflection on wet roofs, stone, paths & mirror puddles!
                if (rainWet > 0.01 || wetMask > 0.05)
                {
                    float2 reflScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    float3 reflectDir = reflect(-viewDirWS, normalWS);
                    reflectDir.y = abs(reflectDir.y);

                    float NdotV = saturate(dot(normalWS, viewDirWS));
                    float fresnel = saturate(0.04 + 0.96 * pow(1.0 - NdotV, 4.0));
                    half perceptualRoughness = saturate(1.0 - smoothness);

                    half3 envRefl = GlossyEnvironmentReflection(reflectDir, IN.positionWS, perceptualRoughness, 1.0, reflScreenUV);
                    float reflWeight = saturate(max(rainWet * 0.42, wetMask * 0.35) * fresnel + puddleMask * lerp(0.32, 0.88, fresnel));
                    finalColor = lerp(finalColor, envRefl * 1.05, reflWeight);

                    // Crisp white-silver micro-ripple glints inside puddles
                    if (puddleRippleFlash > 0.01)
                    {
                        finalColor += (envRefl + half3(0.35, 0.42, 0.52)) * (puddleRippleFlash * 0.38);
                    }
                }

                // Soft pastel rim light on snowdrifts for dreamy anime look
                if (snowMask > 0.01 && _SnowRimStrength > 0.001)
                {
                    float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 3.2);
                    finalColor += _SnowRimColor.rgb * (rim * _SnowRimStrength * snowMask * (0.35 + 0.65 * litFactor));
                }

                // ============================================================
                // 4. Sunlit Sand Sparkles & Winter Snow Crystal Glints
                // ============================================================
                float sparkleDistFade = 1.0 - smoothstep(_SparkleFadeDistance * 0.45, max(_SparkleFadeDistance, 1.0), camDist);
                float activeSandSparkle = _SparkleIntensity * (1.0 - snowMask) * (1.0 - wetMask * 0.85);
                float activeSnowSparkle = _SnowSparkleIntensity * snowMask * (1.0 + _GlobalSnowSparkleBoost);

                if ((activeSandSparkle > 0.005 || activeSnowSparkle > 0.005) && sparkleDistFade > 0.005)
                {
                    float sunVis = saturate(lightDirWS.y * 4.0) * mainLight.shadowAttenuation;
                    float sparkleVal = ComputeMicroSparkle(
                        IN.positionWS, normalWS, viewDirWS, lightDirWS,
                        _SparkleDensity, _SparkleThreshold, _SparkleSharpness
                    );

                    half3 glintColor = lerp(_SparkleColor.rgb, _SnowSparkleColor.rgb, snowMask);
                    float glintIntensity = activeSandSparkle + activeSnowSparkle;
                    finalColor += glintColor * mainLight.color * (sparkleVal * glintIntensity * sparkleDistFade * sunVis);

                    // Subtle silver diamond glints under Moonlight at night!
                    if (_WaterMoonDir.w > 0.5 && _WaterMoonIntensity > 0.05)
                    {
                        float3 moonDir = normalize(_WaterMoonDir.xyz);
                        float moonSparkle = ComputeMicroSparkle(
                            IN.positionWS + float3(7.3, 0.0, 13.1), normalWS, viewDirWS, moonDir,
                            _SparkleDensity * 0.9, _SparkleThreshold, _SparkleSharpness * 0.85
                        );
                        finalColor += _WaterMoonColor.rgb * (moonSparkle * glintIntensity * 0.45 * _WaterMoonIntensity * sparkleDistFade);
                    }
                }

                // ============================================================
                // 5. Additional Point/Spot Lights (Forward & Forward+ Compatible)
                // ============================================================
                #if defined(_ADDITIONAL_LIGHTS)
                    float2 normalizedScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = normalizedScreenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        half addNdotL = saturate(dot(normalWS, addLight.direction));
                        finalColor += albedo * addLight.color * (addNdotL * atten);
                    LIGHT_LOOP_END
                #endif

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 2: ShadowCaster
        // ============================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 3: DepthOnly (Required for Water Depth Fade & Contact Foam!)
        // ============================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthOnlyFragment(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 4: DepthNormals (Required for URP SSAO)
        // ============================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 DepthNormalsFragment(Varyings IN) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
