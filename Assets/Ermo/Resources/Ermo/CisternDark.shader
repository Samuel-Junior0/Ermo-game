Shader "Ermo/Cistern Dark"
{
    Properties
    {
        _TopColor ("Top (under the hatch)", Color) = (0.10,0.14,0.16,1)
        _BottomColor ("Bottom darkness", Color) = (0.012,0.016,0.020,1)
        _MainTex ("Concrete detail", 2D) = "white" {}
        _TextureScale ("Detail scale", Float) = 2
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
                float4 _TopColor, _BottomColor;
                float _TextureScale;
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
                // A sealed chamber: no sun, no sky fill. Just a faint cold glow
                // leaking from the hatch and a concrete grain in the dark.
                float detail = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv*_TextureScale).r;
                detail = .82+.18*detail;
                float grime = .92+.08*sin(input.uv.x*23+input.uv.y*7);
                half3 color = lerp(_BottomColor.rgb,_TopColor.rgb,saturate(input.uv.y))*detail*grime;
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
}
