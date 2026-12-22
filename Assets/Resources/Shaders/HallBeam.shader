// The moon in the air of the throne hall. ThroneHall draws the three lights of the end wall out along the moon's rays; for every
// line of sight this walks through that lit air as far as the first solid thing, softens its edges with the distance from the
// window, and leaves out what the king, his throne or anybody else keeps from the moon (the moon's own shadow map).
Shader "Dungeon/HallBeam"
{
    Properties
    {
        _Air("How thick the air is",Range(0,.2))=.0095
        _Ahead("How much brighter against the light",Range(0,.9))=.42
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Beam"
            Tags{"LightMode"="UniversalForward"}
            Blend One One ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Air,_Ahead;
            CBUFFER_END
            float4 _HallX,_HallY,_HallZ;half4 _HallMoon;
            static const float FROM=29.2;static const float3 RAY=normalize(float3(0,-48.2,-91));
            struct Input{float4 position:POSITION;float4 window:TEXCOORD0;};   // window: middle, half width, sill, point
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;nointerpolation float4 window:TEXCOORD1;nointerpolation int moon:TEXCOORD2;};
            int Moon()
            {
                #if defined(_ADDITIONAL_LIGHT_SHADOWS)
                [loop] for(int k=0;k<64;k++)
                {
                    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                        uint mask=_AdditionalLightsBuffer[k].layerMask;
                    #else
                        uint mask=asuint(_AdditionalLightsLayerMasks[k]);
                    #endif
                    if((mask&0x10)!=0 && mask<0x20)return k;
                }
                #endif
                return -1;
            }
            Vary Vert(Input i){Vary o;o.at=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(o.at);o.window=i.window;o.moon=Moon();return o;}
            float Hash(float3 p){p=frac(p*.3183099+.1);p*=17;return frac(p.x*p.y*p.z*(p.x+p.y+p.z));}
            float Drift(float3 x)
            {
                float3 i=floor(x),f=frac(x);f=f*f*(3-2*f);
                return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+float3(1,1,1)),f.x),f.y),f.z);
            }
            half4 Frag(Vary i):SV_Target
            {
                float3 cam=GetCurrentViewPosition(),dw=i.at-cam;float back=length(dw);dw/=back;float4 c4=float4(cam,1);
                float3 eye=float3(dot(_HallX,c4),dot(_HallY,c4),dot(_HallZ,c4)),d=float3(dot(_HallX.xyz,dw),dot(_HallY.xyz,dw),dot(_HallZ.xyz,dw));
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float stop=distance(ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP),cam);
                // Followed back along the moon's rays, every point of the beam lies on the window: there it is a plain upright shape.
                float lean=RAY.y/RAY.z;float mid=i.window.x,half_=i.window.y,sill=i.window.z,top=i.window.w;
                float3 e=float3(eye.x-mid,eye.y-lean*(eye.z-FROM),eye.z),g=float3(d.x,d.y-lean*d.z,d.z);g=abs(g)<1e-5?1e-5:g;
                float3 lo=float3(-half_-.45,sill-.45,-30),hi=float3(half_+.45,top+.45,FROM);float3 a=(lo-e)/g,b=(hi-e)/g,n=min(a,b),f=max(a,b);
                float t0=max(0,max(n.x,max(n.y,n.z))),t1=min(min(f.x,min(f.y,f.z)),stop);if(t1<=t0+.001)return 0;
                const int STEPS=14;float each=(t1-t0)/STEPS,j=InterleavedGradientNoise(i.clip.xy,0);float sum=0,spring=top-(top-sill)*.33;
                [loop] for(int s=0;s<STEPS;s++)
                {
                    float t=t0+(s+j)*each;float3 q=e+g*t,at=eye+d*t;if(at.y<0)break;
                    float way=(FROM-q.z)/-RAY.z,soft=.05+way*.0085;float x=abs(q.x);
                    float arch=spring+(top-spring)*sqrt(saturate(1-pow(saturate(x/half_),1.6)));
                    float lit=smoothstep(soft,-soft,x-half_)*smoothstep(-soft,soft,q.y-sill)*smoothstep(soft,-soft,q.y-arch);
                    lit*=1-.75*exp(-q.x*q.x/(.006+soft*soft*.5))*saturate(.20/soft);
                    if(lit<.004)continue;
                    float3 w=cam+dw*t;lit*=.55+.9*Drift(at*float3(.55,.42,.55)+float3(0,_Time.y*-.045,_Time.y*.03));
                    #if defined(_ADDITIONAL_LIGHT_SHADOWS)
                        if(i.moon>=0)lit*=AdditionalLightRealtimeShadow(i.moon,w,-RAY);
                    #endif
                    sum+=lit*exp(-t*.012);
                }
                float cosine=dot(d,-RAY),k=_Ahead;float phase=(1-k*k)/pow(abs(1+k*k-2*k*cosine),1.5);
                return half4(_HallMoon.rgb*(sum*each*_Air*.5*(.22+.5*phase)),0);
            }
            ENDHLSL
        }
    }
}
