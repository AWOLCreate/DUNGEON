// Drawn as a box over a room with a basin in it (CathedralTide): what the water does to the stone round it.
//   the wet line    stone the sea has just left is dark, up to a ragged edge, and dries slowly; weed and salt mark how high it comes
//   the ripples     light thrown back off the water moves over the walls, strongest close to it, and lies in a net on the floor under it
// It reads where the stone is from the depth of the picture, darkens what is already there (alpha) and adds only light that the
// room's own lamps give, so a dark room stays dark.
Shader "Dungeon/TideLight"
{
    Properties
    {
        _Surface("Water, over the room's floor",Float)=-1
        _Wet("Wet up to",Float)=-1
        _High("The flood's mark",Float)=-.12
        _Level("Tide, 0 to 1",Float)=0
        _Ripple("Strength of the ripples",Float)=1
        _Middle("The box's middle, over the floor",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Tide light"
            Tags{"LightMode"="UniversalForward"}
            Blend One SrcAlpha ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Surface,_Wet,_High,_Level,_Ripple,_Middle;
            CBUFFER_END
            struct Input{float3 position:POSITION;};
            struct Vary{float4 clip:SV_POSITION;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position);return o;}
            float Hash(float2 p){p=frac(p*float2(123.34,345.45));p+=dot(p,p+34.35);return frac(p.x*p.y);}
            float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
            // A net of light: two moving fields of cells, bright where both have an edge.
            float2 Spot(float2 c,float t){float a=Hash(c)*6.283;return .5+.36*float2(cos(a+t),sin(a*1.7+t*.8));}
            float Cells(float2 p,float t)
            {
                float2 i=floor(p),f=frac(p);float a=9,b=9;
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 g=float2(x,y),d=g+Spot(i+g,t)-f;float m=dot(d,d);if(m<a){b=a;a=m;}else b=min(b,m);}
                return 1-smoothstep(0,.22,sqrt(b)-sqrt(a));
            }
            float Net(float2 p,float t){float w=Noise(p*.9+t*.13);p+=w*.5;return saturate(Cells(p,t)*.55+Cells(p*1.63+7.1,t*1.3)*.45*Cells(p+float2(.21,.13),t*.9)*1.6);}
            half4 Frag(Vary i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 at=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP),mine=TransformWorldToObject(at);
                float3 n=cross(ddy(at),ddx(at));n=dot(n,n)>1e-20?normalize(n):float3(0,1,0);   // before the clip: neighbours are needed
                clip(.5-max(abs(mine.x),max(abs(mine.y),abs(mine.z))));
                float3 toEye=GetCameraPositionWS()-at;float eye=length(toEye);if(dot(n,toEye)<0)n=-n;
                float far=saturate((40-eye)*.08);
                float h=at.y-TransformObjectToWorld(float3(0,0,0)).y+_Middle;
                float upright=1-saturate(abs(n.y)*1.6-.3);
                // Its marks are the walls' alone: what stands about in the room, and whoever walks in it, has none.
                float2 span=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m02_m12_m22)),in_=(.5-abs(mine.xz))*span;float wall=1-smoothstep(.62,.95,min(in_.x,in_.y));
                // How far along the wall. Measured from the room's own middle, by the nearest of sixteen directions: a normal read from depth is
                // never quite steady, and at hundreds of metres from the origin its least tremor threw each pixel somewhere else in the pattern.
                float2 from=at.xz-TransformObjectToWorld(float3(0,0,0)).xz;
                // A level floor faces no way at all: the angle of nothing is not a number, and bloom spreads one such pixel over the whole view.
                float turn=abs(n.x)+abs(n.z)>1e-3?round(atan2(n.z,n.x)*2.5464791)*.39269908:0;
                float2 along=float2(dot(from,float2(-sin(turn),cos(turn))),at.y);
                float rag=Noise(at.xz*2.3+at.y*.7)*.6+Noise(at.xz*7.1)*.4;
                // Wet.
                float edge=_Wet+(rag-.5)*.10;float wet=1-smoothstep(edge-.03,edge+.045,h);
                float dark=lerp(1,.50,wet);
                // The flood's own mark on anything upright, weed below it; and over the dry floor the line of the worst storm there has been.
                float weed=upright*smoothstep(_High-.36,_High-.02,h)*(1-smoothstep(_High+.0,_High+.05+rag*.05,h));dark*=1-.42*weed*(.4+rag*.6);
                float storm=.92+(Noise(along*float2(.7,.2))-.5)*.16;float damp=wall*upright*(1-smoothstep(storm-.02,storm+.03,h))*step(-.02,h);dark*=1-.24*damp*(.55+.45*rag);
                float salt=wall*upright*exp(-(h-storm)*(h-storm)*2066)*smoothstep(.35,.7,Noise(along*float2(3.1,9)+3));
                // The ripples.
                float over=h-_Surface;float seen;
                if(over<0)seen=.95*saturate(n.y*1.4)*exp(over*.55);
                else seen=(.22+.55*_Level)*(upright+.25*saturate(-n.y))*exp(-over*.62)*saturate(over*6+.3);
                seen*=_Ripple*far;
                half3 add=0;
                [branch] if(seen>.012 || salt>.05)
                {
                    float2 p=upright>.5?along*float2(1.15,.62)+float2(0,_Time.y*-.10):at.xz*.95;
                    float net=pow(Net(p,_Time.y*.75),1.35)*seen;
                    half3 light=SampleSH(half3(0,1,0))*.6;
                    #if defined(_ADDITIONAL_LIGHTS)
                        InputData inputData=(InputData)0;inputData.positionWS=at;inputData.normalizedScreenSpaceUV=uv;uint count=GetAdditionalLightsCount();
                        LIGHT_LOOP_BEGIN(count)
                            Light l=GetAdditionalLight(lightIndex,at,half4(1,1,1,1));light+=l.color*(l.distanceAttenuation*.5);
                        LIGHT_LOOP_END
                    #endif
                    light=min(light,1.6);add=light*(net*half3(.50,.66,.62)+salt*.10*far);
                }
                return half4(add,lerp(1,dark,saturate((46-eye)*.12)));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
