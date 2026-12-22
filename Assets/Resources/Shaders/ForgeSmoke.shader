// Smoke, steam and ash dust: round puffs eaten away by a moving noise, faded against the world and against the eye, lit
// from below by the fire they left while they are young. The particle's colour is the smoke; its alpha the thickness.
Shader "Dungeon/ForgeSmoke"
{
    Properties
    {
        [NoScaleOffset]_Noise("Noise",3D)="gray"{}
        [HDR]_Under("Light of the fire beneath",Color)=(0,0,0,1)
        _Soft("Fade against the world (1/m)",Float)=1.2
        _Haze("Heat haze instead of smoke",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Smoke"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Under;float _Soft,_Haze;
            CBUFFER_END
            TEXTURE3D(_Noise);SAMPLER(sampler_Noise);
            // uv, age (0..1), a number of the particle's own
            struct Attributes{float4 positionOS:POSITION;half4 color:COLOR;float4 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;half4 color:COLOR;float4 uv:TEXCOORD0;float eye:TEXCOORD1;};
            Varyings vert(Attributes v)
            {
                Varyings o;float3 w=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(w);
                o.eye=-TransformWorldToView(w).z;o.color=v.color;o.uv=v.uv;return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.uv.xy*2-1;float r=dot(p,p);
                float age=i.uv.z,own=i.uv.w*17;
                float n=SAMPLE_TEXTURE3D(_Noise,sampler_Noise,float3(p*.26+own,own*.7+age*.35)).r;
                float m=SAMPLE_TEXTURE3D(_Noise,sampler_Noise,float3(p*.72+n*.4+own*1.7,own+age*.6)).r;
                float2 suv=GetNormalizedScreenSpaceUV(i.positionCS);
                float gap=LinearEyeDepth(SampleSceneDepth(suv),_ZBufferParams)-i.eye;
                float fade=saturate(gap*_Soft)*saturate((i.eye-.5)*.7);
                float round=saturate(1-r);
                if(_Haze>0)
                {
                    float2 push=(float2(n,m)-.5)*_Haze*round*round*i.color.a*fade*saturate(6/max(1,i.eye));
                    half3 seen=SampleSceneColor(suv+push);
                    float a=round*round*fade*saturate(i.color.a*3);
                    return half4(seen*a,a);
                }
                float body=round*1.25+(n*.62+m*.38-.5)*4.2*(.7+.3*age)-.42-age*.35;
                float a=saturate(body*1.1)*smoothstep(0,.75,round)*i.color.a*fade;
                // Lit like a ball: a little from above, and from the fire beneath while it is near it.
                float up=p.y+(m-.5)*1.6;
                half3 c=i.color.rgb*(.62+.38*saturate(up*.6+.5));
                c+=_Under.rgb*saturate(.55-up*.55)*pow(saturate(1-age*1.25),2)*(.5+m);
                return half4(c*a,a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
