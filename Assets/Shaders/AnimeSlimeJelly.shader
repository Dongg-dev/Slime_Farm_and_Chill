Shader "Custom/AnimeSlimeJellyURP"
{
    Properties
    {
        [Header(Base Translucent Jelly)]
        _BaseMap ("Base Texture (Optional)", 2D) = "white" {}
        _BaseColor ("Outer Jelly Tint", Color) = (0.16, 0.78, 1.0, 0.52)
        _CoreColor ("Inner Deep Color", Color) = (0.06, 0.42, 0.88, 1.0)
        _ShadowColor ("Anime Jelly Shadow Tint", Color) = (0.18, 0.44, 0.82, 1.0)
        _AlphaMin ("Center Transparency (Min Alpha)", Range(0.05, 1.0)) = 0.34
        _AlphaMax ("Edge Opacity (Fresnel Alpha)", Range(0.1, 1.0)) = 0.92
        _IsCoreLayer ("Opaque Inner Core Mode (0 or 1)", Range(0.0, 1.0)) = 0.0

        [Header(Fresnel Rim and Glossy Specular)]
        _FresnelColor ("Fresnel Rim Glow Color", Color) = (0.68, 0.96, 1.0, 1.0)
        _FresnelPower ("Fresnel Sharpness", Range(0.8, 8.0)) = 2.6
        _FresnelIntensity ("Fresnel Glow Intensity", Range(0.0, 3.0)) = 1.45
        _SpecColor ("Glossy Highlight Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _SpecSharpness ("Sharp Pill Specular Power", Range(8.0, 256.0)) = 84.0
        _SpecThreshold ("Anime Specular Crispness", Range(0.05, 0.95)) = 0.62
        _SpecStrength ("Glossy Highlight Strength", Range(0.0, 2.5)) = 1.35

        [Header(Subsurface Glow and Internal Caustics)]
        _SubsurfaceColor ("Backlit Subsurface Color", Color) = (0.35, 0.92, 1.0, 1.0)
        _SubsurfaceStrength ("Subsurface Glow Strength", Range(0.0, 2.0)) = 0.75
        _CausticStrength ("Internal Caustic Shimmer", Range(0.0, 1.0)) = 0.32
        _CausticScale ("Internal Caustic Scale", Range(1.0, 16.0)) = 5.5
        _EmissionColor ("Base Self Glow (HDR)", Color) = (0.04, 0.18, 0.28, 1.0)

        [Header(Soft Jelly Wobble and Jiggle)]
        _WobbleSpeed ("Idle Breath / Wobble Speed", Range(0.0, 10.0)) = 3.2
        _SquashAmount ("Idle Squash and Stretch", Range(0.0, 0.25)) = 0.075
        _RippleAmount ("Side Jelly Ripple", Range(0.0, 0.2)) = 0.045
        _RippleFreq ("Ripple Wave Frequency", Range(1.0, 12.0)) = 4.5
        _WobblePivotY ("Anchor Base Y (Object Space)", Range(-0.02, 1.0)) = 0.0
        _WobbleHeight ("Normalized Body Height", Range(0.005, 2.5)) = 0.015

        [Header(Runtime Dynamic Jiggle)]
        _JiggleVelocity ("Dynamic Tilt Velocity (XYZ)", Vector) = (0, 0, 0, 0)
        _ImpactAmount ("Dynamic Hit/Hop Jiggle", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        // ============================================================
        // Pass 1: Soft Translucent Jelly Forward Pass
        // ============================================================
        Pass
        {
            Name "AnimeSlimeJellyForward"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _CoreColor;
                half4  _ShadowColor;
                float  _AlphaMin;
                float  _AlphaMax;
                float  _IsCoreLayer;

                half4  _FresnelColor;
                float  _FresnelPower;
                float  _FresnelIntensity;
                half4  _SpecColor;
                float  _SpecSharpness;
                float  _SpecThreshold;
                float  _SpecStrength;

                half4  _SubsurfaceColor;
                float  _SubsurfaceStrength;
                float  _CausticStrength;
                float  _CausticScale;
                half4  _EmissionColor;

                float  _WobbleSpeed;
                float  _SquashAmount;
                float  _RippleAmount;
                float  _RippleFreq;
                float  _WobblePivotY;
                float  _WobbleHeight;

                float4 _JiggleVelocity;
                float  _ImpactAmount;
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
                float  heightMask : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // World-space synchronized jelly deformation so nested Slime shells wobble together cleanly!
            void ApplySlimeJellyWobble(inout float3 posWS, float3 pivotWS, out float heightMask)
            {
                float3 rel = posWS - pivotWS;
                // Normalize vertical height cleanly in world units (Slime height is ~0.9 - 1.4m in world space)
                float bodyH = max(_WobbleHeight, 0.25);
                heightMask = saturate((rel.y - _WobblePivotY) / bodyH);
                float softBase = smoothstep(0.0, 0.35, heightMask);

                // Per-slime phase offset from XZ origin so multiple slimes breathe asynchronously!
                float seed = pivotWS.x * 1.37 + pivotWS.z * 2.13;
                float t = _Time.y * _WobbleSpeed + seed;

                // Volume-preserving squash & stretch (when Y squishes down, XZ bulges out!)
                float impactBoost = _ImpactAmount * sin(_Time.y * 22.0 + seed) * 0.16;
                float breath = sin(t) * _SquashAmount + impactBoost;
                float scaleY = 1.0 + breath * 0.95;
                float scaleXZ = 1.0 - breath * 0.55;

                // Organic jelly wobble wave rippling up the body
                float rippleX = sin(t * 1.45 + rel.y * _RippleFreq) * _RippleAmount;
                float rippleZ = cos(t * 1.25 + rel.y * _RippleFreq * 0.9) * _RippleAmount;
                float impactRipple = _ImpactAmount * cos(_Time.y * 19.0 + rel.y * 7.0) * 0.08;

                // Apply volume-preserving deformation relative to ground anchor
                float3 deformed;
                deformed.x = rel.x * lerp(1.0, scaleXZ, softBase) + (rippleX + impactRipple) * softBase;
                deformed.z = rel.z * lerp(1.0, scaleXZ, softBase) + (rippleZ - impactRipple * 0.7) * softBase;
                deformed.y = rel.y * scaleY;

                // Inertia lag tilt from movement / jump velocity (_JiggleVelocity)
                float topLag = heightMask * heightMask;
                deformed.x += clamp(_JiggleVelocity.x, -0.35, 0.35) * topLag;
                deformed.z += clamp(_JiggleVelocity.z, -0.35, 0.35) * topLag;
                deformed.y += clamp(_JiggleVelocity.y, -0.25, 0.25) * softBase;

                posWS = pivotWS + deformed;
            }

            float SlimeCausticPattern(float3 p, float t)
            {
                float w1 = sin(p.x * 2.1 + t * 1.3 + cos(p.z * 2.4 - t * 0.9));
                float w2 = cos(p.y * 2.7 - t * 1.1 + sin(p.x * 1.9 + p.z * 1.7 + t));
                float c = saturate(1.0 - abs(w1 + w2) * 0.65);
                return c * c;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 pivotWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float hMask;
                ApplySlimeJellyWobble(posWS, pivotWS, hMask);

                OUT.positionWS = posWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.heightMask = hMask;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float NdotV = saturate(dot(normalWS, viewDirWS));

                // 1. Fresnel rim (glassy translucent resin thickness at edges!)
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // 2. Base translucent jelly gradient (deep inner tint -> bright translucent outer gel)
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 gelBase = lerp(_CoreColor.rgb, _BaseColor.rgb, saturate(IN.heightMask * 0.55 + fresnel * 0.75 + 0.2));
                gelBase *= texCol.rgb;

                // 3. Internal animated caustic & liquid bubble shimmer
                float caustic = SlimeCausticPattern(IN.positionWS * _CausticScale, _Time.y * 1.2);
                gelBase += _SubsurfaceColor.rgb * (caustic * _CausticStrength * (0.35 + 0.65 * IN.heightMask));

                // 4. Stylized Anime cel lighting with soft glassy wrap
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDirWS = normalize(mainLight.direction);

                float NdotL = dot(normalWS, lightDirWS);
                float softShadow = lerp(0.75, 1.0, mainLight.shadowAttenuation);
                float celBand = smoothstep(-0.18, 0.32, NdotL * softShadow);

                half3 ambientSH = max(SampleSH(normalWS), half3(0.26, 0.34, 0.44));
                half3 litCol = gelBase * (mainLight.color * 0.92 + ambientSH * 0.42);
                half3 shadeCol = gelBase * _ShadowColor.rgb * (0.68 + ambientSH * 0.36);
                half3 finalColor = lerp(shadeCol, litCol, celBand);

                // 5. Subsurface backlit jelly translucency (glows brightly when sun passes through!)
                float backLight = pow(saturate(dot(viewDirWS, -lightDirWS + normalWS * 0.45)), 2.5);
                finalColor += _SubsurfaceColor.rgb * mainLight.color * (backLight * _SubsurfaceStrength);

                // 6. Dual Anime Glossy Specular (crisp cartoon droplet highlight + soft wet sheen)
                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfVec));
                float rawSpec = pow(NdotH, _SpecSharpness);
                float animePillSpec = smoothstep(_SpecThreshold - 0.14, _SpecThreshold + 0.08, rawSpec);
                float broadWetSheen = pow(NdotH, 14.0) * 0.28;

                // Secondary cute top-left anime highlight dot so Slime always looks juicy & glossy from every angle
                float3 fakeKeyDir = normalize(float3(0.35, 0.85, 0.40));
                float topDot = smoothstep(0.93, 0.975, dot(normalWS, normalize(fakeKeyDir + viewDirWS)));

                finalColor += _SpecColor.rgb * ((animePillSpec * 1.15 + broadWetSheen + topDot * 0.65) * _SpecStrength);

                // 7. Luminous Fresnel rim outline glow + self-emission
                finalColor += _FresnelColor.rgb * (fresnel * _FresnelIntensity);
                finalColor += _EmissionColor.rgb * (0.55 + 0.45 * NdotV);

                // 8. Additional Lights (Forward & Forward+)
                #if defined(_ADDITIONAL_LIGHTS)
                    float2 normalizedScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = normalizedScreenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        finalColor += gelBase * addLight.color * (saturate(dot(normalWS, addLight.direction) * 0.5 + 0.5) * atten);
                    LIGHT_LOOP_END
                #endif

                // 9. Translucent resin alpha: clearer in center, denser glossy rim + solid highlights!
                float edgeAlpha = lerp(_AlphaMin, _AlphaMax, saturate(fresnel * 1.15));
                float specBoostAlpha = saturate((animePillSpec + topDot) * 0.65);
                float finalAlpha = lerp(saturate(edgeAlpha + specBoostAlpha), 1.0, _IsCoreLayer);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, finalAlpha);
            }
            ENDHLSL
        }

        // ============================================================
        // Pass 2: ShadowCaster (Synced with Slime Jelly Wobble!)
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _CoreColor;
                half4  _ShadowColor;
                float  _AlphaMin;
                float  _AlphaMax;
                float  _IsCoreLayer;

                half4  _FresnelColor;
                float  _FresnelPower;
                float  _FresnelIntensity;
                half4  _SpecColor;
                float  _SpecSharpness;
                float  _SpecThreshold;
                float  _SpecStrength;

                half4  _SubsurfaceColor;
                float  _SubsurfaceStrength;
                float  _CausticStrength;
                float  _CausticScale;
                half4  _EmissionColor;

                float  _WobbleSpeed;
                float  _SquashAmount;
                float  _RippleAmount;
                float  _RippleFreq;
                float  _WobblePivotY;
                float  _WobbleHeight;

                float4 _JiggleVelocity;
                float  _ImpactAmount;
            CBUFFER_END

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

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 pivotWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 rel = posWS - pivotWS;
                float bodyH = max(_WobbleHeight, 0.25);
                float heightMask = saturate((rel.y - _WobblePivotY) / bodyH);
                float softBase = smoothstep(0.0, 0.35, heightMask);
                float seed = pivotWS.x * 1.37 + pivotWS.z * 2.13;
                float t = _Time.y * _WobbleSpeed + seed;
                float breath = sin(t) * _SquashAmount + _ImpactAmount * sin(_Time.y * 22.0 + seed) * 0.16;
                rel.x *= lerp(1.0, 1.0 - breath * 0.55, softBase);
                rel.z *= lerp(1.0, 1.0 - breath * 0.55, softBase);
                rel.y *= (1.0 + breath * 0.95);
                posWS = pivotWS + rel;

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
    }

    FallBack "Universal Render Pipeline/Lit"
}
