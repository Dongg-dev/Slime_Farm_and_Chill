Shader "Custom/ForestTerrainSnowURP"
{
    Properties
    {
        [HideInInspector] [ToggleUI] _EnableHeightBlend("EnableHeightBlend", Float) = 0.0
        _HeightTransition("Height Transition", Range(0, 1.0)) = 0.0
        [HideInInspector] [PerRendererData] _NumLayersCount ("Total Layer Count", Float) = 1.0

        // Standard Unity Terrain Engine properties
        [HideInInspector] _Control("Control (RGBA)", 2D) = "red" {}
        [HideInInspector] _Splat3("Layer 3 (A)", 2D) = "grey" {}
        [HideInInspector] _Splat2("Layer 2 (B)", 2D) = "grey" {}
        [HideInInspector] _Splat1("Layer 1 (G)", 2D) = "grey" {}
        [HideInInspector] _Splat0("Layer 0 (R)", 2D) = "grey" {}
        [HideInInspector] _Normal3("Normal 3 (A)", 2D) = "bump" {}
        [HideInInspector] _Normal2("Normal 2 (B)", 2D) = "bump" {}
        [HideInInspector] _Normal1("Normal 1 (G)", 2D) = "bump" {}
        [HideInInspector] _Normal0("Normal 0 (R)", 2D) = "bump" {}
        [HideInInspector] _Mask3("Mask 3 (A)", 2D) = "grey" {}
        [HideInInspector] _Mask2("Mask 2 (B)", 2D) = "grey" {}
        [HideInInspector] _Mask1("Mask 1 (G)", 2D) = "grey" {}
        [HideInInspector] _Mask0("Mask 0 (R)", 2D) = "grey" {}
        [HideInInspector][Gamma] _Metallic0("Metallic 0", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic1("Metallic 1", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic2("Metallic 2", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic3("Metallic 3", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness0("Smoothness 0", Range(0.0, 1.0)) = 0.2
        [HideInInspector] _Smoothness1("Smoothness 1", Range(0.0, 1.0)) = 0.2
        [HideInInspector] _Smoothness2("Smoothness 2", Range(0.0, 1.0)) = 0.2
        [HideInInspector] _Smoothness3("Smoothness 3", Range(0.0, 1.0)) = 0.2
        [HideInInspector] _MainTex("BaseMap (RGB)", 2D) = "grey" {}
        [HideInInspector] _BaseColor("Main Color", Color) = (1,1,1,1)
        [HideInInspector] _TerrainHolesTexture("Holes Map (RGB)", 2D) = "white" {}
        [ToggleUI] _EnableInstancedPerPixelNormal("Enable Instanced per-pixel normal", Float) = 1.0

        [Header(Winter Snow Accumulation)]
        _SnowColor ("Snow Lit Color", Color) = (0.97, 0.99, 1.0, 1.0)
        _SnowShadowBoost ("Snow Ambient Cool Tint", Color) = (0.14, 0.20, 0.30, 1.0)
        _SnowSmoothness ("Snow Smoothness", Range(0.0, 1.0)) = 0.34
        _SnowReceiveScale ("Snow Accumulation Scale", Range(0.0, 1.5)) = 1.08
        _LocalSnowOverride ("Manual Local Snow Override", Range(0.0, 1.0)) = 0.0
        _SnowSlopeThreshold ("Snow Up-Facing Threshold", Range(0.0, 0.95)) = 0.56
        _SnowEdgeSoftness ("Snow Edge Softness", Range(0.02, 0.45)) = 0.16
        _SnowNoiseScale ("Snow Drift Noise Scale", Range(0.02, 1.0)) = 0.12
        _SnowNoiseStrength ("Snow Drift Variation", Range(0.0, 0.6)) = 0.24
        _PathSnowReduction ("Path Trail Snow Reduction", Range(0.0, 0.7)) = 0.26
        _SnowSparkleIntensity ("Snow Crystal Glint Intensity", Range(0.0, 6.0)) = 2.0
        _SnowSparkleColor ("Snow Crystal Glint Color", Color) = (0.88, 0.96, 1.0, 1.0)
        _SnowSparkleDensity ("Snow Crystal Density", Range(8.0, 60.0)) = 26.0
    }

    HLSLINCLUDE
    #pragma multi_compile_fragment __ _ALPHATEST_ON
    ENDHLSL

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry-100"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "False"
            "TerrainCompatible" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex SplatmapVert
            #pragma fragment SnowSplatmapFragment

            #define _METALLICSPECGLOSSMAP 1
            #define _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A 1

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap

            #pragma shader_feature_local_fragment _TERRAIN_BLEND_HEIGHT
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature_local _TERRAIN_INSTANCED_PERPIXEL_NORMAL

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"

            // Global snow coverage synced from SeasonalVisualController
            float _GlobalSnowCoverage;
            float _GlobalSnowSparkleBoost;

            // Global rain wetness & intensity synced from SeasonWeatherManager
            float _GlobalRainWetness;
            float _GlobalRainIntensity;

            // Per-material snow tuning (declared outside TerrainLitInput's UnityPerMaterial CBUFFER)
            half4 _SnowColor;
            half4 _SnowShadowBoost;
            half  _SnowSmoothness;
            half  _SnowReceiveScale;
            half  _LocalSnowOverride;
            float _SnowSlopeThreshold;
            float _SnowEdgeSoftness;
            float _SnowNoiseScale;
            float _SnowNoiseStrength;
            half  _PathSnowReduction;
            half  _SnowSparkleIntensity;
            half4 _SnowSparkleColor;
            float _SnowSparkleDensity;

            float TerrainHash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 TerrainHash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float TerrainNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float a = TerrainHash21(i);
                float b = TerrainHash21(i + float2(1.0, 0.0));
                float c = TerrainHash21(i + float2(0.0, 1.0));
                float d = TerrainHash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float TerrainFbm2D(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                for (int i = 0; i < 3; i++)
                {
                    v += a * TerrainNoise2D(p);
                    p = mul(rot, p) * 2.04 + float2(11.3, 27.9);
                    a *= 0.5;
                }
                return v;
            }

            float ComputeTerrainSnowSparkle(float3 posWS, float3 normalWS, float3 viewDirWS, float3 lightDirWS)
            {
                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float3 p = posWS * _SnowSparkleDensity;
                float3 cell = floor(p);
                float3 local = frac(p);
                float3 r = TerrainHash33(cell);
                if (r.x <= 0.80) return 0.0;

                float3 grainPos = lerp(float3(0.24, 0.24, 0.24), float3(0.76, 0.76, 0.76), TerrainHash33(cell + 7.13));
                float d = length(local - grainPos);
                float speck = smoothstep(0.21, 0.0, d);
                speck = speck * speck;

                float3 jitterN = normalize(normalWS + (r * 2.0 - 1.0) * 0.70 + viewDirWS * 0.10);
                float flash = pow(saturate(dot(jitterN, halfVec)), 15.0);
                return speck * flash;
            }

            float3 ComputeTerrainRainRipples(float2 xz, float timeSec)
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
                        float2 rnd = float2(TerrainHash21(id), TerrainHash21(id + float2(17.3, 41.9)));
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

            void SnowSplatmapFragment(
                Varyings IN,
                out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
            #ifdef _ALPHATEST_ON
                ClipHoles(IN.uvMainAndLM.xy);
            #endif

                half3 normalTS = half3(0.0h, 0.0h, 1.0h);
                half4 hasMask = half4(_LayerHasMask0, _LayerHasMask1, _LayerHasMask2, _LayerHasMask3);
                half4 masks[4];
                ComputeMasks(masks, hasMask, IN.uvSplat01, IN.uvSplat23);

                float2 splatUV = (IN.uvMainAndLM.xy * (_Control_TexelSize.zw - 1.0f) + 0.5f) * _Control_TexelSize.xy;
                half4 splatControl = SAMPLE_TEXTURE2D(_Control, sampler_Control, splatUV);
                half alpha = dot(splatControl, 1.0h);

            #ifdef _TERRAIN_BLEND_HEIGHT
                if (_NumLayersCount <= 4)
                    HeightBasedSplatModify(splatControl, masks);
            #endif

                half weight;
                half4 mixedDiffuse;
                half4 defaultSmoothness;
                SplatmapMix(IN.uvMainAndLM, IN.uvSplat01, IN.uvSplat23, splatControl, weight, mixedDiffuse, defaultSmoothness, normalTS);
                half3 albedo = mixedDiffuse.rgb;

                half4 defaultMetallic = half4(_Metallic0, _Metallic1, _Metallic2, _Metallic3);
                half4 defaultOcclusion = half4(_MaskMapRemapScale0.g, _MaskMapRemapScale1.g, _MaskMapRemapScale2.g, _MaskMapRemapScale3.g) +
                                         half4(_MaskMapRemapOffset0.g, _MaskMapRemapOffset1.g, _MaskMapRemapOffset2.g, _MaskMapRemapOffset3.g);

                half4 maskSmoothness = half4(masks[0].a, masks[1].a, masks[2].a, masks[3].a);
                defaultSmoothness = lerp(defaultSmoothness, maskSmoothness, hasMask);
                half smoothness = dot(splatControl, defaultSmoothness);

                half4 maskMetallic = half4(masks[0].r, masks[1].r, masks[2].r, masks[3].r);
                defaultMetallic = lerp(defaultMetallic, maskMetallic, hasMask);
                half metallic = dot(splatControl, defaultMetallic);

                half4 maskOcclusion = half4(masks[0].g, masks[1].g, masks[2].g, masks[3].g);
                defaultOcclusion = lerp(defaultOcclusion, maskOcclusion, hasMask);
                half occlusion = dot(splatControl, defaultOcclusion);

                InputData inputData;
                InitializeInputData(IN, normalTS, inputData);
                SetupTerrainDebugTextureData(inputData, IN.uvMainAndLM.xy);

            #if defined(_DBUFFER)
                half3 specular = half3(0.0h, 0.0h, 0.0h);
                ApplyDecal(IN.clipPos, albedo, specular, inputData.normalWS, metallic, occlusion, smoothness);
            #endif

                InitializeBakedGIData(IN, inputData);

                // ============================================================
                // Automatic Winter Snow Accumulation on Forest Terrain!
                // ============================================================
                float snowAmount = saturate(_GlobalSnowCoverage * _SnowReceiveScale + _LocalSnowOverride);
                float snowMask = 0.0;
                half3 snowEmission = half3(0.0h, 0.0h, 0.0h);

                if (snowAmount > 0.005)
                {
                    float driftNoise = TerrainFbm2D(inputData.positionWS.xz * _SnowNoiseScale) * 2.0 - 1.0;
                    float upDot = inputData.normalWS.y;

                    // Slightly lighter snow on dirt path (layer 1 / G channel) so forest paths stay charmingly readable
                    float pathFactor = splatControl.g * _PathSnowReduction;
                    float localSnow = saturate(snowAmount - pathFactor);

                    float effThreshold = lerp(1.02, _SnowSlopeThreshold, localSnow);
                    snowMask = smoothstep(effThreshold - _SnowEdgeSoftness, effThreshold + _SnowEdgeSoftness, upDot + driftNoise * _SnowNoiseStrength);
                    snowMask *= saturate(localSnow * 1.4);

                    if (snowMask > 0.001)
                    {
                        float fineDrift = TerrainFbm2D(inputData.positionWS.xz * (_SnowNoiseScale * 2.8));
                        half3 snowAlbedo = lerp(_SnowColor.rgb * 0.94, _SnowColor.rgb, fineDrift);

                        albedo = lerp(albedo, snowAlbedo, snowMask);
                        smoothness = lerp(smoothness, _SnowSmoothness, snowMask);
                        metallic = lerp(metallic, 0.0h, snowMask);

                        // Cool anime winter ambient fill + pinpoint diamond snow crystal glints
                        Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                        float camDist = length(_WorldSpaceCameraPos - inputData.positionWS);
                        float sparkleFade = 1.0 - smoothstep(22.0, 52.0, camDist);
                        float sparkle = ComputeTerrainSnowSparkle(inputData.positionWS, inputData.normalWS, inputData.viewDirectionWS, normalize(mainLight.direction));
                        float sunVis = saturate(mainLight.direction.y * 4.0) * mainLight.shadowAttenuation;

                        snowEmission = _SnowShadowBoost.rgb * (snowMask * 0.35)
                            + _SnowSparkleColor.rgb * mainLight.color * (sparkle * _SnowSparkleIntensity * (1.0 + _GlobalSnowSparkleBoost) * snowMask * sparkleFade * sunVis);
                    }
                }

                // ============================================================
                // Rain Wetness, Reflective Forest Puddles & Rain Ripples
                // ============================================================
                float rainWet = saturate(_GlobalRainWetness) * (1.0 - snowMask) * smoothstep(0.25, 0.78, inputData.normalWS.y);
                if (rainWet > 0.005)
                {
                    albedo *= lerp(1.0, 0.62, rainWet);
                    smoothness = lerp(smoothness, 0.80, rainWet);

                    float flatMask = smoothstep(0.84, 0.95, inputData.normalWS.y);
                    float puddleNoise = TerrainFbm2D(inputData.positionWS.xz * 0.13 + float2(7.1, 3.4));
                    // Forest dirt paths collect slightly more puddles!
                    float puddleBias = splatControl.g * 0.12;
                    float puddleThresh = lerp(0.82, 0.48, rainWet) - puddleBias;
                    float puddleMask = smoothstep(puddleThresh, puddleThresh + 0.10, puddleNoise) * flatMask * saturate(rainWet * 1.3);

                    if (puddleMask > 0.01)
                    {
                        albedo *= lerp(1.0, 0.72, puddleMask);
                        smoothness = lerp(smoothness, 0.96, puddleMask);
                        inputData.normalWS = normalize(lerp(inputData.normalWS, half3(0.0h, 1.0h, 0.0h), puddleMask));

                        float camDist = length(_WorldSpaceCameraPos - inputData.positionWS);
                        float rainDistFade = (1.0 - smoothstep(16.0, 48.0, camDist)) * saturate(_GlobalRainIntensity);
                        if (rainDistFade > 0.01)
                        {
                            float3 rData = ComputeTerrainRainRipples(inputData.positionWS.xz, _Time.y);
                            float2 rN = rData.xy * (0.32 * puddleMask * rainDistFade);
                            inputData.normalWS = normalize(half3(inputData.normalWS.x + rN.x, inputData.normalWS.y, inputData.normalWS.z + rN.y));
                            snowEmission += half3(0.32, 0.38, 0.48) * (rData.z * puddleMask * rainDistFade * 0.42);
                        }
                    }
                }

                half4 color = UniversalFragmentPBR(inputData, albedo, metallic, half3(0.0h, 0.0h, 0.0h), smoothness, occlusion, snowEmission, alpha);
                SplatmapFinalColor(color, inputData.fogCoord);

                outColor = half4(color.rgb, 1.0h);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalOnlyVertex
            #pragma fragment DepthNormalOnlyFragment
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    Dependency "AddPassShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"
    Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
