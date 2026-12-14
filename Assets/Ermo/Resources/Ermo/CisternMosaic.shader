Shader "Ermo/Cistern Mosaic"
{
    Properties
    {
        _BaseColor ("Mosaic tint", Color) = (0.05,0.62,0.74,1)
        _MainTex ("Pool tiles", 2D) = "white" {}
        _TextureScale ("Tile repeat", Float) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _TextureScale;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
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
                // The Balneário's mosaic, lit by water light that should not
                // reach this deep: deliberately readable inside the dark tank.
                half3 tiles = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv*_TextureScale).rgb;
                half3 color = tiles*_BaseColor.rgb*1.55;
                float caustic = sin(input.world.x*4.1+_Time.y*.9)*sin(input.world.z*3.7-_Time.y*.7);
                color *= 1+caustic*.09;
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
}
