// The dark under something heavy: a soft round shade laid on the floor.
Shader "Dungeon/ForgeShade"
{
    Properties{_Strength("Strength",Range(0,1))=.7}
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv*2-1;return o;}
            half4 frag(Varyings i):SV_Target{float r=length(i.uv);return half4((1-_Strength*(1-smoothstep(.42,1,r))).xxx,1);}
            ENDHLSL
        }
    }
    Fallback Off
}
