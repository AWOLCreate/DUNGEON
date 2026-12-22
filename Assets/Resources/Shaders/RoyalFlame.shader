// The azure fire of Kista: along the edges of his blade once he is unbound, and in the braziers of his hall. Drawn on
// ribbons whose u runs along them in metres and whose v goes from the root of the flame (0) to its end (1).
Shader "Dungeon/Royal Flame"
{
    Properties
    {
        [MainColor][HDR] _BaseColor("Strength and tint",Color)=(1,1,1,1)
        [HDR] _Core("At the root",Color)=(.70,1.9,3.4,1)
        [HDR] _Body("In the body",Color)=(.055,.36,1.75,1)
        [HDR] _Rim("At the ends",Color)=(.012,.055,.70,1)
        [NoScaleOffset] _Map("Clouds (green)",2D)="gray"{}
        _Shape("Tongues per metre, rise, bite, softness",Vector)=(1,1,1,.3)
        _Ends("Fades over the first and last metres of u",Vector)=(0,.1,3.3,3.4)
        _Seed("Which fire it is; below nought: by where it stands",Float)=-1
        _Near("Thin before the eye: from, to",Vector)=(.3,1.5,0,0)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Fire"
            Tags{"LightMode"="UniversalForward"}
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor,_Core,_Body,_Rim;float4 _Shape,_Ends,_Near;float _Seed;
            CBUFFER_END
            struct Input{float4 position:POSITION;float2 uv:TEXCOORD0;half4 paint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;half weight:TEXCOORD1;float fog:TEXCOORD2;float seed:TEXCOORD3;float3 at:TEXCOORD4;UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Input i)
            {
                Vary o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(w);o.uv=i.uv;o.weight=i.paint.r;o.at=w;o.fog=ComputeFogFactor(o.clip.z);
                float3 at=GetObjectToWorldMatrix()._m03_m13_m23;o.seed=_Seed<0?frac(dot(at,float3(.37,.11,.53))):_Seed;return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float t=_Time.y*_Shape.y;float2 p=float2(i.uv.x*_Shape.x+i.seed*7,i.uv.y);
                half v=i.uv.y;
                #define CLOUD(q) (SAMPLE_TEXTURE2D(_Map,sampler_Map,q).g-.5)
                // The air it burns in bends it more the higher it climbs, and it leans back along the ribbon.
                p.x+=v*v*.30+v*(CLOUD(p*float2(.8,.22)+float2(.1,-t*.55))*.55+CLOUD(p*float2(2.3,.5)+float2(.6,-t*1.05))*.20);
                // How high each tongue stands: broad ones, with thinner ones between them, always joined at the root.
                half high=.36+CLOUD(float2(p.x*.83,.13-t*.16))*.75+CLOUD(float2(p.x*2.9,.57-t*.31))*1.35;
                half left=1-v/max(high,.10);
                // Eaten into from the ends, so that it tears off in licks.
                half fire=smoothstep(0,_Shape.w,left+CLOUD(p*float2(3.1,.62)+float2(.3,-t*1.25))*_Shape.z*saturate(v*2.2));
                half root=exp(-v*13);
                half3 c=lerp(_Rim.rgb,_Body.rgb,fire*saturate(left*left*1.5))*fire*(.55+.9*saturate(.5+CLOUD(p*float2(4.6,.55)+float2(.8,-t*1.5))*1.6));c+=_Core.rgb*root*(.35+.65*saturate(high*1.4));
                half ends=smoothstep(_Ends.x,_Ends.y,i.uv.x)*(1-smoothstep(_Ends.z,_Ends.w,i.uv.x));
                c*=i.weight*ends*smoothstep(_Near.x,_Near.y,distance(i.at,GetCurrentViewPosition()))*_BaseColor.rgb*_BaseColor.a;
                // Far off it is lost in the air of the hall like anything else.
                return half4(MixFogColor(c,half3(0,0,0),i.fog),0);
            }
            ENDHLSL
        }
    }
}
