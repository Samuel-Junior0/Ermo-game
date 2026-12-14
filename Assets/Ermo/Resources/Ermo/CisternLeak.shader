Shader "Ermo/Cistern Leak"
{
    Properties
    {
        _Color ("Leak colour", Color) = (0.30,0.82,1,1)
        _Intensity ("Intensity", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformWorldToHClip(TransformObjectToWorld(input.position.xyz));
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // A thin, breathing cyan seam: the other side is already here.
                float pulse = .72+.28*sin(_Time.y*2.3+input.uv.x*11+input.uv.y*9);
                float edge = smoothstep(0,.15,input.uv.y)*(1-smoothstep(.85,1,input.uv.y));
                return half4(_Color.rgb*_Intensity*pulse, _Color.a*edge*pulse);
            }
            ENDHLSL
        }
    }
}
