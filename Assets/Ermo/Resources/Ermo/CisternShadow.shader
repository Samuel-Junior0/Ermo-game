Shader "Ermo/Cistern Shadow"
{
    Properties
    {
        _Color ("Shadow colour", Color) = (0.015,0.025,0.04,0.55)
        _Softness ("Edge softness", Range(.02,.4)) = .18
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Offset -1,-1
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Softness;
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
                // Long soft band, faded at every edge: the silhouette of a pool
                // deck that does not exist on this side of the hatch.
                float edge = smoothstep(0, _Softness, input.uv.x)*smoothstep(0, _Softness, 1-input.uv.x);
                edge *= smoothstep(0, .12, input.uv.y)*(1-smoothstep(.72, 1, input.uv.y));
                float grain = .86+.14*sin(input.uv.x*37+input.uv.y*19);
                return half4(_Color.rgb, _Color.a*edge*grain);
            }
            ENDHLSL
        }
    }
}
