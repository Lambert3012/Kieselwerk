// Volumetric sunlight for the hall (URP 17): a full-screen pass drawn by a quad on the camera.
// Every pixel marches from the camera to the opaque depth and samples the main light's shadow map along the way:
// where sun falls through the skylights (or past a machine, a roof beam, the heap) the dusty air lights up,
// everywhere else stays clear. Forward scattering (Henyey-Greenstein) makes the shafts glow towards the sun.
// Per-pixel jitter hides the step banding. Added on top (additive), so shadowed air costs nothing visually.
Shader "KW/Volumetric"
{
    Properties
    {
        _Tint("Tint", Color) = (1, 0.88, 0.7, 1)
        _Density("Density", Float) = 0.0035
        _FloorBoost("Extra dust near the floor", Float) = 2.5
        _FloorHeight("Dust layer height (m)", Float) = 6
        _MaxDist("Max distance (m)", Float) = 90
        _Steps("Steps", Range(4, 48)) = 24
        _Anisotropy("Forward scattering", Range(0, 0.9)) = 0.55
        _Strength("Strength", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Volumetric"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Density, _FloorBoost, _FloorHeight, _MaxDist, _Steps, _Anisotropy, _Strength;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };

            V vert(A v)
            {
                V o;
                // the quad is (-1..1) in x/y: straight to clip space, covers the screen
                o.positionCS = float4(v.positionOS.xy, 0.5, 1);
                return o;
            }

            float Ign(float2 pix) { return frac(52.9829189 * frac(dot(pix, float2(0.06711056, 0.00583715)))); }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.positionCS.xy / _ScaledScreenParams.xy;
                float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
                float3 end = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 ro = _WorldSpaceCameraPos;
                float3 rd = end - ro;
                float dist = length(rd);
                rd /= max(dist, 1e-4);
                dist = min(dist, _MaxDist);

                int steps = (int)_Steps;
                float stepLen = dist / steps;
                float jitter = Ign(i.positionCS.xy + _Time.y * 61.0);
                float acc = 0;
                [loop]
                for (int s = 0; s < steps; s++)
                {
                    float3 p = ro + rd * (stepLen * (s + jitter));
                    float lit = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    float dens = 1.0 + _FloorBoost * saturate(1.0 - p.y / _FloorHeight);
                    acc += lit * dens;
                }
                acc *= stepLen * _Density;

                Light sun = GetMainLight();
                float g = _Anisotropy;
                float c = dot(rd, sun.direction);
                float hg = (1 - g * g) / pow(abs(1 + g * g - 2 * g * c), 1.5) / (4 * PI);
                float phase = lerp(1.0 / (4 * PI), hg, 0.8) * 4 * PI;    // 1 = isotropic, > 1 towards the sun
                half3 col = sun.color * _Tint.rgb * (1 - exp(-acc)) * phase * _Strength;
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
