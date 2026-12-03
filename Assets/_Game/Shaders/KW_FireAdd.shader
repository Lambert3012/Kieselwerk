// Fire / flash particles (Blasting, design pass 03.12.): soft round additive sprite tinted by the particle colour,
// with a hotter core. Alpha of the vertex colour scales the brightness (fade out over the lifetime).
Shader "KW/FireAdd"
{
    Properties
    {
        _Strength("Strength", Float) = 2.2
        _Core("Core", Range(0, 1)) = 0.6
        _Line("Line (falloff across only)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "FireAdd"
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
                float _Strength, _Core, _Line;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv - 0.5;
                if (_Line > 0.5) q.x = 0;   // beams (LineRenderer): bright core along the whole length
                float d = saturate(length(q) * 2);
                float a = 1 - d;
                a = a * a;
                float core = pow(saturate(1 - d * 1.6), 3) * _Core;   // white-hot centre
                half3 c = i.color.rgb * a + core * half3(1, 0.95, 0.8);
                return half4(c * i.color.a * _Strength, 0);
            }
            ENDHLSL
        }
    }
}
