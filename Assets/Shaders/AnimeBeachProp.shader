Shader "Custom/AnimeBeachPropURP"
{
    Properties
    {
        [Header(Anime Cel Colors)]
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Lit Base Color", Color) = (0.30, 0.78, 0.36, 1.0)
        _TopColor ("Top Cap / Sunlit Tip Color", Color) = (0.58, 0.90, 0.32, 1.0)
        _TopBlend ("Top Cap Blend Strength", Range(0.0, 1.0)) = 0.0
        _TopThreshold ("Top Cap Slope Threshold", Range(0.0, 0.95)) = 0.45
        _ShadowColor ("Anime Shadow Tint (Cool Pastel)", Color) = (0.42, 0.54, 0.78, 1.0)
        _CelThreshold ("Cel Shadow Threshold", Range(-0.5, 0.8)) = 0.16
        _CelSoftness ("Cel Terminator Softness", Range(0.01, 0.5)) = 0.10

        [Header(Stylized Rim and Painterly Detail)]
        _RimColor ("Sunlit Anime Rim Color", Color) = (1.0, 0.96, 0.76, 1.0)
        _RimStrength ("Rim Light Strength", Range(0.0, 1.5)) = 0.42
        _RimPower ("Rim Tightness", Range(1.0, 8.0)) = 3.2
        _DetailScale ("Painterly Detail Scale", Range(0.1, 8.0)) = 1.4
        _DetailStrength ("Painterly Brush Variation", Range(0.0, 0.35)) = 0.10
        _SpecStrength ("Stylized Specular Accent", Range(0.0, 1.0)) = 0.14
        _SpecPower ("Specular Tightness", Range(8.0, 128.0)) = 32.0
        _EmissionColor ("Self Emission (Lanterns)", Color) = (0, 0, 0, 1)

        [Header(Ocean Breeze Wind Sway)]
        _WindStrength ("Wind Sway Amplitude", Range(0.0, 0.45)) = 0.0
        _WindSpeed ("Wind Sway Speed", Range(0.2, 5.0)) = 1.65

        [Header(Wet Waterline and Seasonal Integration)]
        _EnableWetBase ("Wet Darkened Waterline Base", Range(0.0, 1.0)) = 0.0
        _WaterLevel ("Water Surface World Y", Float) = -0.55
        _SnowReceiveScale ("Winter Snow Scale", Range(0.0, 1.3)) = 0.85
        _SnowSlopeThreshold ("Snow Slope Threshold", Range(0.1, 0.95)) = 0.48
        _RainWetScale ("Rain Wetness Scale", Range(0.0, 1.2)) = 0.90
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "AnimePropForward"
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

            float _GlobalSnowCoverage;
            float _GlobalRainWetness;
            float4 _GlobalWindDirection; // xyz = normalized wind dir, w = 1 when driven
            float4 _GlobalWindParams;    // x = strengthMult, y = speedMult, z = gustIntensity, w = accumulated smooth phase

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TopColor;
                half   _TopBlend;
                float  _TopThreshold;
                half4  _ShadowColor;
                float  _CelThreshold;
                float  _CelSoftness;

                half4  _RimColor;
                half   _RimStrength;
                float  _RimPower;
                float  _DetailScale;
                half   _DetailStrength;
                half   _SpecStrength;
                float  _SpecPower;
                half4  _EmissionColor;

                float  _WindStrength;
                float  _WindSpeed;

                half   _EnableWetBase;
                float  _WaterLevel;
                half   _SnowReceiveScale;
                float  _SnowSlopeThreshold;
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
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float PropHash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float PropNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(PropHash21(i), PropHash21(i + float2(1, 0)), u.x),
                    lerp(PropHash21(i + float2(0, 1)), PropHash21(i + float2(1, 1)), u.x),
                    u.y
                );
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);

                // Ocean breeze & storm wind sway for palm fronds (synced with unified Global Wind Bus!)
                if (_WindStrength > 0.0005)
                {
                    float3 windDir = (_GlobalWindDirection.w > 0.5)
                        ? normalize(float3(_GlobalWindDirection.x, 0.0, _GlobalWindDirection.z) + float3(1e-4, 0.0, 0.0))
                        : normalize(float3(0.88, 0.0, 0.47));
                    float weatherStr = (_GlobalWindDirection.w > 0.5) ? max(_GlobalWindParams.x, 0.05) : 1.0;
                    float gustInt = (_GlobalWindDirection.w > 0.5) ? saturate(_GlobalWindParams.z) : 0.35;
                    float windPhase = (_GlobalWindDirection.w > 0.5) ? _GlobalWindParams.w * _WindSpeed : _Time.y * _WindSpeed;

                    float tipWeight = saturate(IN.uv.y * IN.uv.y * 1.15);
                    float gustWave = sin(dot(posWS.xz, windDir.xz) * 0.09 - windPhase * 1.1) * 0.5 + 0.5;
                    float swayWave = sin(windPhase * 1.5 + posWS.x * 0.35 + posWS.z * 0.25);
                    float bend = _WindStrength * weatherStr * (0.26 + gustWave * (0.52 + gustInt * 0.62) + swayWave * 0.45) * tipWeight;
                    float flutter = cos(windPhase * 3.2 + posWS.x * 1.1 + posWS.z * 0.9) * (_WindStrength * weatherStr * 0.22) * tipWeight;

                    posWS += windDir * bend + float3(0.0, flutter - abs(bend) * 0.22, 0.0);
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

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(_WorldSpaceCameraPos - IN.positionWS);

                // 1. Base Albedo + Top Cap (Tropical Moss / Sunlit Leaf Tip) + Painterly Brush Variation
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                float brush = PropNoise2D(IN.positionWS.xz * _DetailScale + IN.positionWS.y * _DetailScale * 0.6);
                albedo *= lerp(1.0 - _DetailStrength, 1.0 + _DetailStrength, brush);

                if (_TopBlend > 0.005)
                {
                    float topN = (brush - 0.5) * 0.18;
                    float topMask = smoothstep(_TopThreshold - 0.12, _TopThreshold + 0.12, normalWS.y + topN) * _TopBlend;
                    albedo = lerp(albedo, _TopColor.rgb * lerp(0.92, 1.08, brush), topMask);
                }

                // 2. Wet darkened base near ocean waterline (pier pilings & coastal boulders)
                float wetMask = 0.0;
                if (_EnableWetBase > 0.5)
                {
                    float hAbove = IN.positionWS.y - _WaterLevel;
                    wetMask = 1.0 - smoothstep(-0.1, 0.58, hAbove + (brush - 0.5) * 0.14);
                    albedo *= lerp(1.0, 0.58, wetMask);
                }

                // 3. Winter Snow Cap on upward faces
                float snowAmount = saturate(_GlobalSnowCoverage * _SnowReceiveScale);
                float snowMask = 0.0;
                if (snowAmount > 0.005)
                {
                    float effThresh = lerp(1.02, _SnowSlopeThreshold, snowAmount);
                    snowMask = smoothstep(effThresh - 0.14, effThresh + 0.14, normalWS.y + (brush - 0.5) * 0.22)
                             * saturate(snowAmount * 1.35) * smoothstep(_WaterLevel + 0.1, _WaterLevel + 0.5, IN.positionWS.y);
                    albedo = lerp(albedo, half3(0.97, 0.99, 1.0), snowMask);
                }

                // 4. Rain Wetness gloss & darkening
                float rainWet = saturate(_GlobalRainWetness * _RainWetScale) * (1.0 - snowMask) * smoothstep(0.15, 0.70, normalWS.y);
                albedo *= lerp(1.0, 0.70, rainWet);

                // 5. Stylized 2-Step Anime Cel Shading
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDirWS = normalize(mainLight.direction);

                float NdotL = dot(normalWS, lightDirWS);
                float celBand = smoothstep(_CelThreshold - _CelSoftness, _CelThreshold + _CelSoftness, NdotL) * mainLight.shadowAttenuation;

                half3 ambientSH = max(SampleSH(normalWS), half3(0.10, 0.13, 0.22));
                half3 shadowTint = lerp(_ShadowColor.rgb, half3(0.64, 0.78, 0.96), snowMask);
                half3 litCol = albedo * (mainLight.color * 0.92 + ambientSH * 0.42);
                half3 shadeCol = albedo * shadowTint * max(ambientSH * 1.15, half3(0.24, 0.28, 0.40));

                half3 finalColor = lerp(shadeCol, litCol, celBand);

                // Stylized crisp anime rim light on sun-facing silhouette
                float NdotV = saturate(dot(normalWS, viewDirWS));
                float rimMask = pow(1.0 - NdotV, _RimPower) * saturate(NdotL * 0.65 + 0.45) * (0.35 + 0.65 * celBand);
                finalColor += _RimColor.rgb * mainLight.color * (rimMask * _RimStrength);

                // Stylized specular accent (boosted when wet from ocean spray or rain!)
                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float specPow = lerp(_SpecPower, 140.0, max(rainWet, wetMask));
                half specAmt = lerp(_SpecStrength, 0.55, max(rainWet, wetMask)) * celBand;
                finalColor += mainLight.color * (pow(saturate(dot(normalWS, halfVec)), specPow) * specAmt);

                // Additional Point/Spot lights (e.g., cozy warm Pier Lanterns at dusk & night!)
                #if defined(_ADDITIONAL_LIGHTS)
                    float2 normalizedScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = normalizedScreenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        half addCel = smoothstep(0.05, 0.45, dot(normalWS, addLight.direction));
                        finalColor += albedo * addLight.color * (addCel * atten);
                    LIGHT_LOOP_END
                #endif

                finalColor += _EmissionColor.rgb;
                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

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
            float4 _GlobalWindDirection;
            float4 _GlobalWindParams;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TopColor;
                half   _TopBlend;
                float  _TopThreshold;
                half4  _ShadowColor;
                float  _CelThreshold;
                float  _CelSoftness;
                half4  _RimColor;
                half   _RimStrength;
                float  _RimPower;
                float  _DetailScale;
                half   _DetailStrength;
                half   _SpecStrength;
                float  _SpecPower;
                half4  _EmissionColor;
                float  _WindStrength;
                float  _WindSpeed;
                half   _EnableWetBase;
                float  _WaterLevel;
                half   _SnowReceiveScale;
                float  _SnowSlopeThreshold;
                half   _RainWetScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                if (_WindStrength > 0.0005)
                {
                    float3 windDir = (_GlobalWindDirection.w > 0.5)
                        ? normalize(float3(_GlobalWindDirection.x, 0.0, _GlobalWindDirection.z) + float3(1e-4, 0.0, 0.0))
                        : normalize(float3(0.88, 0.0, 0.47));
                    float weatherStr = (_GlobalWindDirection.w > 0.5) ? max(_GlobalWindParams.x, 0.05) : 1.0;
                    float gustInt = (_GlobalWindDirection.w > 0.5) ? saturate(_GlobalWindParams.z) : 0.35;
                    float windPhase = (_GlobalWindDirection.w > 0.5) ? _GlobalWindParams.w * _WindSpeed : _Time.y * _WindSpeed;
                    float tipWeight = saturate(IN.uv.y * IN.uv.y * 1.15);
                    float gustWave = sin(dot(posWS.xz, windDir.xz) * 0.09 - windPhase * 1.1) * 0.5 + 0.5;
                    float swayWave = sin(windPhase * 1.5 + posWS.x * 0.35 + posWS.z * 0.25);
                    float bend = _WindStrength * weatherStr * (0.26 + gustWave * (0.52 + gustInt * 0.62) + swayWave * 0.45) * tipWeight;
                    float flutter = cos(windPhase * 3.2 + posWS.x * 1.1 + posWS.z * 0.9) * (_WindStrength * weatherStr * 0.22) * tipWeight;
                    posWS += windDir * bend + float3(0.0, flutter - abs(bend) * 0.22, 0.0);
                }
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
                return OUT;
            }
            half4 ShadowPassFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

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

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthOnlyVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformWorldToHClip(IN.positionOS.xyz);
                return OUT;
            }
            half4 DepthOnlyFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthNormalsVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformWorldToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }
            half4 DepthNormalsFragment(Varyings IN) : SV_Target { return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0); }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
