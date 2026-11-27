// Stylised drifting clouds on a sky dome (rendered from inside). Cheap: 5-octave value noise per pixel.
Shader "KW/Clouds"
{
    Properties
    {
        _Cover("Cover", Range(0,1)) = 0.52
        _Softness("Softness", Range(0.01,1)) = 0.28
        _Scale("Scale", Float) = 1.6
        _Speed("Drift speed", Float) = 0.004
        _LitColor("Lit colour", Color) = (1, 0.86, 0.74, 1)
        _ShadeColor("Shade colour", Color) = (0.62, 0.64, 0.74, 1)
        _Opacity("Opacity", Range(0,1)) = 0.92
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-200" "RenderPipeline"="UniversalPipeline" }
        Cull Front ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Clouds"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Cover, _Softness, _Scale, _Speed, _Opacity;
                half4 _LitColor, _ShadeColor;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            float h21(float2 p) { p = frac(p * float2(233.34, 851.73)); p += dot(p, p + 23.45); return frac(p.x * p.y); }
            float vn(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(h21(i), h21(i + float2(1,0)), f.x), lerp(h21(i + float2(0,1)), h21(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += vn(p) * a; p = p * 2.03 + float2(17.1, 9.7); a *= 0.5; }
                return s;
            }

            V vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.dir = w - GetCameraPositionWS();
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                if (d.y <= 0.01) return 0;
                float2 uv = d.xz / (d.y + 0.12) * _Scale + _Time.y * _Speed * float2(1, 0.4);
                float n = fbm(uv);
                float dens = smoothstep(_Cover, _Cover + _Softness, n);
                // fake lighting: sample the noise a step towards the sun; denser there = this side is in shadow
                Light sun = GetMainLight();
                float2 toSun = normalize(sun.direction.xz + 1e-4) * 0.08;
                float n2 = fbm(uv + toSun);
                float lit = saturate(0.6 + (n - n2) * 4.0);
                float sunGlow = pow(saturate(dot(d, sun.direction)), 6);
                half3 col = lerp(_ShadeColor.rgb, _LitColor.rgb * sun.color / max(max(sun.color.r, sun.color.g), 0.01), lit);
                col += sunGlow * 0.25 * _LitColor.rgb;
                float fade = smoothstep(0.02, 0.22, d.y);
                return half4(col, dens * fade * _Opacity);
            }
            ENDHLSL
        }
    }
}
