Shader "Custom/AnimeCrystalOreMutationURP"
{
    Properties
    {
        [Header(Base Surface and Anime Shading)]
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.35, 0.85, 1.0, 1.0)
        _TopColor ("Facet Highlight Tint", Color) = (0.80, 0.96, 1.0, 1.0)
        _ShadowColor ("Anime Shadow Tint", Color) = (0.24, 0.40, 0.72, 1.0)
        _CelThreshold ("Cel Shadow Threshold", Range(-0.3, 0.6)) = 0.08
        _CelSoftness ("Cel Softness", Range(0.02, 0.5)) = 0.16
        _FacetStrength ("Crystal Facet Contrast", Range(0.0, 1.0)) = 0.35
        _MetallicSheen ("Metallic / Gem Gloss", Range(0.0, 2.0)) = 0.85
        _GlossPower ("Specular Sharpness", Range(8.0, 160.0)) = 56.0

        [Header(Luminous Fresnel Aura Halo)]
        [HDR] _AuraColor ("Aura Rim Glow Color (HDR)", Color) = (0.45, 1.25, 1.80, 1.0)
        _AuraPower ("Aura Rim Sharpness", Range(0.8, 7.0)) = 2.4
        _AuraIntensity ("Aura Glow Intensity", Range(0.0, 4.0)) = 1.35
        _PulseSpeed ("Glow Pulse Speed", Range(0.0, 8.0)) = 2.2
        _PulseMin ("Glow Pulse Minimum", Range(0.1, 1.0)) = 0.62

        [Header(Glowing Core and Energy Veins)]
        [HDR] _EmissionColor ("Base Emission Color (HDR)", Color) = (0.12, 0.42, 0.68, 1.0)
        _EmissionStrength ("Emission Multiplier", Range(0.0, 4.0)) = 0.85
        _VeinScale ("Energy Vein Scale", Range(0.5, 12.0)) = 3.5
        _VeinStrength ("Pulsing Vein Glow", Range(0.0, 2.0)) = 0.42

        [Header(Sparkling Star Glints and Shimmer Wave)]
        [HDR] _SparkleColor ("Sparkle Star Color (HDR)", Color) = (1.6, 1.85, 2.0, 1.0)
        _SparkleDensity ("Sparkle Cell Density", Range(4.0, 60.0)) = 22.0
        _SparkleThreshold ("Sparkle Rarity Threshold", Range(0.82, 0.995)) = 0.945
        _SparkleSpeed ("Sparkle Twinkle Speed", Range(0.2, 8.0)) = 2.6
        _SparkleIntensity ("Sparkle Brightness", Range(0.0, 5.0)) = 1.9

        _ShimmerSpeed ("Sweeping Shine Wave Speed", Range(0.0, 5.0)) = 1.4
        _ShimmerWidth ("Sweeping Shine Width", Range(0.05, 1.0)) = 0.24
        _ShimmerIntensity ("Sweeping Shine Intensity", Range(0.0, 2.5)) = 0.65

        [Header(Iridescent Rainbow Shift and Micro Pulse)]
        _IridescenceStrength ("Iridescent Rainbow Sheen", Range(0.0, 1.5)) = 0.35
        _VertexPulse ("Subtle Magical Breath Scale", Range(0.0, 0.06)) = 0.0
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
        // Pass 1: Forward Lit (Ore / Crystal / Mutated Crop Aura)
        // ============================================================
        Pass
        {
            Name "AnimeCrystalOreMutationForward"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _TopColor;
                half4  _ShadowColor;
                float  _CelThreshold;
                float  _CelSoftness;
                float  _FacetStrength;
                float  _MetallicSheen;
                float  _GlossPower;

                half4  _AuraColor;
                float  _AuraPower;
                float  _AuraIntensity;
                float  _PulseSpeed;
                float  _PulseMin;

                half4  _EmissionColor;
                float  _EmissionStrength;
                float  _VeinScale;
                float  _VeinStrength;

                half4  _SparkleColor;
                float  _SparkleDensity;
                float  _SparkleThreshold;
                float  _SparkleSpeed;
                float  _SparkleIntensity;

                float  _ShimmerSpeed;
                float  _ShimmerWidth;
                float  _ShimmerIntensity;

                float  _IridescenceStrength;
                float  _VertexPulse;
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
                float3 positionOS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p3)
            {
                p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yxz + 33.33);
                return frac((p3.xxy + p3.yxx) * p3.zyx);
            }

            // Spectral rainbow palette for prismatic crystals & legendary mutations
            half3 IridescencePalette(float t)
            {
                half3 a = half3(0.55, 0.55, 0.58);
                half3 b = half3(0.45, 0.45, 0.45);
                half3 c = half3(1.0, 1.0, 1.0);
                half3 d = half3(0.00, 0.33, 0.67);
                return saturate(a + b * cos(6.28318 * (c * t + d)));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posOS = IN.positionOS.xyz;
                if (_VertexPulse > 0.0005)
                {
                    float3 pivotWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                    float pulse = sin(_Time.y * max(_PulseSpeed, 1.0) + pivotWS.x + pivotWS.z) * _VertexPulse;
                    posOS += IN.normalOS * pulse;
                }

                float3 posWS = TransformObjectToWorld(posOS);
                OUT.positionWS = posWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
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
                float NdotV = saturate(dot(normalWS, viewDirWS));

                // Breathing magical glow rhythm (per-object phase from world pos)
                float phaseOffset = dot(floor(IN.positionWS * 0.5), float3(1.7, 2.3, 1.1));
                float pulseWave = lerp(_PulseMin, 1.0, sin(_Time.y * _PulseSpeed + phaseOffset) * 0.5 + 0.5);

                // 1. Base Albedo + Crystalline Facet Variation
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                // Sharp anime crystal facet shimmer from face normal + view angle
                float facetBand = abs(sin(dot(normalWS, float3(4.3, 5.7, 3.9)) + NdotV * 2.2));
                albedo = lerp(albedo, _TopColor.rgb * texCol.rgb, saturate(facetBand * _FacetStrength * (0.4 + 0.6 * normalWS.y)));

                // 2. Stylized Anime Lighting + Glossy Gem / Metal Specular
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDirWS = normalize(mainLight.direction);

                float NdotL = dot(normalWS, lightDirWS);
                float softShadow = lerp(0.65, 1.0, mainLight.shadowAttenuation);
                float celBand = smoothstep(_CelThreshold - _CelSoftness, _CelThreshold + _CelSoftness, NdotL * softShadow);

                half3 ambientSH = max(SampleSH(normalWS), half3(0.24, 0.28, 0.36));
                half3 litCol = albedo * (mainLight.color * 0.95 + ambientSH * 0.42);
                half3 shadeCol = albedo * _ShadowColor.rgb * (0.64 + ambientSH * 0.38);
                half3 finalColor = lerp(shadeCol, litCol, celBand);

                // Crisp metallic/crystal specular highlight
                float3 halfVec = normalize(lightDirWS + viewDirWS);
                float spec = pow(saturate(dot(normalWS, halfVec)), _GlossPower);
                float crispSpec = smoothstep(0.32, 0.62, spec) * 0.85 + pow(saturate(dot(normalWS, halfVec)), 14.0) * 0.25;
                finalColor += lerp(mainLight.color, _TopColor.rgb, 0.5) * (crispSpec * _MetallicSheen);

                // 3. Pulsing Internal Energy Veins (great for rare Mythril / Silver / Crystal ores!)
                if (_VeinStrength > 0.005)
                {
                    float3 vp = IN.positionWS * _VeinScale;
                    float v1 = sin(vp.x * 1.4 + sin(vp.y * 1.8 + _Time.y * 0.7) + vp.z * 1.2);
                    float v2 = cos(vp.y * 1.9 - vp.z * 1.5 + sin(vp.x * 1.3 - _Time.y * 0.5));
                    float veinMask = smoothstep(0.76, 0.96, 1.0 - abs(v1 + v2) * 0.55);
                    finalColor += _AuraColor.rgb * (veinMask * _VeinStrength * pulseWave);
                }

                // 4. Sweeping Anime Light Shimmer Band (like gleaming gold / rare loot!)
                if (_ShimmerIntensity > 0.005)
                {
                    float sweepCoord = frac((IN.positionWS.x * 0.45 + IN.positionWS.y * 0.85 + IN.positionWS.z * 0.35) * 0.55 - _Time.y * _ShimmerSpeed * 0.35);
                    float shimmerBand = exp(-pow((sweepCoord - 0.5) / max(_ShimmerWidth, 0.04), 2.0));
                    finalColor += lerp(_AuraColor.rgb, _SparkleColor.rgb, 0.5) * (shimmerBand * _ShimmerIntensity * (0.45 + 0.55 * NdotV));
                }

                // 5. Iridescent Rainbow Grazing Sheen (Prismatic Crystals & Legendary Mutations)
                float fresnel = pow(1.0 - NdotV, _AuraPower);
                if (_IridescenceStrength > 0.005)
                {
                    half3 rainbow = IridescencePalette(NdotV * 1.35 + IN.positionWS.y * 0.45 + _Time.y * 0.22);
                    finalColor += rainbow * ((0.25 + fresnel * 0.95) * _IridescenceStrength);
                }

                // 6. Luminous Breathing Fresnel Aura Halo + Self-Emission
                finalColor += _AuraColor.rgb * (fresnel * _AuraIntensity * pulseWave);
                finalColor += _EmissionColor.rgb * (_EmissionStrength * pulseWave);

                // 7. 3D View-Dependent Twinkling Diamond / Star Sparkles!
                if (_SparkleIntensity > 0.005)
                {
                    float3 spCell = floor(IN.positionWS * _SparkleDensity);
                    float3 spFrac = frac(IN.positionWS * _SparkleDensity) - 0.5;
                    float3 rnd = Hash33(spCell);
                    // View-dependent glint angle so sparkles flash as camera moves!
                    float3 glintDir = normalize(rnd * 2.0 - 1.0);
                    float viewFlash = saturate(dot(reflect(-viewDirWS, normalWS), glintDir));
                    float twinkle = sin(_Time.y * _SparkleSpeed + rnd.x * 28.0) * 0.5 + 0.5;
                    float sparkSignal = Hash31(spCell + floor(viewDirWS * 3.5)) * (0.55 + 0.45 * twinkle) * (0.55 + 0.45 * viewFlash);
                    float sparkPoint = smoothstep(_SparkleThreshold, 0.999, sparkSignal);
                    // Tight star shape inside the cell
                    float starShape = saturate(1.0 - length(spFrac) * 2.4);
                    finalColor += _SparkleColor.rgb * (sparkPoint * starShape * _SparkleIntensity);
                }

                // 8. Additional Point/Spot Lights (Forward & Forward+ — critical inside Mining Cave torches!)
                #if defined(_ADDITIONAL_LIGHTS)
                    float2 normalizedScreenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = normalizedScreenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                        half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        half addNdotL = saturate(dot(normalWS, addLight.direction) * 0.5 + 0.5);
                        float3 addHalf = normalize(addLight.direction + viewDirWS);
                        float addSpec = pow(saturate(dot(normalWS, addHalf)), _GlossPower * 0.6) * _MetallicSheen * 0.6;
                        finalColor += (albedo * addNdotL + _TopColor.rgb * addSpec) * addLight.color * atten;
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

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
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

        // ============================================================
        // Pass 3: DepthOnly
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

        // ============================================================
        // Pass 4: DepthNormals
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

            half4 DepthNormalsFragment(Varyings IN) : SV_Target { return half4(normalize(IN.normalWS), 0.0); }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
