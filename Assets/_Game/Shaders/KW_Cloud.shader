// Blast clouds (Blasting, design pass 03.12.): alpha-blended billow sprites. A lumpy round silhouette from value
// noise, lit from above (bright crown, darker belly) so a cloud reads as a volume and not as a flat disc, tinted by
// the particle colour; fog applied so far clouds sit in the haze like the hall.
Shader "KW/Cloud"
{
    Properties
    {
        _Density("Density", Range(0, 3)) = 1.4
        _Light("Light", Color) = (1.0, 0.95, 0.86, 1)
        _Shade("Shade", Color) = (0.55, 0.52, 0.5, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Cloud"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Density;
                half4 _Light, _Shade;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float seed : TEXCOORD2; };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.seed = 0;   // variation comes from the random particle rotation (a per-vertex seed smeared into streaks)
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float n = noise(i.uv * 4 + 3.1) * 0.6 + noise(i.uv * 9 + 7.7) * 0.4;
                float d = length(p) * 2 + (n - 0.5) * 0.55;
                float a = saturate(1 - d);
                a = smoothstep(0, 0.6, a) * _Density * i.color.a;
                // light from above: the sprite's top is the crown
                float up = saturate(0.55 + p.y * 1.4 + (n - 0.5) * 0.4);
                half3 c = i.color.rgb * lerp(_Shade.rgb, _Light.rgb, up);
                c = MixFog(c, i.fog);
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
}
