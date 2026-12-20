// Section 25: ray-marched light scattering at reduced resolution (VolumetricMarchPass), depth-aware.
// Pass 0 marches from the eye to the first opaque surface (the camera depth texture), so nothing behind stone scatters:
// the sun term is cut by the main light's shadow map (shafts through openings and broken roofs), the point-light terms
// come only from lights the CPU found in clear line of sight (VolumetricShafts), each with a smooth range falloff.
// Pass 1 adds the result over the camera colour: colour * transmittance + inscatter.
Shader "Hidden/Dungeon/VolumetricMarch"
{
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline"}
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #define MAX_LIGHTS 32
            float4 _LightPos[MAX_LIGHTS];     // xyz position, w range
            float4 _LightColor[MAX_LIGHTS];   // rgb colour * intensity * weight
            int _LightCount;
            float4 _SunColor;                 // rgb, already scaled by the open-sky share
            float4 _SunDir;                   // xyz direction the light travels
            float _Density,_Steps,_MaxDistance,_ShadowFar,_Aniso,_LightScatter,_Extinction;
            // Henyey-Greenstein, scaled so even scattering is 1.
            float Phase(float c,float g){float g2=g*g;return (1-g2)/pow(max(1e-3,1+g2-2*g*c),1.5);}
            float Noise(float2 p){return frac(52.9829189*frac(dot(p,float2(0.06711056,0.00583715))));}
            float4 Frag(Varyings i):SV_Target
            {
                float2 uv=i.texcoord;
                float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 wpos=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
                float3 ro=_WorldSpaceCameraPos;float3 rd=wpos-ro;float dist=length(rd);rd/=max(dist,1e-4);
                dist=min(dist,_MaxDistance);
                int steps=(int)_Steps;
                float stepLen=dist/steps;
                float jitter=Noise(i.positionCS.xy);
                float3 acc=0;float trans=1;
                float sunPhase=Phase(dot(rd,-_SunDir.xyz),_Aniso);
                for(int s=0;s<steps;s++)
                {
                    float t=(s+jitter)*stepLen;
                    float3 p=ro+rd*t;
                    float3 li=0;
                    if(_SunColor.a>0)
                    {
                        float lit=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                        lit*=step(t,_ShadowFar);   // past the shadow distance nothing is known: no sun there
                        li+=_SunColor.rgb*lit*sunPhase;
                    }
                    for(int k=0;k<_LightCount;k++)
                    {
                        float3 d=_LightPos[k].xyz-p;float r2=dot(d,d);float range=_LightPos[k].w;
                        float fall=saturate(1-r2/(range*range));fall*=fall;
                        li+=_LightColor[k].rgb*fall/(1+r2)*_LightScatter;
                    }
                    float a=_Density*stepLen;
                    acc+=trans*li*a;
                    trans*=exp(-a*_Extinction);   // thin air: it glows where light crosses it, it does not grey the view
                }
                return float4(acc,trans);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            Blend One SrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 Frag(Varyings i):SV_Target
            {
                float4 f=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
                return float4(max(0,f.rgb),saturate(f.a));
            }
            ENDHLSL
        }
    }
}
