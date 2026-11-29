// Props and machines for Kieselwerk (URP 17).
// The models come from Blender scripts without hand-made UVs, so the surface detail (CC0 scans from Poly Haven:
// painted steel, concrete, wood) is projected triplanar in object space (sticks to moving machine parts).
// _AlbedoMix 0 = only the scan's brightness/scratches modulate the palette colour (paint); 1 = the scan's own colours.
// A sandy dust rim near the ground ties every object into the gravel yard.
Shader "KW/Prop"
{
    Properties
    {
        _BaseColor("Colour", Color) = (1,1,1,1)
        _DetailMap("Detail Albedo", 2D) = "grey" {}
        [Normal] _DetailNormal("Detail Normal", 2D) = "bump" {}
        _DetailRough("Detail Roughness", 2D) = "white" {}
        _Tile("Tile size (m)", Float) = 1.5
        _AlbedoMix("Use scan colours", Range(0,1)) = 0
        _DetailContrast("Detail contrast", Range(0,2)) = 1
        _NormalStrength("Normal strength", Range(0,2)) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.4
        _Metallic("Metallic", Range(0,1)) = 0
        _DustColor("Dust colour", Color) = (0.78, 0.68, 0.52, 1)
        _DustHeight("Dust height (m)", Float) = 0.55
        _DustStrength("Dust strength", Range(0,1)) = 0.55
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _DustColor, _EmissionColor;
            float _Tile, _AlbedoMix, _DetailContrast, _NormalStrength, _Smoothness, _Metallic, _DustHeight, _DustStrength;
        CBUFFER_END
        TEXTURE2D(_DetailMap);    SAMPLER(sampler_DetailMap);
        TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);
        TEXTURE2D(_DetailRough);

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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalOS   : TEXCOORD3;
                float  fog        : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.normalOS = v.normalOS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nO = normalize(i.normalOS);
                float3 bw = pow(abs(nO), 4.0);
                bw /= (bw.x + bw.y + bw.z);
                float3 p = i.positionOS / _Tile;
                float2 uvX = p.zy, uvY = p.xz + 0.31, uvZ = p.xy + 0.67;

                half3 dA = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvX).rgb * bw.x
                         + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvY).rgb * bw.y
                         + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvZ).rgb * bw.z;
                half dR = SAMPLE_TEXTURE2D(_DetailRough, sampler_DetailMap, uvX).r * bw.x
                        + SAMPLE_TEXTURE2D(_DetailRough, sampler_DetailMap, uvY).r * bw.y
                        + SAMPLE_TEXTURE2D(_DetailRough, sampler_DetailMap, uvZ).r * bw.z;
                // whiteout blend of the three projected normals, then into world space
                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvX), _NormalStrength);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvY), _NormalStrength);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uvZ), _NormalStrength);
                float3 s = sign(nO);
                float3 nX = float3(tX.z * s.x, tX.y, tX.x);
                float3 nY = float3(tY.x, tY.z * s.y, tY.y);
                float3 nZ = float3(tZ.x, tZ.y, tZ.z * s.z);
                float3 nOS = normalize(nX * bw.x + nY * bw.y + nZ * bw.z + nO * 0.6);
                float3 nW = normalize(TransformObjectToWorldNormal(nOS));

                // paint: scan brightness relative to its mid grey drives scratches / wear on the palette colour
                // compare against the scan's own average (smallest mip) so any scan keeps the palette brightness
                half lum = dot(dA, half3(0.299, 0.587, 0.114));
                half avg = max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, float2(0.5, 0.5), 12).rgb, half3(0.299, 0.587, 0.114)));
                half3 paint = _BaseColor.rgb * saturate(1.0 + (lum / avg - 1.0) * 0.45 * _DetailContrast);
                half3 scanned = dA * _BaseColor.rgb * 1.6;
                half3 albedo = lerp(paint, scanned, _AlbedoMix);

                // sandy dust near the ground (world height), broken up by noise; tops of surfaces catch a little too
                float dn = vnoise(i.positionWS.xz * 3.1 + i.positionWS.y * 2.0) * 0.6 + vnoise(i.positionWS.xz * 11.0) * 0.4;
                float dust = saturate((_DustHeight - i.positionWS.y) / max(_DustHeight, 0.01) + dn * 0.5 - 0.25);
                dust = max(dust, saturate(nW.y - 0.75) * dn * 0.6);
                dust *= _DustStrength;
                albedo = lerp(albedo, _DustColor.rgb, dust);

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = nW;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(nW);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = albedo;
                sd.metallic = _Metallic * (1.0 - dust);
                sd.smoothness = saturate(_Smoothness * (1.25 - dR * 0.7)) * (1.0 - dust * 0.8);
                // specular anti-aliasing (Kaplanyan/Tokuyoshi): where the detail normal changes faster than a pixel
                // (corrugated sheet far away) widen the highlight, else the sky glints off single ridges as sparkling dashes
                {
                    float3 dnx = ddx(nW), dny = ddy(nW);
                    float variance = 0.5 * (dot(dnx, dnx) + dot(dny, dny));
                    float kernel = min(2.0 * variance, 0.25);
                    float r = 1.0 - sd.smoothness;
                    float a2 = saturate(r * r * r * r + kernel);
                    sd.smoothness = 1.0 - sqrt(sqrt(a2));
                }
                sd.occlusion = 1;
                sd.emission = _EmissionColor.rgb;
                sd.alpha = 1;
                sd.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(input, sd);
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
