Shader "Custom/AnimeFoliageWindURP"
{
    Properties
    {
        [Header(Base Foliage Appearance)]
        _BaseMap ("Leaf / Grass Texture", 2D) = "white" {}
        _BaseColor ("Base Color (Seasonal Tint)", Color) = (0.32, 0.72, 0.24, 1.0)
        _TipColor ("Sunlit Tip / Top Color", Color) = (0.64, 0.90, 0.28, 1.0)
        _TipBlend ("Tip Gradient Strength", Range(0.0, 1.0)) = 0.55
        _ShadowColor ("Anime Cool Shadow Tint", Color) = (0.34, 0.50, 0.68, 1.0)
        _AlphaClip ("Enable Alpha Cutout (0 or 1)", Range(0.0, 1.0)) = 0.0
        _UseLumaAsAlpha ("Use Texture Brightness As Alpha Mask", Range(0.0, 1.0)) = 0.0
        _Cutoff ("Alpha Cutout Threshold", Range(0.05, 0.95)) = 0.42

        [Header(Anime Lighting and Translucency)]
        _CelThreshold ("Cel Shadow Threshold", Range(-0.5, 0.8)) = 0.02
        _CelSoftness ("Cel Terminator Softness", Range(0.02, 0.6)) = 0.26
        _CanopySmoothNormal ("Canopy Spherical Normal Smoothness", Range(0.0, 1.0)) = 0.88
        _TranslucencyColor ("Backlit Leaf Glow Color", Color) = (0.64, 0.98, 0.46, 1.0)
        _TranslucencyStrength ("Backlit Translucency", Range(0.0, 1.5)) = 0.42
        _RimColor ("Sunlit Rim Color", Color) = (0.94, 1.0, 0.74, 1.0)
        _RimStrength ("Rim Light Strength", Range(0.0, 1.2)) = 0.36
        _GustHighlight ("Wind Gust Sun Sheen", Range(0.0, 0.6)) = 0.16

        [Header(Wind Sway and Weather Gusts)]
        _AnchorMode ("Mode (0=Grass Root Y, 1=Tree Canopy, 2=UV.y)", Range(0, 2)) = 0
        _AnchorHeight ("Grass Bend Full Height (m)", Range(0.1, 3.0)) = 0.65
        _BendPower ("Root Stiffness Exponent", Range(0.5, 3.5)) = 1.65
        _WindStrength ("Base Wind Sway Amplitude", Range(0.0, 1.2)) = 0.18
        _WindSpeed ("Base Wind Sway Speed", Range(0.1, 5.0)) = 1.45
        _FlutterStrength ("Leaf Flutter Amplitude", Range(0.0, 0.5)) = 0.06
        _FlutterFreq ("Leaf Flutter Frequency", Range(1.0, 12.0)) = 4.2
        _GustScale ("Rolling Wind Gust Wave Scale", Range(0.02, 0.6)) = 0.11
        _GustBoost ("Extra Bend During Gusts", Range(0.0, 2.0)) = 0.75
        _WeatherWindResponse ("Weather Storm Multiplier Scale", Range(0.0, 2.0)) = 1.0

        [Header(Seasonal Snow and Rain Sheen)]
        _SnowReceiveScale ("Winter Snow Frost Scale", Range(0.0, 1.2)) = 0.55
        _RainWetScale ("Rain Gloss Scale", Range(0.0, 1.2)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        // ============================================================
        // Pass 1: Forward Lit (Double-sided, Instanced, Forward / Forward+)
        // ============================================================
        Pass
        {
            Name "AnimeFoliageForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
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

            // Unified Global Wind Bus pushed smoothly by SeasonWeatherManager
            float4 _GlobalWindDirection; // xyz = normalized wind dir, w = 1 when driven
            float4 _GlobalWindParams;    // x = strengthMult, y = speedMult, z = gustIntensity, w = accumulated smooth phase
            float  _GlobalSnowCoverage;
            float  _GlobalRainWetness;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TipColor;
                half   _TipBlend;
                half4  _ShadowColor;
                half   _AlphaClip;
                half   _UseLumaAsAlpha;
                half   _Cutoff;

                float  _CelThreshold;
                float  _CelSoftness;
                float  _CanopySmoothNormal;
                half4  _TranslucencyColor;
                half   _TranslucencyStrength;
                half4  _RimColor;
                half   _RimStrength;
                half   _GustHighlight;

                float  _AnchorMode;
                float  _AnchorHeight;
                float  _BendPower;
                float  _WindStrength;
                float  _WindSpeed;
                float  _FlutterStrength;
                float  _FlutterFreq;
                float  _GustScale;
                float  _GustBoost;
                float  _WeatherWindResponse;

                half   _SnowReceiveScale;
                half   _RainWetScale;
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
                float  tipWeight  : TEXCOORD3;
                float  gustAmount : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
                float3 canopyDir  : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            void EvaluateAnimeWind(float3 positionOS, float2 uv, inout float3 posWS, out float tipWeight, out float gustWave)
            {
                // Resolve global wind (with smooth fallback in Edit Mode when controller isn't running)
                float3 windDir = (_GlobalWindDirection.w > 0.5)
                    ? normalize(float3(_GlobalWindDirection.x, 0.0, _GlobalWindDirection.z) + float3(1e-4, 0.0, 0.0))
                    : normalize(float3(0.88, 0.0, 0.47));

                float weatherStr = (_GlobalWindDirection.w > 0.5)
                    ? lerp(1.0, max(_GlobalWindParams.x, 0.05), _WeatherWindResponse)
                    : 1.0;

                float gustIntensity = (_GlobalWindDirection.w > 0.5)
                    ? saturate(_GlobalWindParams.z)
                    : 0.35;

                float windPhase = (_GlobalWindDirection.w > 0.5)
                    ? _GlobalWindParams.w * _WindSpeed
                    : _Time.y * _WindSpeed;

                // Anchor mask so roots never float off the ground!
                if (_AnchorMode < 0.5)
                {
                    // Mode 0: Grass anchored strictly at object Y = 0
                    tipWeight = pow(saturate(positionOS.y / max(_AnchorHeight, 0.05)), _BendPower);
                }
                else if (_AnchorMode < 1.5)
                {
                    // Mode 1: Tree canopy (gentle full-crown sway + crisp per-leaf flutter)
                    tipWeight = lerp(0.45, 1.0, saturate(uv.y * 0.65 + 0.35));
                }
                else
                {
                    // Mode 2: UV.y root anchor (vines / trellis / ribbons)
                    tipWeight = pow(saturate(uv.y), _BendPower);
                }

                // Rolling world-space wind gust fronts sweeping across fields & forest!
                float windProj = dot(posWS.xz, windDir.xz);
                float crossProj = dot(posWS.xz, float2(-windDir.z, windDir.x));
                float gustA = sin(windProj * _GustScale - windPhase * 1.15 + sin(crossProj * _GustScale * 0.6) * 1.3) * 0.5 + 0.5;
                float gustB = sin(windProj * (_GustScale * 1.85) - windPhase * 1.72 + crossProj * 0.12) * 0.5 + 0.5;
                gustWave = saturate(gustA * 0.68 + gustB * 0.32);

                // Smooth primary sway along wind direction + subtle perpendicular drift
                float primaryWave = sin(windPhase * 1.6 + posWS.x * 0.45 + posWS.z * 0.38);
                float steadyLean = (0.35 + gustWave * (0.65 + _GustBoost * gustIntensity)) * saturate(weatherStr * 0.65);
                float totalBend = _WindStrength * weatherStr * (steadyLean + primaryWave * 0.45) * tipWeight;

                float3 perpDir = float3(-windDir.z, 0.0, windDir.x);
                float sideSway = cos(windPhase * 1.25 + posWS.x * 0.32 - posWS.z * 0.41) * (_WindStrength * weatherStr * 0.22) * tipWeight;

                // High-frequency organic leaf flutter (intensifies smoothly in Rain & Storm!)
                float flutterPhase = windPhase * _FlutterFreq + posWS.x * 2.7 + posWS.y * 2.1 + posWS.z * 2.3;
                float3 flutter = float3(
                    sin(flutterPhase),
                    cos(flutterPhase * 1.31) * 0.7,
                    cos(flutterPhase * 0.87)
                ) * (_FlutterStrength * lerp(1.0, weatherStr, 0.85) * tipWeight);

                // Slight downward arc when bending strongly (preserves blade length naturally!)
                float bendDrop = -abs(totalBend) * (_AnchorMode < 0.5 ? 0.28 : 0.12);

                posWS += windDir * totalBend + perpDir * sideSway + float3(0.0, bendDrop, 0.0) + flutter;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 pivotWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 rawNormWS = TransformObjectToWorldNormal(IN.normalOS);

                // Smooth 3D spherical canopy normal (gives clear sunlit top, juicy emerald midtone & cool teal underside!)
                float3 radialXZ = float3(posWS.x - pivotWS.x, 0.0, posWS.z - pivotWS.z);
                float radialDist = length(radialXZ);
                float3 radialDir = (radialDist > 0.01) ? (radialXZ / radialDist) : float3(0.0, 1.0, 0.0);
                float heightBoost = clamp(0.18 + rawNormWS.y * 0.45, -0.35, 0.85);
                float3 smoothCanopyNorm = normalize(radialDir * saturate(radialDist * 0.75 + 0.25) + float3(0.0, heightBoost, 0.0));

                float tipW, gustW;
                EvaluateAnimeWind(IN.positionOS.xyz, IN.uv, posWS, tipW, gustW);

                OUT.positionWS = posWS;
                OUT.normalWS = rawNormWS;
                OUT.canopyDir = smoothCanopyNorm;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.tipWeight = tipW;
                OUT.gustAmount = gustW;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alphaSample = lerp(texCol.a, min(texCol.a, texCol.r), _UseLumaAsAlpha);
                if (_AlphaClip > 0.5)
                {
                    clip(alphaSample - _Cutoff);
                }

                float3 cardNormWS = normalize(IN.normalWS);
                cardNormWS = IS_FRONT_VFACE(isFrontFace, cardNormWS, -cardNormWS);
                float3 normalWS;
                bool isTreeCanopy = (_AnchorMode > 0.5 && _AnchorMode < 1.5);
                if (isTreeCanopy)
                {
                    // Studio Ghibli / Genshin style smooth spherical canopy normal (zero blotchy card seams!)
                    float3 puffNorm = normalize(IN.canopyDir);
                    normalWS = normalize(lerp(cardNormWS, puffNorm, _CanopySmoothNormal));
                }
                else
                {
                    normalWS = normalize(lerp(cardNormWS, float3(0.0, 1.0, 0.0), 0.52));
                }

                float3 viewDirWS = normalize(_WorldSpaceCameraPos - IN.positionWS);

                // Clean fresh anime color gradient (smooth canopy crown gradient on trees, root->tip on grass)
                half3 texTint = lerp(texCol.rgb, half3(1.0, 1.0, 1.0), _UseLumaAsAlpha);
                float gradFactor = isTreeCanopy
                    ? saturate(normalWS.y * 0.65 + 0.20) * _TipBlend
                    : saturate(IN.tipWeight * _TipBlend);
                half3 albedo = texTint * lerp(_BaseColor.rgb, _TipColor.rgb, gradFactor);
                albedo *= (1.0 + IN.gustAmount * _GustHighlight * IN.tipWeight);

                // Light winter snow frosting on upper foliage surfaces
                float snowMask = 0.0;
                float snowAmount = saturate(_GlobalSnowCoverage * _SnowReceiveScale);
                if (snowAmount > 0.01)
                {
                    snowMask = smoothstep(0.35, 0.85, normalWS.y) * snowAmount * 0.72;
                    albedo = lerp(albedo, half3(0.95, 0.98, 1.0), snowMask);
                }

                // Rain wetness deepens foliage saturation slightly & adds specular sheen
                float rainWet = saturate(_GlobalRainWetness * _RainWetScale) * (1.0 - snowMask);
                albedo *= lerp(1.0, 0.86, rainWet);

                // Vibrant 3-tone Anime / Ghibli cel shading (lush emerald shadows + bright fresh sunlit crown!)
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDirWS = normalize(mainLight.direction);

                float NdotL = dot(normalWS, lightDirWS);
                // Subtle hand-painted Ghibli leaf-cluster modulation (smooth clumps, zero per-card speckle!)
                if (isTreeCanopy)
                {
                    float paintClump = sin(IN.positionWS.x * 1.8 + IN.positionWS.y * 1.4) * cos(IN.positionWS.z * 1.8 - IN.positionWS.y * 1.2);
                    NdotL += paintClump * 0.12;
                }

                // On dense leaf-card canopies, keep self-shadowing super gentle so adjacent cards never blotch!
                float softShadow = isTreeCanopy
                    ? lerp(0.84, 1.0, mainLight.shadowAttenuation)
                    : lerp(0.68, 1.0, mainLight.shadowAttenuation);

                float midBand = smoothstep(_CelThreshold - _CelSoftness, _CelThreshold + _CelSoftness, NdotL);
                float hiBand  = smoothstep(_CelThreshold + 0.30, _CelThreshold + 0.60, NdotL);

                half3 ambientSH = max(SampleSH(normalWS), half3(0.18, 0.24, 0.30));
                // Keep directional sunlight fresh & clean so morning warm sun doesn't turn spring greens muddy olive
                half lightLum = max(max(mainLight.color.r, mainLight.color.g), mainLight.color.b);
                half3 balancedSun = lerp(mainLight.color, half3(lightLum, lightLum, lightLum), 0.32);

                half3 shadowTint = lerp(_ShadowColor.rgb, half3(0.68, 0.82, 0.98), snowMask);
                half3 shadeCol = albedo * shadowTint * (0.58 + ambientSH * 0.34);
                half3 midCol   = albedo * (balancedSun * 0.78 + ambientSH * 0.26);
                half3 hiCol    = lerp(albedo, _TipColor.rgb, isTreeCanopy ? 0.62 : 0.45) * (balancedSun * 0.95 + ambientSH * 0.22);

                half3 finalColor = lerp(shadeCol, midCol, midBand);
                finalColor = lerp(finalColor, hiCol, hiBand * 0.76);
                finalColor *= softShadow;

                // Backlit leaf subsurface translucency (luminous fresh emerald glow when sun shines through leaves!)
                float backLight = pow(saturate(dot(viewDirWS, -lightDirWS + normalWS * 0.35)), 3.0);
                finalColor += _TranslucencyColor.rgb * balancedSun * (backLight * _TranslucencyStrength * (0.35 + 0.65 * mainLight.shadowAttenuation));

                // Sunlit anime rim + rain wet sheen
                float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 3.0) * saturate(NdotL * 0.5 + 0.5);
                finalColor += _RimColor.rgb * balancedSun * (rim * _RimStrength * midBand);

                if (rainWet > 0.05)
                {
                    float3 halfVec = normalize(lightDirWS + viewDirWS);
                    finalColor += mainLight.color * (pow(saturate(dot(normalWS, halfVec)), 48.0) * rainWet * 0.35 * midBand);
                }

                // Additional Point/Spot lights (Forward & Forward+)
                #if defined(_ADDITIONAL_LIGHTS)
                    float2 normalizedScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = normalizedScreenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        finalColor += albedo * addLight.color * (saturate(dot(normalWS, addLight.direction) * 0.5 + 0.5) * atten);
                    LIGHT_LOOP_END
                #endif

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 2: ShadowCaster WITH Synchronized Wind & Alpha Cutout!
        // ============================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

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

            float4 _GlobalWindDirection;
            float4 _GlobalWindParams;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TipColor;
                half   _TipBlend;
                half4  _ShadowColor;
                half   _AlphaClip;
                half   _UseLumaAsAlpha;
                half   _Cutoff;

                float  _CelThreshold;
                float  _CelSoftness;
                float  _CanopySmoothNormal;
                half4  _TranslucencyColor;
                half   _TranslucencyStrength;
                half4  _RimColor;
                half   _RimStrength;
                half   _GustHighlight;

                float  _AnchorMode;
                float  _AnchorHeight;
                float  _BendPower;
                float  _WindStrength;
                float  _WindSpeed;
                float  _FlutterStrength;
                float  _FlutterFreq;
                float  _GustScale;
                float  _GustBoost;
                float  _WeatherWindResponse;

                half   _SnowReceiveScale;
                half   _RainWetScale;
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
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 windDir = (_GlobalWindDirection.w > 0.5)
                    ? normalize(float3(_GlobalWindDirection.x, 0.0, _GlobalWindDirection.z) + float3(1e-4, 0.0, 0.0))
                    : normalize(float3(0.88, 0.0, 0.47));
                float weatherStr = (_GlobalWindDirection.w > 0.5) ? lerp(1.0, max(_GlobalWindParams.x, 0.05), _WeatherWindResponse) : 1.0;
                float gustIntensity = (_GlobalWindDirection.w > 0.5) ? saturate(_GlobalWindParams.z) : 0.35;
                float windPhase = (_GlobalWindDirection.w > 0.5) ? _GlobalWindParams.w * _WindSpeed : _Time.y * _WindSpeed;

                float tipWeight = (_AnchorMode < 0.5)
                    ? pow(saturate(IN.positionOS.y / max(_AnchorHeight, 0.05)), _BendPower)
                    : ((_AnchorMode < 1.5) ? lerp(0.45, 1.0, saturate(IN.uv.y * 0.65 + 0.35)) : pow(saturate(IN.uv.y), _BendPower));

                float windProj = dot(posWS.xz, windDir.xz);
                float gustA = sin(windProj * _GustScale - windPhase * 1.15) * 0.5 + 0.5;
                float primaryWave = sin(windPhase * 1.6 + posWS.x * 0.45 + posWS.z * 0.38);
                float totalBend = _WindStrength * weatherStr * ((0.35 + gustA * (0.65 + _GustBoost * gustIntensity)) * saturate(weatherStr * 0.65) + primaryWave * 0.45) * tipWeight;
                posWS += windDir * totalBend;

                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionCS = posCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                {
                    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                    half alpha = lerp(t.a, min(t.a, t.r), _UseLumaAsAlpha);
                    clip(alpha - _Cutoff);
                }
                return 0;
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 3: DepthOnly (With Alpha Cutout)
        // ============================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TipColor;
                half   _TipBlend;
                half4  _ShadowColor;
                half   _AlphaClip;
                half   _UseLumaAsAlpha;
                half   _Cutoff;
                float  _CelThreshold;
                float  _CelSoftness;
                float  _CanopySmoothNormal;
                half4  _TranslucencyColor;
                half   _TranslucencyStrength;
                half4  _RimColor;
                half   _RimStrength;
                half   _GustHighlight;
                float  _AnchorMode;
                float  _AnchorHeight;
                float  _BendPower;
                float  _WindStrength;
                float  _WindSpeed;
                float  _FlutterStrength;
                float  _FlutterFreq;
                float  _GustScale;
                float  _GustBoost;
                float  _WeatherWindResponse;
                half   _SnowReceiveScale;
                half   _RainWetScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthOnlyVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthOnlyFragment(Varyings IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                {
                    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                    clip(lerp(t.a, min(t.a, t.r), _UseLumaAsAlpha) - _Cutoff);
                }
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
