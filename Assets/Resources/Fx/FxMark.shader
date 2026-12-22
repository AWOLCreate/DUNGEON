// What an effect leaves on stone: a scorch with live embers in it, frost, broken flags, a gouge. Four marks on one sheet
// (R tone, G what glows, A shape). It is matter, so it takes the light worked out where it lies; the glow in it cools.
Shader "Dungeon/FxMark"
{
    Properties
    {
        [NoScaleOffset]_Sheet("Marks",2D)="black"{}
        _Cell("Which",Float)=0
        _Light("Light on it",Color)=(.2,.2,.2,1)
        [HDR]_Glow("Glow left in it",Color)=(0,0,0,1)
        _Fade("Opacity",Range(0,1))=1
        _Open("How far it has spread",Range(0,1))=1
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent-80" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Mark"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Light,_Glow;
            float _Cell,_Fade,_Open;
            CBUFFER_END
            TEXTURE2D(_Sheet);SAMPLER(sampler_Sheet);
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(w);
                float f=unity_FogParams.x*TransformWorldToView(w).z;
                o.fog=exp2(-f*f);o.uv=v.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 q=(float2(fmod(_Cell,2),1-floor(_Cell/2))+clamp(i.uv,.004,.996))*.5;
                half4 s=SAMPLE_TEXTURE2D(_Sheet,sampler_Sheet,q);
                // It spreads out from the middle.
                float r=length(i.uv-.5)*2;
                float a=s.a*_Fade*saturate((_Open*1.25-r)*5);
                half3 c=lerp(unity_FogColor.rgb,s.r*_Light.rgb,i.fog)+s.g*_Glow.rgb*i.fog;
                return half4(c*a,a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
