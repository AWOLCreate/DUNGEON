// A thread of the king's light: the seam that runs ahead of the breaking floor, the bands that close round his blade, the
// veins that run out from the stone in his breast. A hot core, soft to both sides, never quite even along its length.
// For lines whose u runs along them in metres (LineTextureMode.Tile) and whose v goes across.
Shader "Dungeon/Royal Thread"
{
    Properties
    {
        [MainColor][HDR] _BaseColor("Strength and tint",Color)=(1,1,1,1)
        [HDR] _Hot("In the middle",Color)=(1.6,3.1,3.9,1)
        [HDR] _Body("Beside it",Color)=(.06,.34,1.5,1)
        [NoScaleOffset] _Map("Clouds (green)",2D)="gray"{}
        _Run("Along it: clouds a metre, metres a second",Vector)=(.45,1.2,0,0)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+6" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Thread"
            Tags{"LightMode"="UniversalForward"}
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor,_Hot,_Body;float4 _Run;
            CBUFFER_END
            struct Input{float4 position:POSITION;float2 uv:TEXCOORD0;half4 ink:COLOR;};
            struct Vary{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;half4 ink:TEXCOORD1;half fog:TEXCOORD2;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position.xyz);o.uv=i.uv;o.ink=i.ink;o.fog=ComputeFogFactor(o.clip.z);return o;}
            half4 Frag(Vary i):SV_Target
            {
                half a=abs(i.uv.y*2-1);float u=i.uv.x*_Run.x-_Time.y*_Run.y*_Run.x;
                half c=SAMPLE_TEXTURE2D(_Map,sampler_Map,float2(u,_Time.y*.13)).g,k=SAMPLE_TEXTURE2D(_Map,sampler_Map,float2(u*2.7,.4-_Time.y*.21)).g;half burn=saturate(.55+(c-.5)*1.8+(k-.5)*1.5);
                half core=exp(-a*a*(60-24*burn)),halo=exp(-a*a*6)*(1-a);
                half3 e=(_Hot.rgb*core*(.5+.9*burn)+_Body.rgb*halo*(.35+.9*burn))*_BaseColor.rgb*i.ink.rgb*(_BaseColor.a*i.ink.a);
                return half4(MixFogColor(e,half3(0,0,0),i.fog),0);
            }
            ENDHLSL
        }
    }
}
