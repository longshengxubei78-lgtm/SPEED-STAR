// Minimal stylized water for HDRP (hand-written transparent "unlit-style" shader).
// - Depth-based shallow -> deep color (uses the HDRP camera depth, no extra setup)
// - Shoreline / bridge-pier foam from scene depth
// - Procedural animated ripples (no textures, uses absolute world XZ so it tiles over the whole river)
// - Fresnel reflection of a simple sky gradient + sun specular
//
// Notes for HDRP:
//  * Output is NOT multiplied by the camera exposure, so the colors look the way they are authored.
//    Use [Brightness] if the water looks too dark / bright with your Tonemapping / Exposure.
//  * Sun direction/color come from material properties. Add WaterSunSync.cs to your Directional Light
//    to keep them in sync (optional).
//  * HDRP fog / volumetrics are not applied; use [Distance Haze] to blend far water into the sky color.
Shader "Custom/StylizedWater_HDRP"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Shallow Color", Color) = (0.25, 0.75, 0.80, 0.55)
        _DeepColor ("Deep Color", Color) = (0.02, 0.18, 0.32, 0.96)
        _DepthDistance ("Depth Distance (m)", Float) = 8
        _Brightness ("Brightness", Float) = 1

        [Header(Waves)]
        _WaveScale ("Wave Scale (1 / m)", Float) = 0.35
        _WaveSpeed ("Wave Speed", Float) = 0.5
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.7
        _NormalFadeDistance ("Ripple Fade Distance (m)", Float) = 600

        [Header(Lighting)]
        _SunDirection ("Sun Direction (towards the sun)", Vector) = (0.35, 0.75, 0.55, 0)
        _SunColor ("Sun Color", Color) = (1, 0.95, 0.85, 1)
        _SpecPower ("Specular Sharpness", Float) = 300
        _SpecIntensity ("Specular Intensity", Float) = 1.5
        _FresnelPower ("Fresnel Power", Float) = 4
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.85
        _SkyHorizonColor ("Sky Horizon Color", Color) = (0.70, 0.82, 0.95, 1)
        _SkyZenithColor ("Sky Zenith Color", Color) = (0.22, 0.42, 0.80, 1)
        _HazeDistance ("Distance Haze (m)", Float) = 6000

        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 1)
        _FoamWidth ("Foam Width (m)", Float) = 1.2
        _FoamScale ("Foam Noise Scale", Float) = 1.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "HDRenderPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch

            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float  _DepthDistance;
                float  _Brightness;
                float  _WaveScale;
                float  _WaveSpeed;
                float  _NormalStrength;
                float  _NormalFadeDistance;
                float4 _SunDirection;
                float4 _SunColor;
                float  _SpecPower;
                float  _SpecIntensity;
                float  _FresnelPower;
                float  _ReflectionStrength;
                float4 _SkyHorizonColor;
                float4 _SkyZenithColor;
                float  _HazeDistance;
                float4 _FoamColor;
                float  _FoamWidth;
                float  _FoamScale;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionRWS : TEXCOORD0;   // camera-relative world position
                float  eyeDepth    : TEXCOORD1;   // view-space depth of the water surface
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // ---- tiny value noise ----
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float WaterHeight(float2 p, float t)
            {
                float h = VNoise(p * _WaveScale + float2(t, t * 0.6));
                h += 0.5  * VNoise(p * _WaveScale * 2.7 + float2(-t * 0.8, t * 0.9));
                h += 0.25 * VNoise(p * _WaveScale * 6.1 + float2(t * 1.3, -t * 0.7));
                return h;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionRWS = TransformObjectToWorld(input.positionOS);
                output.positionRWS = positionRWS;
                output.positionCS  = TransformWorldToHClip(positionRWS);
                output.eyeDepth    = output.positionCS.w;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // absolute world position so the ripples do not swim when the camera moves (HDRP is camera-relative)
                float3 positionAWS = GetAbsolutePositionWS(input.positionRWS);
                float2 p = positionAWS.xz;
                float  t = _TimeParameters.x * _WaveSpeed;

                // ---- procedural ripple normal (fades out with distance to avoid shimmering) ----
                float e  = 0.15;
                float h0 = WaterHeight(p, t);
                float hx = WaterHeight(p + float2(e, 0), t);
                float hz = WaterHeight(p + float2(0, e), t);
                float camDist = length(input.positionRWS);
                float fade = saturate(1.0 - camDist / max(_NormalFadeDistance, 1.0));
                float2 slope = float2(hx - h0, hz - h0) / e * _NormalStrength * fade;
                float3 N = normalize(float3(-slope.x, 1.0, -slope.y));

                // ---- water depth from the HDRP camera depth ----
                float rawDepth  = LoadCameraDepth(uint2(input.positionCS.xy));
                float sceneEye  = LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthDiff = max(sceneEye - input.eyeDepth, 0.0);

                float dt = saturate(depthDiff / max(_DepthDistance, 0.01));
                float3 col = lerp(_ShallowColor.rgb, _DeepColor.rgb, pow(dt, 0.6));
                float alpha = lerp(_ShallowColor.a, _DeepColor.a, dt);

                // ---- lighting (sun from material properties) ----
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionRWS);
                float3 L = normalize(_SunDirection.xyz);
                col *= lerp(0.6, 1.0, saturate(dot(N, L)));

                // simple sky-gradient reflection with fresnel
                float3 R = reflect(-V, N);
                float3 sky = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, pow(saturate(R.y), 0.5));
                float fres = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                col = lerp(col, sky, saturate(fres * _ReflectionStrength));
                alpha = saturate(alpha + fres * 0.4);

                // sun glint
                float3 Hv = normalize(L + V);
                col += _SunColor.rgb * (pow(saturate(dot(N, Hv)), _SpecPower) * _SpecIntensity);

                // ---- foam at shorelines and around bridge piers ----
                float foamMask = 1.0 - saturate(depthDiff / max(_FoamWidth, 0.01));
                float fn = VNoise(p * _FoamScale + t * 0.5) * 0.7 + VNoise(p * _FoamScale * 2.3 - t * 0.3) * 0.3;
                float foam = saturate((foamMask - fn * 0.6) * 4.0) * _FoamColor.a;
                col = lerp(col, _FoamColor.rgb, foam);
                alpha = max(alpha * saturate(depthDiff * 4.0), foam);

                // distance haze toward the sky color (stand-in for HDRP fog)
                float haze = saturate(camDist / max(_HazeDistance, 1.0));
                col = lerp(col, _SkyHorizonColor.rgb, haze * haze);

                return float4(col * _Brightness, alpha);
            }
            ENDHLSL
        }
    }
}
