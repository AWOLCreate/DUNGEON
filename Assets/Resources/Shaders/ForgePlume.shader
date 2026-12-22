// A flame with a body: it is marched through a box, so there is no card to see the edge of. The gas leaves a mouth of
// _Mouth metres, keeps its pressure for a while (the bright diamonds of a throttled rocket), spreads, tears into tongues
// and ends in soot. Colour is temperature: white, yellow, orange, dull red, black. IronColossusFire drives it.
// Object space: x,y -.5 .. .5 across, z 0 .. 1 along the flow; the transform's scale is its size in metres.
Shader "Dungeon/ForgePlume"
{
    Properties
    {
        [NoScaleOffset]_Noise("Noise",3D)="gray"{}
        _Heat("Heat",Float)=1
        _Reach("Share of the box the flame fills",Range(0,1))=1
        _Mouth("Radius at the mouth (m)",Float)=.4
        _Spread("Radius at the end (m)",Float)=.7
        _Speed("Speed of the gas (m/s)",Float)=14
        _Grain("Size of the turbulence (1/m)",Vector)=(.5,.5,.2,0)
        _Tear("Tearing",Float)=1
        _Shock("Shock diamonds",Float)=0
        _Soot("Soot",Float)=.5
        _Bend("Lag of the tail (m, object axes)",Vector)=(0,0,0,0)
        _Gain("Brightness",Float)=5
        _Seed("Seed",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Plume"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Grain,_Bend;
            float _Heat,_Reach,_Mouth,_Spread,_Speed,_Tear,_Shock,_Soot,_Gain,_Seed;
            CBUFFER_END
            TEXTURE3D(_Noise);SAMPLER(sampler_Noise);
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;};
            Varyings vert(Attributes v){Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);return o;}
            // Temperature 0..1 to light.
            half3 Fire(float t)
            {
                half3 c=lerp(half3(.32,.018,.002),half3(1,.17,.018),smoothstep(.05,.4,t));
                c=lerp(c,half3(1,.46,.10),smoothstep(.35,.68,t));
                return lerp(c,half3(1,.84,.56),smoothstep(.66,1,t))*(.10+t*t*1.5);
            }
            #define STEPS 26
            half4 frag(Varyings i):SV_Target
            {
                float3 eye=GetCameraPositionWS(),to=i.positionWS-eye;float far=length(to);float3 dir=to/far;
                float3 o=TransformWorldToObject(eye),d=mul((float3x3)GetWorldToObjectMatrix(),dir);
                float3 inv=1/(abs(d)<1e-5?1e-5:d);
                float3 a=(float3(-.5,-.5,0)-o)*inv,b=(float3(.5,.5,1)-o)*inv;
                float t0=max(0,max(max(min(a.x,b.x),min(a.y,b.y)),min(a.z,b.z))),t1=min(min(max(a.x,b.x),max(a.y,b.y)),max(a.z,b.z));
                float2 uv=GetNormalizedScreenSpaceUV(i.positionCS);
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams)/max(1e-3,dot(dir,-UNITY_MATRIX_V[2].xyz));
                t1=min(t1,depth);
                if(t1<=t0)discard;
                float3 size=float3(length(GetObjectToWorldMatrix()._m00_m10_m20),length(GetObjectToWorldMatrix()._m01_m11_m21),length(GetObjectToWorldMatrix()._m02_m12_m22));
                // Inside it you see fire, not a white wall.
                float ds=(t1-t0)/STEPS;
                float t=t0+ds*InterleavedGradientNoise(i.positionCS.xy,(int)(_Time.y*60)%8);
                half3 light=0;float clear=1;
                float reach=max(.02,_Reach);
                [loop]for(int s=0;s<STEPS;s++,t+=ds)
                {
                    float3 q=o+d*t;float z=q.z/reach;
                    if(z>1)continue;
                    float3 p=float3(q.xy*size.xy,q.z*size.z);
                    p.xy-=_Bend.xy*z*z;
                    // Turbulence is carried by the flow and grows with it; a second, finer sample is dragged by the first.
                    float3 g=p*_Grain.xyz;g.z-=_Time.y*_Speed*_Grain.z;g+=_Seed;
                    float n=SAMPLE_TEXTURE3D_LOD(_Noise,sampler_Noise,g,0).r;
                    float m=SAMPLE_TEXTURE3D_LOD(_Noise,sampler_Noise,g*2.7+n*.35+.31,0).r;
                    n=n*.62+m*.38-.5;
                    p.xy+=n*z*_Spread*.55*_Tear;
                    float R=lerp(_Mouth,_Spread,sqrt(z))*(1-.55*z*z);
                    float edge=1-length(p.xy)/max(.01,R);
                    float body=edge+n*(.35+1.9*z)*_Tear-z*z*.75;
                    // Nothing may touch the walls of the box.
                    float2 w=saturate((.5-abs(q.xy))*8);body-=1-w.x*w.y;
                    float gas=saturate(body*2.6)*saturate((1-z)*5)*smoothstep(0,_Mouth*.42,q.z*size.z);
                    float hot=saturate(body*1.35+.25-z*.62)*_Heat;
                    if(_Shock>0){float k=p.z/(_Mouth*2.1);hot+=_Shock*pow(.5+.5*cos(k*6.2832),6)*saturate(edge*1.8-.35)*exp(-z*2.6);}
                    float soot=saturate(body*1.8+.35)*saturate(z*1.7-.45+(1-_Heat)*.7)*saturate((1-z)*3)*_Soot;
                    half3 lit=Fire(saturate(hot))*gas*_Gain*saturate(_Heat*3);
                    float thick=gas*1.1*_Heat+soot*2.6;
                    float near=smoothstep(.2,2.6,t);thick*=.25+.75*near;lit*=.03+.97*near*near;
                    light+=clear*(lit+Fire(.22)*soot*.12*_Heat)*ds;
                    clear*=exp(-thick*ds);
                    if(clear<.02)break;
                }
                return half4(light,1-clear);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
