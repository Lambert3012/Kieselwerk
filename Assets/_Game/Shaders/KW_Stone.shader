// Single stones for Kieselwerk (URP 17, GPU instancing): stone bed, loose stones, bucket and belt loads.
// No UVs on the Blender stones, so everything is projected in object space and sticks to a tumbling stone:
// - granite grain: fine light (quartz) and dark (mica) speckles, faded out with distance (no shimmer),
// - mottling + a per-stone tint from a hash of the stone's origin (no two stones alike, works per instance),
// - quartz veins on some stones,
// - pores from a concrete scan normal map (triplanar, whiteout blend),
// - sandy dust on the top faces, dark earthy underside (grounds the stone in the heap).
Shader "KW/Stone"
{
    Properties
    {
        _BaseColor("Colour", Color) = (0.7,0.66,0.6,1)
        _DetailMap("Grain Albedo (scan)", 2D) = "grey" {}
        [Normal] _DetailNormal("Pore Normal (scan)", 2D) = "bump" {}
        _Tile("Scan tile (object units)", Float) = 0.11
        _NormalStrength("Pore strength", Range(0,2)) = 0.9
        _Smoothness("Smoothness", Range(0,1)) = 0.25
        _Grain("Grain contrast", Range(0,1)) = 0.35
        _Speckle("Speckles", Range(0,1)) = 0.6
        _Variation("Per-stone variation", Range(0,0.5)) = 0.2
        _VeinChance("Share of stones with veins", Range(0,1)) = 0.3
        _VeinColor("Vein colour", Color) = (0.93,0.9,0.84,1)
        _DustColor("Dust colour", Color) = (0.8,0.71,0.56,1)
        _DustStrength("Dust strength", Range(0,1)) = 0.45
        _Underside("Underside darkening", Range(0,1)) = 0.45
        [HideInInspector] _SeedOverride("Fixed seed (w=1: use xyz, for moving stones)", Vector) = (0,0,0,0)
        [HideInInspector] _SeedFromRotation("Seed from the stone's rotation (instanced moving stones)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _VeinColor, _DustColor;
            float4 _SeedOverride;
            float _SeedFromRotation;
            float _Tile, _NormalStrength, _Smoothness, _Grain, _Speckle, _Variation, _VeinChance, _DustStrength, _Underside;
        CBUFFER_END
        TEXTURE2D(_DetailMap);    SAMPLER(sampler_DetailMap);
        TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);

        float hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
        float vnoise3(float3 p)
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            float a = hash13(i), b = hash13(i + float3(1,0,0)), c = hash13(i + float3(0,1,0)), d = hash13(i + float3(1,1,0));
            float e = hash13(i + float3(0,0,1)), g = hash13(i + float3(1,0,1)), h = hash13(i + float3(0,1,1)), k = hash13(i + float3(1,1,1));
            return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalOS   : TEXCOORD3;
                float4 seed       : TEXCOORD4;   // xyz random per stone, w fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.normalOS = v.normalOS;
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                o.seed.xyz = float3(hash13(origin * 7.13), hash13(origin * 3.71 + 11.3), hash13(origin * 5.37 + 4.1));
                // rolling / flying stones carry a fixed seed, otherwise their tint would flicker as they move
                if (_SeedOverride.w > 0.5) o.seed.xyz = _SeedOverride.xyz;
                // instanced stones riding a belt keep their rotation: hash that instead of the moving position
                if (_SeedFromRotation > 0.5)
                {
                    float3 c0 = normalize(UNITY_MATRIX_M._m00_m10_m20), c1 = normalize(UNITY_MATRIX_M._m01_m11_m21);
                    o.seed.xyz = float3(hash13(c0 * 13.1 + c1 * 7.7), hash13(c1 * 9.3 + 3.1), hash13(c0 * 5.7 - c1 * 2.9 + 1.7));
                }
                o.seed.w = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 nO = normalize(i.normalOS);
                float3 pO = i.positionOS + i.seed.xyz * 3.0;             // every stone shows another part of the rock
                float3 bw = pow(abs(nO), 4.0);
                bw /= (bw.x + bw.y + bw.z);
                float3 t = pO / _Tile;
                float2 uvX = t.zy, uvY = t.xz + 0.31, uvZ = t.xy + 0.67;

                // pores: scan normal, triplanar whiteout
                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvX), _NormalStrength);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvY), _NormalStrength);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvZ), _NormalStrength);
                float3 s = sign(nO);
                float3 nX = float3(tX.z * s.x, tX.y, tX.x);
                float3 nY = float3(tY.x, tY.z * s.y, tY.y);
                float3 nZ = float3(tZ.x, tZ.y, tZ.z * s.z);
                float3 nW = normalize(TransformObjectToWorldNormal(normalize(nX * bw.x + nY * bw.y + nZ * bw.z + nO * 0.8)));

                // grain from the scan's brightness around its own average
                half3 dA = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvX).rgb * bw.x
                         + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvY).rgb * bw.y
                         + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvZ).rgb * bw.z;
                half lum = dot(dA, half3(0.299, 0.587, 0.114));
                half avg = max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, float2(0.5, 0.5), 12).rgb, half3(0.299, 0.587, 0.114)));
                half grain = saturate(1.0 + (lum / avg - 1.0) * _Grain);

                // per-stone tint: brightness and a warm/cool shift
                half3 albedo = _BaseColor.rgb * (1.0 + (i.seed.x - 0.5) * 2.0 * _Variation);
                albedo *= half3(1.0 + (i.seed.y - 0.5) * 0.16, 1.0, 1.0 - (i.seed.y - 0.5) * 0.16);
                // mottling (big soft patches)
                float m = vnoise3(pO * 9.0) * 0.65 + vnoise3(pO * 23.0) * 0.35;
                albedo *= (0.86 + 0.28 * m) * grain;

                // speckles (granite): faded with screen-space size so they never shimmer
                float3 q = pO * 190.0;
                float fade = saturate(1.6 - length(fwidth(q)) * 0.9);
                float sp = vnoise3(q);
                float light = smoothstep(0.80, 0.9, sp), dark = smoothstep(0.16, 0.06, sp);
                albedo = lerp(albedo, albedo * 1.45 + 0.05, light * _Speckle * fade * 0.6);
                albedo = lerp(albedo, albedo * 0.35, dark * _Speckle * fade * 0.8);

                // quartz veins on some stones
                if (i.seed.z > 1.0 - _VeinChance)
                {
                    float3 dir = normalize(float3(i.seed.x - 0.5, i.seed.y - 0.5, i.seed.z - 0.7) + 0.001);
                    float w = dot(pO, dir) * 7.0 + vnoise3(pO * 18.0) * 0.9;
                    float band = 1.0 - smoothstep(0.02, 0.09, abs(frac(w) - 0.5));
                    band *= smoothstep(0.5, 0.65, vnoise3(pO * 4.0 + 7.0));     // veins thin out and break off
                    albedo = lerp(albedo, _VeinColor.rgb * (0.85 + 0.2 * i.seed.x), band * 0.55);
                }

                // dark earthy underside, sandy dust in the pits of the top faces
                float up = nW.y;
                albedo *= lerp(1.0 - _Underside, 1.0, saturate(up * 0.6 + 0.65));
                float dn = vnoise3(i.positionWS * 26.0);
                float dust = saturate(up - 0.55) * 2.2 * smoothstep(0.45, 0.8, dn + (1.0 - lum / avg) * 0.6) * _DustStrength;
                albedo = lerp(albedo, _DustColor.rgb, saturate(dust));

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = nW;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.seed.w;
                input.bakedGI = SampleSH(nW);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = saturate(albedo);
                sd.metallic = 0;
                sd.smoothness = saturate(_Smoothness * (0.7 + 0.6 * m) + light * fade * 0.25) * (1.0 - saturate(dust) * 0.8);
                sd.occlusion = lerp(0.6, 1.0, saturate(up * 0.5 + 0.6));
                sd.alpha = 1;
                sd.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(input, sd);
                c.rgb = MixFog(c.rgb, i.seed.w);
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
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vertShadow(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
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
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vertD(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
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
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V vertDN(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 fragDN(V i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
