// The flames in the joints of his armour once he is unbound: licks of the same simulated fire that burns in the braziers of
// the hall, each at its own moment of it. For upright particles that carry a number of their own and their age.
Shader "Dungeon/Royal Lick"
{
    Properties
    {
        [NoScaleOffset] _Fire("Fire",2D)="black"{}
        [HDR] _Deep("Thin flame",Color)=(.006,.050,.44,1)
        [HDR] _Body("Flame",Color)=(.07,.74,2.7,1)
        [HDR] _Heart("Hot heart",Color)=(1.9,3.1,3.7,1)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+7" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Lick"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Fire);SAMPLER(sampler_Fire);
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep,_Body,_Heart;
            CBUFFER_END
            struct Input{float3 position:POSITION;half4 tint:COLOR;float4 uv:TEXCOORD0;};   // uv.z a number of its own, uv.w its age, 0 to 1
            struct Vary{float4 clip:SV_POSITION;float4 uv:TEXCOORD0;half4 tint:TEXCOORD1;half fog:TEXCOORD2;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position);o.uv=i.uv;o.tint=i.tint;o.fog=ComputeFogFactor(o.clip.z);return o;}
            half4 Frag(Vary i):SV_Target
            {
                float t=frac(i.uv.z+_Time.y*.40)*64,k=floor(t);half f=t-k;float2 a=float2(fmod(k,8),floor(k/8));float l=fmod(k+1,64);float2 b=float2(fmod(l,8),floor(l/8));
                float2 u=i.uv.xy*.99+.005,dx=ddx(u)*.125,dy=ddy(u)*.125;
                half4 p=lerp(SAMPLE_TEXTURE2D_GRAD(_Fire,sampler_Fire,float2((a.x+u.x)*.125,1-(a.y+1-u.y)*.125),dx,dy),SAMPLE_TEXTURE2D_GRAD(_Fire,sampler_Fire,float2((b.x+u.x)*.125,1-(b.y+1-u.y)*.125),dx,dy),f);
                half2 s=i.uv.z>.5?p.rg:p.ba;
                // Torn off from the brazier it was: no broad foot, thinner as it ages.
                half x=abs(i.uv.x-.5)*2,foot=smoothstep(0,.30,i.uv.y)*(1-smoothstep(.55,1,x));half gone=i.uv.w*i.uv.w*.75;
                half thick=saturate((s.x*foot-gone)/(1-gone)),hot=s.y*foot*(1-gone);
                half thin=smoothstep(.05,.40,thick),full=smoothstep(.24,.90,thick),white=pow(smoothstep(.30,1,hot),1.4);
                half3 e=(_Deep.rgb*thin+_Body.rgb*full*full+_Heart.rgb*white*.55)*i.tint.rgb*i.tint.a;
                float back=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)),_ZBufferParams);half soft=saturate((back-i.clip.w)*9+.25)*saturate((i.clip.w-.3)*1.6);
                return half4(MixFogColor(e,half3(0,0,0),i.fog)*soft,thick*.30*i.tint.a*soft);
            }
            ENDHLSL
        }
    }
}
