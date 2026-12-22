// What a moving thing leaves in the air: the tail of a spell, a bolt of lightning, the arc of a blade. Torn by the same baked
// masks as the spell shells (Vfx/VfxMasks). The vertex colour's alpha is how fresh each part is: the ribbon burns away from its
// old end rather than fading out as a flat band.
Shader "Dungeon/FxRibbon"
{
    Properties
    {
        [NoScaleOffset]_Masks("Masks (R cloud, G cells, B fine)",2D)="gray"{}
        _Tile("Pattern along, across; slide along, across",Vector)=(1.2,.5,-1.6,0)
        _Gain("Brightness",Float)=3
        _Core("Width of the white heart",Range(0,1))=.35
        _Tear("How torn",Range(0,2))=1
        _Edge("A blade: bright along its outer edge",Range(0,1))=0
        _Add("Light rather than matter",Range(0,1))=.9
        _Near("Gone nearer than, whole beyond (m)",Vector)=(.12,.5,0,0)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+25" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Ribbon"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tile,_Near;
            float _Gain,_Core,_Tear,_Edge,_Add;
            CBUFFER_END
            TEXTURE2D(_Masks);SAMPLER(sampler_Masks);
            struct Attributes{float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;float2 eye:TEXCOORD1;};
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(w);
                float eye=-TransformWorldToView(w).z,f=unity_FogParams.x*eye;
                o.eye=float2(eye,exp2(-f*f));
                o.color=v.color;o.uv=v.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 q=i.uv*_Tile.xy+_Tile.zw*_Time.y;
                half3 m=SAMPLE_TEXTURE2D(_Masks,sampler_Masks,q).rgb;
                half3 m2=SAMPLE_TEXTURE2D(_Masks,sampler_Masks,q*float2(2.3,1.7)+.37).rgb;
                float n=saturate((m.r-.29)/.43)*.65+saturate((m2.b-.22)/.58)*.35;
                float across=1-abs(i.uv.y*2-1);
                // On a blade the outer edge is the brightest and the inside of the arc thins away.
                float edge=smoothstep(0,.06,1-i.uv.y)*pow(saturate(i.uv.y),3);
                float body=lerp(across,edge,_Edge),fresh=i.color.a;
                float v=body*(1.25-_Tear*.5+n*_Tear)-(1-fresh)*(.35+.75*n*_Tear);
                float a=smoothstep(.02,.34,v)*saturate(fresh*3);
                float heart=smoothstep(1-_Core,1.02,body)*smoothstep(.15,.7,fresh);
                a*=saturate((i.eye.x-_Near.x)/max(.01,_Near.y-_Near.x));
                half3 c=lerp(i.color.rgb,1,heart*.85)*(.45+heart*1.1+.35*n)*_Gain*i.eye.y;
                return half4(c*a,a*(1-_Add));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
