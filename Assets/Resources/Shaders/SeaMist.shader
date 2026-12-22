// Spray and mist of the cathedral (SeaFoam): soft blots that take their light from what burns near them, so that in the
// dark they are dark, and that thin out before they cut into the floor, a wall or the eye.
Shader "Dungeon/SeaMist"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Blot",2D)="white"{}
        _Soft("Fade against the world (1/m)",Float)=1.6
        _Own("Light of its own",Float)=.05
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+8" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Mist"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Soft,_Own;
            CBUFFER_END
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            struct Input{float3 position:POSITION;half4 tint:COLOR;float2 uv:TEXCOORD0;};
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;float2 uv:TEXCOORD1;half4 tint:TEXCOORD2;half fog:TEXCOORD3;};
            Vary Vert(Input i){Vary o;o.at=TransformObjectToWorld(i.position);o.clip=TransformWorldToHClip(o.at);o.uv=i.uv;o.tint=i.tint;o.fog=ComputeFogFactor(o.clip.z);return o;}
            half4 Frag(Vary i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);float eye=i.clip.w,back=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a*i.tint.a*saturate((back-eye)*_Soft)*saturate((eye-.4)*.8);
                clip(a-.003);
                // Water in the air throws light every way: no side of it is the dark side.
                half3 light=SampleSH(half3(0,1,0))+_Own;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;inputData.positionWS=i.at;inputData.normalizedScreenSpaceUV=uv;uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l=GetAdditionalLight(lightIndex,i.at,half4(1,1,1,1));light+=l.color*(l.distanceAttenuation*.45);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(i.tint.rgb*min(light,1.4),i.fog)*a,a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
