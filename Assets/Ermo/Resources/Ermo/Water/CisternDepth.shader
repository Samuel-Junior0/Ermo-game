Shader "Ermo/Cistern Depth"
{
    // The hatch is a real opening in the authored cistern, but the reservoir
    // below it must be deeper than the terrain supports. This opaque portal
    // paints the impossible shaft seen only through the open lid: concrete at
    // the top, blue pool tiles descending, and a sunlit pool/sky far below.
    Properties
    {
        _CenterXZ ("Shaft centre (world XZ)",Vector) = (0,0,0,0)
        _TopY ("Opening world height",Float) = 0
        _BottomY ("Bottom world height",Float) = -22
        _TopRadius ("Top radius",Float) = 2.15
        _BottomRadius ("Bottom radius",Float) = 4.1
        _Depth ("Visible depth",Float) = 22
        _TileStart ("Depth where tiles begin",Float) = 5
        _Concrete ("Concrete",Color) = (0.48,0.47,0.43,1)
        _Tile ("Pool tile",Color) = (0.045,0.47,0.62,1)
        _TileLight ("Tile light",Color) = (0.16,0.72,0.83,1)
        _Water ("Deep pool water",Color) = (0.025,0.22,0.34,1)
        _Sky ("Other side sky",Color) = (0.32,0.66,0.92,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off ZWrite On
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ReservoirSky.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _CenterXZ, _Concrete, _Tile, _TileLight, _Water, _Sky;
                float _TopY, _BottomY, _TopRadius, _BottomRadius, _Depth, _TileStart;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }
            float3 WallColor(float3 hit, float depth, float radius)
            {
                float2 radial = hit.xz-_CenterXZ.xy;
                float angle = atan2(radial.y,radial.x);
                // A little vertical stretch keeps the tiles legible from far
                // above while the grout still reads as a pool lining.
                float2 tileUV = float2(angle*max(radius,1.7)*2.6,hit.y*3.1);
                float2 cell = frac(tileUV);
                float2 edge = min(cell,1-cell);
                float grout = 1-smoothstep(.015,.055,min(edge.x,edge.y));
                float variation = WaterNoise(radial*1.7+hit.yz*.8);
                float3 ceramic = lerp(_Tile,_TileLight,saturate(variation*.85+.12));
                ceramic = lerp(ceramic,_Concrete*.85,grout*.8);
                float concrete = WaterNoise(radial*3.1+hit.y*.43)*.55
                    +WaterNoise(radial*9.7-hit.y*.21)*.45;
                float3 concreteColor = _Concrete*(.72+concrete*.42);
                float tiles = smoothstep(_TileStart-.35,_TileStart+.55,depth);
                float3 base = lerp(concreteColor,ceramic,tiles);
                float topLight = saturate(1-depth/3.5);
                float bottomLight = pow(saturate(1-depth/max(_Depth,.001)),2.2);
                float damp = .22+topLight*.45+bottomLight*.9;
                base *= damp;
                // Green-blue bounce from the impossible pool below.
                base += _Tile.rgb*bottomLight*.18;
                // Light caustics crawling down the lower tiled walls.
                float caustic = pow(WaterNoise(radial*4.5+float2(_Time.y*.13,-_Time.y*.09)),3);
                base += _TileLight.rgb*caustic*bottomLight*.35;
                base *= exp(-depth*float3(.012,.008,.006));
                return base;
            }
            float3 BottomColor(float3 hit, float radius)
            {
                float2 q = hit.xz-_CenterXZ.xy;
                float r = saturate(length(q)/max(radius,.001));
                float ripple = WaterNoise(q*float2(2.2,3.4)+_Time.y*.18);
                float glint = pow(saturate(WaterNoise(q*7.3-_Time.y*.27)),6);
                float3 sky = OtherSideSky(normalize(float3(q.x*.075,1.25,q.y*.075)));
                float3 water = lerp(_Water*0.55,_Water*1.65,saturate(ripple*.7+.18));
                float3 light = lerp(water,sky,(1-smoothstep(.25,.98,r))*.68);
                light += float3(1,.92,.72)*glint*.8;
                // The far rim reads as a tiled pool deck, not a cut-off pipe.
                float deck = smoothstep(.72,.96,r);
                light = lerp(light,_Concrete*.85,deck*.55);
                return light;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 offset = input.world.xz-_CenterXZ.xy;
                // Deliberately not a literal camera ray: a small window into a
                // huge cistern should reveal both the lining and the bottom.
                float3 dir = normalize(float3(offset.x*.34,-1,offset.y*.34));
                float3 origin = input.world+float3(0,-.015,0);
                float stepLength = .62;
                float travel = 0;
                float3 hit = origin;
                bool wall = false;
                for (int i = 0; i < 44; i++)
                {
                    hit = origin+dir*travel;
                    if (hit.y <= _BottomY) break;
                    float depth = _TopY-hit.y;
                    float radius = lerp(_TopRadius,_BottomRadius,saturate(depth/max(_Depth,.001)));
                    if (length(hit.xz-_CenterXZ.xy) > radius) { wall = true; break; }
                    travel += stepLength;
                }
                float depth = saturate((_TopY-hit.y)/max(_Depth,.001))*_Depth;
                float radius = lerp(_TopRadius,_BottomRadius,saturate(depth/max(_Depth,.001)));
                float3 color = wall ? WallColor(hit,depth,radius) : BottomColor(hit,radius);
                // A soft dark edge keeps the portal seated under the hatch rim.
                float rim = smoothstep(.62,1,length(offset)/max(_TopRadius,.001));
                color = lerp(color,color*.2,rim*.25);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
