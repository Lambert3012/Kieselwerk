// Gravel terrain for Kieselwerk (URP 17).
// Vertex colour R = gravel amount (0 = bare yard sand, 1 = gravel). G = freshly dug (darker, slightly damp look).
// Two scales of the pebble texture (near + far, rotated) hide tiling; a low-frequency macro tint breaks up large slopes.
Shader "KW/Gravel"
{
    Properties
    {
        _GravelMap("Gravel Albedo", 2D) = "white" {}
        [Normal] _GravelNormal("Gravel Normal", 2D) = "bump" {}
        _GravelTile("Gravel tile size (m)", Float) = 2.0
        _FarTile("Far tile size (m)", Float) = 7.3
        _NormalStrength("Normal strength", Range(0,2)) = 1.0
        _SandMap("Sand Albedo", 2D) = "white" {}
        [Normal] _SandNormal("Sand Normal", 2D) = "bump" {}
        _SandTile("Sand tile size (m)", Float) = 3.0
        _Tint("Gravel tint", Color) = (1,1,1,1)
        _MacroTint("Macro variation", Range(0,1)) = 0.25
        _Smoothness("Smoothness", Range(0,1)) = 0.12
        _DugDarken("Dug darken", Range(0,1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _GravelMap_ST;
            float _GravelTile, _FarTile, _NormalStrength, _SandTile, _MacroTint, _Smoothness, _DugDarken;
            half4 _Tint;
        CBUFFER_END
        TEXTURE2D(_GravelMap);    SAMPLER(sampler_GravelMap);
        TEXTURE2D(_GravelNormal); SAMPLER(sampler_GravelNormal);
        TEXTURE2D(_SandMap);      SAMPLER(sampler_SandMap);
        TEXTURE2D(_SandNormal);   SAMPLER(sampler_SandNormal);

        float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            float a = hash21(i), b = hash21(i + float2(1,0)), c = hash21(i + float2(0,1)), d = hash21(i + float2(1,1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : TEXCOORD2;
                float  fog        : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // planar XZ mapping; the tangent frame of a planar projection is world X / world Z
            half3 ApplyNormal(half3 nTS, float3 nWS)
            {
                float3 t = normalize(cross(nWS, float3(0, 0, 1)));
                float3 b = cross(t, nWS);
                // world X tangent, world Z bitangent
                float3 tX = normalize(float3(1, 0, 0) - nWS * nWS.x);
                float3 bZ = normalize(float3(0, 0, 1) - nWS * nWS.z);
                return normalize(nTS.x * tX + nTS.y * bZ + nTS.z * nWS);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nW = normalize(i.normalWS);
                float2 uvN = i.positionWS.xz / _GravelTile;
                // far layer: rotated + scaled to break repetition
                float2 rp = float2(i.positionWS.x * 0.8 - i.positionWS.z * 0.6, i.positionWS.x * 0.6 + i.positionWS.z * 0.8);
                float2 uvF = rp / _FarTile;
                float dist = distance(i.positionWS, GetCameraPositionWS());
                float farW = saturate((dist - 12.0) / 40.0) * 0.6;

                half3 gA = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, uvN).rgb;
                half3 gAF = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, uvF).rgb;
                half3 gN = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, uvN), _NormalStrength);
                half3 gNF = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, uvF), _NormalStrength);
                half3 gravel = lerp(gA, gAF, farW);
                half3 gravelN = normalize(lerp(gN, gNF, farW));

                float2 uvS = i.positionWS.xz / _SandTile;
                half3 sA = SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, uvS).rgb;
                half3 sN = UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, uvS), 0.8);

                // macro tint: big soft patches of warmer / cooler gravel
                float m = vnoise(i.positionWS.xz / 23.0) * 0.6 + vnoise(i.positionWS.xz / 7.0) * 0.4;
                half3 macro = lerp(half3(0.92, 0.95, 1.0), half3(1.08, 1.0, 0.9), m);
                gravel *= lerp(1.0.xxx, macro, _MacroTint) * _Tint.rgb;

                // blend: noisy edge between sand and gravel so piles don't end on triangle edges
                float edgeNoise = vnoise(i.positionWS.xz * 1.7) * 0.35;
                float g = saturate((i.color.r - 0.25 + edgeNoise) * 2.2);
                half3 albedo = lerp(sA, gravel, g);
                half3 nTS = normalize(lerp(sN, gravelN, g));
                albedo *= 1.0 - _DugDarken * i.color.g;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = ApplyNormal(nTS, nW);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = 0;
                s.specular = 0;
                s.smoothness = _Smoothness * (1.0 + i.color.g);
                s.occlusion = 1;
                s.alpha = 1;
                s.normalTS = nTS;

                half4 c = UniversalFragmentPBR(input, s);
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vertShadow(A v) : SV_POSITION
            {
                float3 pW = TransformObjectToWorld(v.positionOS.xyz);
                float3 nW = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - pW);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pW, nW, lightDir));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return cs;
            }
            half4 fragShadow() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vertD
            #pragma fragment fragD
            struct A { float4 positionOS : POSITION; };
            float4 vertD(A v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half fragD() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vertDN
            #pragma fragment fragDN
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V vertDN(A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 fragDN(V i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
