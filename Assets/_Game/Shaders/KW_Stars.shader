// Night sky stars (DayCycle, design pass 03.12.): a mesh of small quads on a sphere that follows the camera like the
// skybox (no parallax), additive, no fog (linear fog ends at 420 m and would swallow them), each star twinkling on
// its own phase. _Night (0..1) fades the whole sky in at dusk and out at dawn.
Shader "KW/Stars"
{
    Properties
    {
        _Tint("Tint", Color) = (0.85, 0.9, 1, 1)
        _Night("Night", Range(0, 1)) = 0
        _Strength("Strength", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-400" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Stars"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Night, _Strength;
            CBUFFER_END

            // uv = corner (0..1), color.rgb = star colour, color.a = brightness; uv2.x = twinkle phase, uv2.y = speed
            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                float3 w = _WorldSpaceCameraPos + v.positionOS.xyz;   // follows the camera: infinitely far
                o.positionCS = TransformWorldToHClip(w);
                float tw = 0.65 + 0.35 * sin(_Time.y * v.uv2.y + v.uv2.x);
                o.color = half4(v.color.rgb, v.color.a * tw * _Night);
                o.uv = v.uv;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2;
                float a = saturate(1 - d);
                a = a * a * a;
                return half4(i.color.rgb * _Tint.rgb * a * i.color.a * _Strength, 0);
            }
            ENDHLSL
        }
    }
}
