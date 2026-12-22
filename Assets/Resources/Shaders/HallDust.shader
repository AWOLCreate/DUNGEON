// Dust in the throne hall: soft puffs (Art/ThroneHall/dust.py) that lie in the moonlight where it falls on them and in the
// shadow of whoever keeps it from them. What the braziers give is worked out for each puff by SovereignDust and comes with
// its colour. A puff thins out from its edges as it ages, and never cuts into the floor or into the eye.
Shader "Dungeon/HallDust"
{
    Properties
    {
        [NoScaleOffset] _Puff("Puffs",2D)="black"{}
        _Stone("Dust",Color)=(.44,.41,.37,1)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Dust"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Stone;
            CBUFFER_END
            TEXTURE2D(_Puff);SAMPLER(sampler_Puff);
            struct Input{float3 position:POSITION;half4 tint:COLOR;float4 uv:TEXCOORD0;float turn:TEXCOORD1;};   // uv.z a number of its own, uv.w its age, 0 to 1
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;float2 uv:TEXCOORD1;half4 tint:TEXCOORD2;half3 way:TEXCOORD3;half fog:TEXCOORD4;nointerpolation int moon:TEXCOORD5;};
            // The moon is the one lamp on the hall's own layer (ThroneHall.Moon).
            int Moon()
            {
                #if defined(_ADDITIONAL_LIGHTS)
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
            Vary Vert(Input i)
            {
                Vary o;o.at=TransformObjectToWorld(i.position);o.clip=TransformWorldToHClip(o.at);float k=floor(i.uv.z*7.999);
                o.uv=(i.uv.xy+float2(fmod(k,4),floor(k/4)))*float2(.25,.5);o.tint=i.tint;o.way=half3(cos(i.turn),sin(i.turn),i.uv.w);o.fog=ComputeFogFactor(o.clip.z);o.moon=Moon();return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                half4 p=SAMPLE_TEXTURE2D(_Puff,sampler_Puff,i.uv);half gone=i.way.z*i.way.z*.55;half a=saturate((p.a-gone)/(1-gone))*i.tint.a;
                float eye=i.clip.w,back=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)),_ZBufferParams);a*=saturate((back-eye)*2.6)*saturate((eye-.4)*.8);
                clip(a-.004);
                half2 f=p.rg*2-1;f=half2(f.x*i.way.x-f.y*i.way.y,f.x*i.way.y+f.y*i.way.x);half3 n=normalize(UNITY_MATRIX_V[0].xyz*f.x+UNITY_MATRIX_V[1].xyz*f.y+UNITY_MATRIX_V[2].xyz*sqrt(saturate(1-dot(f,f))));
                half3 light=SampleSH(n)+half3(.36,.42,.54)*(.72+.28*n.y)+i.tint.rgb*2*(.6+.4*n.y);
                #if defined(_ADDITIONAL_LIGHTS)
                    [branch] if(i.moon>=0){Light l=GetAdditionalLight((uint)i.moon,i.at,half4(1,1,1,1));light+=l.color*(l.distanceAttenuation*l.shadowAttenuation*(.45+.65*saturate(dot(n,l.direction)*.6+.4)));}
                #endif
                return half4(MixFog(_Stone.rgb*light*lerp(.52,1,p.b),i.fog)*a,a);
            }
            ENDHLSL
        }
    }
}
