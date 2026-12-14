Shader "Ermo/Cistern Mirage"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.72,0.92,1,1)
        _Distortion ("Distortion", Float) = 1
        _Alpha ("Opacity", Range(0,1)) = 0.72
        _FadeStart ("Near fade start", Float) = 22
        _FadeEnd ("Near fade end", Float) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Distortion, _Alpha, _FadeStart, _FadeEnd;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // The mirage lives only around the passage: fade the shell out
                // as the player walks away, so the meadow stays ordinary.
                float distanceToEye = distance(_WorldSpaceCameraPos, input.world);
                float near = 1-smoothstep(_FadeEnd, _FadeStart, distanceToEye);
                float vertical = smoothstep(0, .16, input.uv.y)*(1-smoothstep(.74, 1, input.uv.y));
                float mask = near*vertical*_Alpha;
                if (mask <= .001 || _CameraOpaqueTexture_TexelSize.z <= 16) return 0;

                float2 q = input.world.xz*2.4+float2(input.world.y*1.9,0)+_Time.y*float2(.21,-.27);
                float2 wobble = float2(sin(q.x*2.1+cos(q.y*.7)), cos(q.y*1.9+sin(q.x*.9)));
                wobble += float2(sin(q.y*5.3+_Time.y*1.7), cos(q.x*4.7-_Time.y*1.3))*.32;
                wobble *= 1+.35*sin(input.uv.y*9-_Time.y*1.4);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.position);
                float2 distorted = saturate(screenUV+wobble*_Distortion*.006);
                float3 transmitted = SampleSceneColor(distorted);
                // Slightly colder and more saturated than the field behind it.
                transmitted = lerp(transmitted, transmitted*_Tint.rgb*1.18, .55);
                return half4(transmitted, mask*.62);
            }
            ENDHLSL
        }
    }
}
