// A spark or a flake: a soft dot, bright while it is hot, and only a dark speck once it is cold.
Shader "Dungeon/ForgeEmber"
{
    Properties{_Gain("Brightness of what is hot",Float)=7}
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+30" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Gain;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;half4 color:COLOR;float4 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.color=v.color;o.uv=v.uv.xy*2-1;return o;}
            half4 frag(Varyings i):SV_Target
            {
                float a=saturate(1-dot(i.uv,i.uv));a=a*a*i.color.a;
                float hot=saturate((i.color.r-i.color.b)*1.6);
                return half4(i.color.rgb*lerp(1,_Gain*hot,hot)*a,a*lerp(1,.5,hot));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
