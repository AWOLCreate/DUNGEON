// The slag at the bottom of his furnace: black crust that rides on something bright. Cold, it is only crust.
Shader "Dungeon/ForgeSlag"
{
    Properties
    {
        [HDR]_EmissionColor("Heat",Color)=(0,0,0,1)
        _Scale("Scale",Float)=14
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Name "Slag"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor;float _Scale;
            CBUFFER_END
            TEXTURE3D(_ForgeNoise);SAMPLER(sampler_ForgeNoise);
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;};
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.n=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv*_Scale;return o;}
            half4 frag(Varyings i):SV_Target
            {
                float t=_Time.y;
                float w=SAMPLE_TEXTURE3D(_ForgeNoise,sampler_ForgeNoise,float3(i.uv*.6+float2(t*.02,-t*.035),t*.03)).r;
                float a=SAMPLE_TEXTURE3D(_ForgeNoise,sampler_ForgeNoise,float3(i.uv*1.3+w*.8+float2(-t*.03,t*.05),t*.05+.4)).r;
                float crack=1-saturate(abs(a-.5)*7);
                float pool=smoothstep(.5,.72,w);
                float hot=saturate(crack*crack*.8+pool);
                half3 c=half3(.012,.010,.009)*(.6+.4*i.n.y);
                float heat=max(max(_EmissionColor.r,_EmissionColor.g),_EmissionColor.b);half3 hue=_EmissionColor.rgb/max(.001,heat);
                c+=lerp(half3(.5,.035,.004),half3(1,.52,.14),hot*hot)*hue*hot*heat*.55;
                return half4(c,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    Fallback Off
}
