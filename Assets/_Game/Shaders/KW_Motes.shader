// Floating dust motes (particles): tiny soft specks that only glow where the sun reaches them
// (main light shadow map at the particle), so they sparkle inside the light shafts and vanish in the shade.
Shader "KW/Motes"
{
    Properties
    {
        _Tint("Tint", Color) = (1, 0.9, 0.72, 1)
        _Strength("Strength", Float) = 2.2
        _Shade("Glow in the shade", Range(0, 1)) = 0.04
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Motes"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Strength, _Shade;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float lit : TEXCOORD1; };

            V vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.color = v.color;
                o.uv = v.uv;
                // light per particle (vertex): in the sun or not
                o.lit = MainLightRealtimeShadow(TransformWorldToShadowCoord(w));
                // fade out right in front of the lens
                o.lit *= saturate((distance(w, _WorldSpaceCameraPos) - 0.4) / 1.2);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2;
                float a = saturate(1 - d);
                a *= a;
                half3 c = _MainLightColor.rgb * _Tint.rgb * a * i.color.a * _Strength * lerp(_Shade, 1, i.lit);
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
