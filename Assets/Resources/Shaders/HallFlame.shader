// The braziers' fires and the candles of the throne hall: one mesh of upright cards that turn to the eye. The fire was
// simulated (Art/ThroneHall/flame.py) and seen from two sides; its colour and heat are given here. ThroneHall sets how high
// the fires stand: they flare when the Sovereign rises and sink when he falls. Every other fire of the ruins (KistaFlames) is a
// card of its own: its object says how large it is, its own value says its colour and how high it burns.
Shader "Dungeon/HallFlame"
{
    Properties
    {
        [NoScaleOffset] _Fire("Fire",2D)="black"{}
        [HDR] _Deep("Thin flame",Color)=(.006,.050,.44,1)
        [HDR] _Body("Flame",Color)=(.07,.74,2.7,1)
        [HDR] _Heart("Hot heart",Color)=(1.9,3.1,3.7,1)
        [HDR] _Wax("Candle flame",Color)=(2.4,1.15,.32,1)
        _Pace("Loops a second",Float)=.375
        _Own("One fire by itself",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Flame"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep,_Body,_Heart,_Wax;float _Pace,_Own;
            CBUFFER_END
            TEXTURE2D(_Fire);SAMPLER(sampler_Fire);
            float4 _HallFire;
            struct Input{float4 position:POSITION;float2 corner:TEXCOORD0;float4 make:TEXCOORD1;}; // make: width, height, phase, 1 a candle
            struct Vary{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;nointerpolation float4 make:TEXCOORD1;half2 side:TEXCOORD2;half fog:TEXCOORD3;nointerpolation half3 deep:TEXCOORD4;nointerpolation half3 body:TEXCOORD5;nointerpolation half3 heart:TEXCOORD6;};
            Vary Vert(Input i)
            {
                Vary o;float3 c=TransformObjectToWorld(i.position.xyz);float3 to=GetCurrentViewPosition()-c;to.y=0;to=normalize(to+float3(1e-4,0,0));float3 right=cross(float3(0,1,0),to);
                float3 own=TransformWorldToObjectDir(to);bool wax=i.make.w>.5;float alive=saturate(_HallFire.x/4.2),surge=_HallFire.y;o.deep=_Deep.rgb;o.body=_Body.rgb;o.heart=_Heart.rgb;
                if(_Own>.5)
                {
                    // Thin flame is deep in its colour, its body bright, its heart nearly white: the royal azure comes out as it burns in the hall.
                    uint v=unity_RendererUserValue;half3 ink=max(pow(half3(v&255,(v>>8)&255,(v>>16)&255)/255,2.2),1e-4);float high=(v>>24)/170.;alive=saturate(high);surge=saturate((high-1)*2);
                    o.deep=.44*pow(ink,1.28);o.body=2.7*pow(ink,.75);o.heart=3.7*pow(ink,.12);
                    float4x4 m=GetObjectToWorldMatrix();i.make=float4(i.make.x*length(m._m00_m10_m20),i.make.y*length(m._m01_m11_m21),frac(i.make.z+dot(m._m03_m13_m23,float3(.37,.71,.53))),0);
                }
                float grow=wax?1:lerp(.30,1,alive)*(1+.45*surge),stout=wax?1:lerp(.75,1,alive)*(1+.16*surge);
                float3 p=c+right*(i.corner.x-.5)*i.make.x*stout+float3(0,1,0)*i.corner.y*i.make.y*grow+to*(wax?.02:.05);
                o.clip=TransformWorldToHClip(p);o.uv=i.corner;o.make=i.make;o.side=half2(own.x*own.x,alive);o.fog=ComputeFogFactor(o.clip.z);return o;
            }
            float Dot(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
            float Rough(float2 x){float2 i=floor(x),f=frac(x);f=f*f*(3-2*f);return lerp(lerp(Dot(i),Dot(i+float2(1,0)),f.x),lerp(Dot(i+float2(0,1)),Dot(i+float2(1,1)),f.x),f.y);}
            half4 Frag(Vary i):SV_Target
            {
                half4 c;
                [branch] if(i.make.w>.5)
                {
                    // A candle: a drop of light that leans and stretches, and the air about it.
                    float t=_Time.y*3.1+i.make.z*40;float2 q=(i.uv-float2(.5,.30))*float2(1,1.25);q.x+=(sin(t)+.6*sin(t*2.7+1))*.020*saturate(q.y*4+.3);float tall=1+.10*sin(t*1.7)+.06*sin(t*4.3);
                    float y=q.y/(.34*tall);float w=.058*sqrt(saturate(y+.22))*saturate(1-y)*1.9;float d=abs(q.x)/max(w,1e-4);half drop=(1-smoothstep(.55,1.15,d))*step(-.22,y)*step(y,1);
                    half halo=exp(-dot(q,q)*46)*.16;half core=drop*(1-smoothstep(.1,.75,d))*smoothstep(-.1,.35,y);
                    half3 e=_Wax.rgb*(drop*(.55+.9*core)+halo*.55)+half3(1.2,1.0,.72)*core;c=half4(e,saturate(drop*.4));
                }
                else
                {
                    float t=frac(_Time.y*_Pace+i.make.z)*64;float k=floor(t);half f=t-k;float2 a=float2(fmod(k,8),floor(k/8)),k2=fmod(k+1,64);float2 b=float2(fmod(k2.x,8),floor(k2.x/8));
                    float2 u=float2(i.uv.x,i.uv.y)*.996+.002;float2 dx=ddx(i.uv)*.125,dy=ddy(i.uv)*.125;
                    half4 p=lerp(SAMPLE_TEXTURE2D_GRAD(_Fire,sampler_Fire,float2((a.x+u.x)*.125,1-(a.y+1-u.y)*.125),dx,dy),SAMPLE_TEXTURE2D_GRAD(_Fire,sampler_Fire,float2((b.x+u.x)*.125,1-(b.y+1-u.y)*.125),dx,dy),f);
                    half2 s=lerp(p.rg,p.ba,i.side.x);half foot=smoothstep(0,.045,i.uv.y);half thick=s.x*foot,hot=s.y*foot*lerp(.25,1,i.side.y);
                    // Finer tongues than the simulation holds, for whoever stands beside it: they rise and tear its edges.
                    float2 r=i.uv*float2(1.24,2.2)*float2(13,6.5)+float2(i.make.z*61,-_Time.y*7.5);float tear=Rough(r)*.62+Rough(r*2.13+float2(3.1,-_Time.y*5))*.38;
                    half edge=thick*(1-thick)*4;thick=saturate(thick-(tear-.42)*.34*edge*saturate(.35+i.uv.y*2));hot=saturate(hot-(tear-.45)*.30*saturate(1.3-hot));
                    half thin=smoothstep(.07,.40,thick),full=smoothstep(.26,.93,thick),white=pow(smoothstep(.24,.95,hot),1.3);
                    half3 e=i.deep*thin+i.body*full*full+i.heart*white*lerp(1,.5,saturate(i.uv.y*1.4));
                    c=half4(e*lerp(.45,1,i.side.y),thick*.35);
                }
                // Fog takes the light without lending its own colour.
                c.rgb=MixFogColor(c.rgb,half3(0,0,0),i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
