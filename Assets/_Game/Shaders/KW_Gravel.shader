// Gravel terrain for Kieselwerk (URP 17).
// Vertex colour R = gravel amount (0 = bare yard sand, 1 = gravel). G = freshly dug (darker, slightly damp look).
// Two scales of the pebble texture (near + far, rotated) hide tiling; a low-frequency macro tint breaks up large slopes.
Shader "KW/Gravel"
{
    Properties
    {
        _GravelMap("Gravel Albedo", 2D) = "white" {}
        [Normal] _GravelNormal("Gravel Normal", 2D) = "bump" {}
        _GravelRough("Gravel Roughness", 2D) = "white" {}
        _AlbedoBoost("Albedo boost", Range(0.5,2)) = 1.0
        _GravelTile("Gravel tile size (m)", Float) = 2.0
        _FarTile("Far tile size (m)", Float) = 7.3
        _NormalStrength("Normal strength", Range(0,2)) = 1.0
        _SandMap("Sand Albedo", 2D) = "white" {}
        [Normal] _SandNormal("Sand Normal", 2D) = "bump" {}
        _SandTile("Sand tile size (m)", Float) = 3.0
        _SandTint("Sand tint", Color) = (1,1,1,1)
        _SandPatches("Damp/dry patches on the yard", Range(0,1)) = 0.3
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
            float _GravelTile, _FarTile, _NormalStrength, _SandTile, _MacroTint, _Smoothness, _DugDarken, _AlbedoBoost;
            half4 _Tint;
            half4 _SandTint;
            float _SandPatches;
        CBUFFER_END
        // stone bed (PebbleScatter): xyz = centre, w = radius; inside it the ground only shows as the dark gaps
        // between single instanced stones, so the heap reads as loose stones, not a textured surface
        float4 _KW_BedCenter;
        float _KW_BedStrength;
        // loose stones (StoneSlots): inside the bed the ground sits one stone layer lower, so the top layer of
        // single stones lies on it and picking one shows the stones (or the gap) below instead of a sinking mass
        float _KW_BedSink;
        float3 BedSinkWS(float3 pW, float gravel)
        {
            float d = distance(pW.xz, _KW_BedCenter.xz);
            float k = _KW_BedStrength * saturate((_KW_BedCenter.w - d) / max(0.01, _KW_BedCenter.w * 0.3));
            pW.y -= _KW_BedSink * k * saturate(gravel * 4.0);
            return pW;
        }
        TEXTURE2D(_GravelMap);    SAMPLER(sampler_GravelMap);
        TEXTURE2D(_GravelNormal); SAMPLER(sampler_GravelNormal);
        TEXTURE2D(_GravelRough);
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
                float3 pW = BedSinkWS(TransformObjectToWorld(v.positionOS.xyz), v.color.r);
                o.positionCS = TransformWorldToHClip(pW);
                o.positionWS = pW;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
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

                // near layer: triplanar, so steep dig walls show pebbles instead of stretched smears
                // projection weights from the true facet normal: smoothed vertex normals lean at the foot of a dig wall
                // and would project the side views onto nearly flat ground (streaks)
                float3 fN = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                float3 bw = pow(abs(fN), 6.0);
                bw /= (bw.x + bw.y + bw.z);
                float3 pT = i.positionWS / _GravelTile;
                half3 aY = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, pT.xz).rgb;
                half3 aX = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, pT.zy + 0.37).rgb;
                half3 aZ = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, pT.xy + 0.71).rgb;
                half3 gA = aX * bw.x + aY * bw.y + aZ * bw.z;
                half rY = SAMPLE_TEXTURE2D(_GravelRough, sampler_GravelMap, pT.xz).r;
                half rX = SAMPLE_TEXTURE2D(_GravelRough, sampler_GravelMap, pT.zy + 0.37).r;
                half rZ = SAMPLE_TEXTURE2D(_GravelRough, sampler_GravelMap, pT.xy + 0.71).r;
                half gRough = rX * bw.x + rY * bw.y + rZ * bw.z;
                // normal: top projection dominates the tangent-space blend, side projections add relief on walls
                half3 nY = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, pT.xz), _NormalStrength);
                half3 nX = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, pT.zy + 0.37), _NormalStrength);
                half3 nZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, pT.xy + 0.71), _NormalStrength);
                half3 gN = normalize(nX * bw.x + nY * bw.y + nZ * bw.z);
                half3 gAF = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, uvF).rgb;
                half3 gNF = UnpackNormalScale(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, uvF), _NormalStrength * 0.7);
                half3 gravel = lerp(gA, gAF, farW) * _AlbedoBoost;
                half3 gravelN = normalize(lerp(gN, gNF, farW));

                // sand triplanar too: steep dig walls are partly sand (bottom vertex empty), planar XZ smeared it into streaks
                float3 pS = i.positionWS / _SandTile;
                half3 sA = SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, pS.xz).rgb * bw.y
                         + SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, pS.zy + 0.21).rgb * bw.x
                         + SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, pS.xy + 0.53).rgb * bw.z;
                half3 sN = normalize(UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, pS.xz), 0.8) * bw.y
                         + UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, pS.zy + 0.21), 0.8) * bw.x
                         + UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, pS.xy + 0.53), 0.8) * bw.z);

                // yard: big soft damp (darker, cooler) and dusty (lighter) patches, so the floor is never one flat colour
                float yp = vnoise(i.positionWS.xz / 11.0) * 0.65 + vnoise(i.positionWS.xz / 3.7) * 0.35;
                sA *= _SandTint.rgb * lerp(half3(0.8, 0.82, 0.86), half3(1.1, 1.07, 1.03), lerp(0.5, yp, _SandPatches));
                // macro tint: big soft patches of warmer / cooler gravel
                float m = vnoise(i.positionWS.xz / 23.0) * 0.6 + vnoise(i.positionWS.xz / 7.0) * 0.4;
                half3 macro = lerp(half3(0.92, 0.95, 1.0), half3(1.08, 1.0, 0.9), m);
                gravel *= lerp(1.0.xxx, macro, _MacroTint) * _Tint.rgb;

                // blend: noisy edge between sand and gravel so piles don't end on triangle edges
                // height blend: a thin gravel layer shows single pebbles on sand (pebble tops = low roughness)
                // instead of a uniformly darker tint that would follow the 1 m vertex grid
                float edgeNoise = vnoise(i.positionWS.xz * 1.7) * 0.25 + vnoise(i.positionWS.xz * 0.31) * 0.25 - 0.12;
                float cover = saturate(i.color.r + edgeNoise);
                float pebbleTop = saturate(1.0 - gRough * 1.15);
                float g = saturate((cover * 1.6 + pebbleTop * 0.9 - 1.05) * 5.0);
                g = lerp(g, 1.0, saturate((i.color.r - 0.85) * 6.0));   // deep gravel: fully covered
                // a steep face with any gravel in it is the cut side of a pile: show pebbles, not the sand underneath
                float steep = saturate((0.75 - abs(fN.y)) * 3.0);
                g = max(g, steep * saturate(i.color.r * 4.0));
                half3 albedo = lerp(sA, gravel, g);
                half3 nTS = normalize(lerp(sN, gravelN, g));
                // freshly dug: vertex colours sit on a 1 m grid → break the square edges with noise
                float dugN = vnoise(i.positionWS.xz * 2.3) * 0.55 + vnoise(i.positionWS.xz * 6.1) * 0.25;
                float dug = smoothstep(0.15, 0.85, i.color.g * 1.25 + (dugN - 0.4) * 0.9);
                albedo *= 1.0 - _DugDarken * dug;
                float bedD = distance(i.positionWS.xz, _KW_BedCenter.xz);
                float bed = g * _KW_BedStrength * saturate((_KW_BedCenter.w - bedD) / max(0.01, _KW_BedCenter.w * 0.3));
                albedo = lerp(albedo, albedo * 0.28 + half3(0.035, 0.03, 0.026), bed);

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
                s.smoothness = lerp(_Smoothness, _Smoothness * 0.6 + (1.0 - gRough) * 0.35, g) * (1.0 + dug * 0.8) * (1.0 - bed * 0.7);
                s.occlusion = lerp(1.0, saturate(0.55 + gRough * 0.6), g * 0.6) * (1.0 - bed * 0.6);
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
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            float4 vertShadow(A v) : SV_POSITION
            {
                float3 pW = BedSinkWS(TransformObjectToWorld(v.positionOS.xyz), v.color.r);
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
            struct A { float4 positionOS : POSITION; float4 color : COLOR; };
            float4 vertD(A v) : SV_POSITION { return TransformWorldToHClip(BedSinkWS(TransformObjectToWorld(v.positionOS.xyz), v.color.r)); }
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
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V vertDN(A v) { V o; o.positionCS = TransformWorldToHClip(BedSinkWS(TransformObjectToWorld(v.positionOS.xyz), v.color.r)); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 fragDN(V i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
