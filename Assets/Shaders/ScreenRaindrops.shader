Shader "Custom/ScreenRaindropsURP"
{
    Properties
    {
        _MaxRefraction ("Lens Refraction Strength", Range(0.0, 0.08)) = 0.026
        _DropDensity ("Droplet Grid Scale", Range(2.0, 14.0)) = 5.5
        _DropSpeed ("Droplet Slide Speed", Range(0.1, 2.0)) = 0.55
        _EdgeFocus ("Keep Center Clear (Edge Mask)", Range(0.0, 1.0)) = 0.72
        _SpecHighlight ("Droplet Rim Glint", Range(0.0, 1.5)) = 0.42
        _RainTint ("Subtle Atmospheric Rain Vignette", Color) = (0.76, 0.85, 0.96, 1.0)
        _VignetteStrength ("Rain Vignette Strength", Range(0.0, 0.35)) = 0.10
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ScreenRaindropsPass"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Global intensity pushed by SeasonWeatherManager (0 when dry, inside cave, or under roof!)
            float _GlobalScreenRainDrops;

            CBUFFER_START(UnityPerMaterial)
                float _MaxRefraction;
                float _DropDensity;
                float _DropSpeed;
                float _EdgeFocus;
                float _SpecHighlight;
                half4 _RainTint;
                float _VignetteStrength;
            CBUFFER_END

            float DropHash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Returns (offsetX, offsetY, dropMask) for one layer of vertical sliding camera raindrops + micro-trails
            float3 EvaluateRaindropLayer(float2 uv, float t, float scale)
            {
                // Account for viewport aspect ratio so droplets are crisp vertical teardrops (never horizontal dashes!)
                float viewAspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 cellAspect = float2(viewAspect * 1.45, 0.72);
                float2 st = uv * scale * cellAspect;
                float2 id = floor(st);
                float rnd = DropHash(id);

                // Vertical sliding motion with gentle intermittent gravity pauses
                float slideT = t + rnd * 6.2831;
                st.y += slideT * 0.34;
                id = floor(st);
                float cellRnd = DropHash(id);

                // Only ~55% of cells spawn a drop so lens stays clean & artistic
                if (cellRnd < 0.42)
                    return float3(0.0, 0.0, 0.0);

                float2 gv = frac(st) - 0.5;
                float wiggle = sin(st.y * 5.0 + cellRnd * 14.0) * 0.12 * (0.4 + 0.6 * cos(st.y * 2.2));
                float dropX = (frac(cellRnd * 7.3) - 0.5) * 0.45 + wiggle;

                float cycle = frac(t * 0.32 + cellRnd);
                float dropY = -sin(cycle * 6.2831 + sin(cycle * 6.2831) * 0.5) * 0.30;

                // Teardrop lens shape (taller vertically than horizontally!)
                float2 dVec = gv - float2(dropX, dropY);
                float2 teardrop = float2(dVec.x * 1.35, dVec.y * 0.82);
                float mainDist = length(teardrop);
                float mainDrop = smoothstep(0.11, 0.025, mainDist);

                // Tiny circular micro-beads trailing above the sliding main drop
                float2 trailVec = gv - float2(dropX, 0.0);
                trailVec.y = (frac(trailVec.y * 6.5) - 0.5) / 6.5;
                float trailDist = length(float2(trailVec.x * 1.35, trailVec.y * 1.0));
                float aboveMask = smoothstep(0.02, 0.08, gv.y - dropY) * smoothstep(0.42, 0.08, gv.y - dropY);
                float trailDrop = smoothstep(0.036, 0.010, trailDist) * aboveMask;

                float mask = saturate(mainDrop + trailDrop * 0.65);
                float2 normalOffset = float2(dVec.x, dVec.y) * mainDrop * 10.0 + float2(trailVec.x, trailVec.y) * trailDrop * 12.0;
                return float3(normalOffset, mask);
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;

                // Fast bypass when dry, indoors under a roof, or inside a cave!
                if (_GlobalScreenRainDrops <= 0.005)
                {
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                }

                float intensity = saturate(_GlobalScreenRainDrops);

                // Keep the center of the viewport crystal clear for gameplay; concentrate raindrops around outer frame
                float2 fromCenter = (uv - 0.5) * 2.0;
                float radialDist = length(fromCenter);
                float edgeMask = lerp(1.0, smoothstep(0.32, 1.05, radialDist), _EdgeFocus);

                float t = _Time.y * _DropSpeed;
                float3 layerA = EvaluateRaindropLayer(uv, t, _DropDensity);
                float3 layerB = EvaluateRaindropLayer(uv + float2(0.37, 0.19), t * 1.28, _DropDensity * 1.55);

                float2 refractOffset = (layerA.xy + layerB.xy * 0.65) * (_MaxRefraction * intensity * edgeMask);
                float dropMask = saturate((layerA.z + layerB.z * 0.7) * intensity * edgeMask);

                float2 sampleUV = clamp(uv + refractOffset, float2(0.001, 0.001), float2(0.999, 0.999));
                half4 sceneCol = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sampleUV);

                // Subtle cool rainy atmosphere vignette at outer edges
                float vig = smoothstep(0.55, 1.35, radialDist) * _VignetteStrength * intensity;
                sceneCol.rgb = lerp(sceneCol.rgb, sceneCol.rgb * _RainTint.rgb, vig);

                // Soft glistening rim specular on the bottom edge of each glass droplet
                float glint = saturate(-refractOffset.y * 34.0) * dropMask * (_SpecHighlight * 0.55);
                sceneCol.rgb += half3(0.86, 0.93, 1.0) * glint;

                return sceneCol;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
