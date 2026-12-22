// A thing made of the king's light: his dead guard and their swords, himself as he stood a moment ago, a crescent on its way,
// and the splinters of the stone that burst in his breast. Only what is nearest the eye is drawn, so it has the body of a thing and not a tangle of lines:
// clear where it is looked into, burning where it turns away, with the light climbing through it. It forms from the hilt
// down, and burns away in flakes. Paint: red a rubbed edge, green the signs in the steel, which burn hottest.
Shader "Dungeon/Royal Spectre"
{
    Properties
    {
        [HDR] _Rim("Where it turns away",Color)=(.42,1.55,3.0,1)
        [HDR] _Body("Within",Color)=(.012,.085,.46,1)
        [HDR] _Heat("Where it forms and burns away",Color)=(2.2,4.0,5.0,1)
        [NoScaleOffset] _Map("Clouds (green)",2D)="gray"{}
        _Shown("Formed, gone, its height (less than nothing: a figure, from the feet up), strength",Vector)=(1,0,3.3,1)
        _Near("Thin before the eye: from, to",Vector)=(.5,2.2,0,0)
        _Veil("How much it hides",Range(0,1))=.6
        _Point("Burns towards its point",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+4" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        HLSLINCLUDE
            #pragma target 4.5
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                half4 _Rim,_Body,_Heat;float4 _Shown,_Near;half _Veil,_Point;
            CBUFFER_END
            struct Input{float4 position:POSITION;float3 normal:NORMAL;half4 paint:COLOR;};
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;float3 own:TEXCOORD1;half3 normal:TEXCOORD2;half3 wear:TEXCOORD3;};
            Vary Vert(Input i)
            {
                Vary o;o.own=i.position.xyz;o.at=TransformObjectToWorld(o.own);
                // A figure moves in its own skin: it is measured from the place where it stands, head down.
                if(_Shown.z<0){float3 foot=GetObjectToWorldMatrix()._m03_m13_m23;o.own=o.at-foot;o.own.y=-_Shown.z-o.own.y;}
                o.clip=TransformWorldToHClip(o.at);o.normal=TransformObjectToWorldNormal(i.normal);o.wear=half3(_Shown.z<0?half2(0,0):i.paint.rg,ComputeFogFactor(o.clip.z));return o;}
            half Cloud(float2 q){return SAMPLE_TEXTURE2D(_Map,sampler_Map,q).g;}
            // What there is of it here: nothing below nought.
            float There(float3 own)
            {
                half c=Cloud(own.xy*float2(.55,.38)+own.z*.4),k=Cloud(own.xy*float2(1.9,1.3)+own.z*1.1);float y=own.y/abs(_Shown.z);
                float made=(y-(1-_Shown.x*1.2))*abs(_Shown.z)+(c-.5)*.7+(k-.5)*.3,left=(y*.28+c*.46+k*.34-_Shown.y*1.16)*1.5;
                return min(made,left);
            }
        ENDHLSL
        Pass
        {
            Name "Nearest"
            Tags{"LightMode"="SRPDefaultUnlit"}
            ZWrite On ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Vary i):SV_Target{clip(There(i.own));clip(distance(i.at,GetCurrentViewPosition())-_Near.x);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "Light"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Vary i):SV_Target
            {
                float there=There(i.own);clip(there);
                float3 eye=GetCurrentViewPosition()-i.at;float away=length(eye);half3 n=normalize(i.normal),v=eye/away;half nv=saturate(dot(n,v)),rim=pow(1-nv,2.3);
                float3 q=i.own;half climb=saturate((Cloud(float2(q.x*.42+q.z*.6,q.y*.27-_Time.y*.21))+Cloud(float2(q.x*.95-q.z*.5+.3,q.y*.61-_Time.y*.37))-.80)*2.6);
                half3 mirror=GlossyEnvironmentReflection(reflect(-v,n),.10,1);
                half heat=exp(-there*8)*saturate(saturate((1-_Shown.x)*12)+saturate(_Shown.y*12));
                half3 e=_Body.rgb*(.7+2.6*climb)+_Rim.rgb*(rim*(.50+.75*climb)+i.wear.x*(.30+.35*climb))+mirror*(_Shown.z<0?.06:1)*(.12+.88*rim)*half3(.45,.75,1)+_Heat.rgb*(heat+i.wear.y*(.16+.42*climb)+_Point*.30*exp(-max(q.y,0)*3.4));
                // Where it is eaten away it thins out first.
                half level=_Shown.w*smoothstep(_Near.x,_Near.y,away)*smoothstep(0,.09,there);
                return half4(MixFogColor(e,half3(0,0,0),i.wear.z)*level,saturate(_Veil*(.5+rim)+heat)*level);
            }
            ENDHLSL
        }
    }
}
