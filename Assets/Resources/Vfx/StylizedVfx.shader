// Stylised effect surface for spells and impacts. One simple layer; effects stack several.
// The pattern comes from VfxMasks.png, baked in Blender (Art/PhaseVIII/vfx.py): R cloud noise, G cells, B fine noise,
// all seamless. A noise or cell pattern is thresholded into a hard mask, the threshold moves with _Age so the shape burns
// in or dissolves, the mapping is rotated more toward the centre for swirls and slid over time for motion,
// and a second noise roughens the edges. Emission only; back faces take a contrasting colour.
Shader "Dungeon/StylizedVfx"
{
    Properties
    {
        [HDR]_Color("Colour",Color)=(1,1,1,1)
        [HDR]_CoreColor("Core colour",Color)=(1,1,1,1)
        [HDR]_BackColor("Back face colour",Color)=(.2,.2,.6,1)
        _Age("Age",Range(0,1))=0
        _Clock("Clock",Float)=0
        [NoScaleOffset]_Masks("Masks (R cloud, G cells, B fine)",2D)="gray"{}
        _Scale("Pattern scale",Vector)=(4,4,0,0)
        _Scroll("Mapping slide per second",Vector)=(0,0,0,0)
        _Wrapped("Tube mapping (no centring)",Float)=0
        _Swirl("Swirl toward centre (radians)",Float)=0
        _Spin("Spin per second (radians)",Float)=0
        _Rough("Edge roughness",Float)=.2
        _RoughScale("Roughness scale",Float)=2.3
        _Cells("Cells instead of noise",Range(0,1))=0
        _CutStart("Threshold at age 0",Float)=.2
        _CutEnd("Threshold at age 1",Float)=1.1
        _Soft("Edge softness",Float)=.02
        _Band("Core band",Float)=.26
        _Radial("Fade to rim",Range(0,1))=0
        _Ring("Ring (centre, width, on)",Vector)=(.8,.2,0,0)
        _Vertical("Fade (x toward top, y toward bottom)",Vector)=(0,0,0,0)
        _Opacity("Opacity",Range(0,1))=1
        _Additive("Additive",Range(0,1))=.6
        _Flip("Outside is the front face",Float)=0
        _Close("Gone when nearer the eye than this (m)",Float)=.35
        _Graze("Thins where it is seen edge-on",Range(0,1))=0
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Vfx"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color,_CoreColor,_BackColor;
            float4 _Scale,_Scroll,_Ring,_Vertical;
            float _Age,_Clock,_Wrapped,_Flip,_Swirl,_Spin,_Rough,_RoughScale,_Cells,_CutStart,_CutEnd,_Soft,_Band,_Radial,_Opacity,_Additive,_Graze,_Close;
            CBUFFER_END
            TEXTURE2D(_Masks);SAMPLER(sampler_Masks);
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 at:TEXCOORD1;float3 nor:TEXCOORD2;};
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w=TransformObjectToWorld(v.positionOS.xyz);
                o.at=TransformWorldToView(w);
                // The kit's shells are round about their own middle and its walls about their own axis: that is the normal, smooth
                // whatever the mesh's facets are.
                float3 mid=TransformObjectToWorld(_Wrapped>0?float3(0,v.positionOS.y,0):float3(0,0,0));
                o.nor=TransformWorldToView(w)-TransformWorldToView(mid);
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv;
                return o;
            }
            // The baked channels do not span 0..1; stretch each to its measured range.
            float Cloud(float2 q){return saturate((SAMPLE_TEXTURE2D(_Masks,sampler_Masks,q).r-.29)/.43);}
            float Cells(float2 q){return saturate((SAMPLE_TEXTURE2D(_Masks,sampler_Masks,q).g-.04)/.83);}
            float Fine(float2 q){return saturate((SAMPLE_TEXTURE2D(_Masks,sampler_Masks,q).b-.22)/.58);}
            half4 frag(Varyings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                // Centred mapping, so rotation turns the pattern about the middle.
                float2 p=i.uv-.5;
                float r=length(p)*2;
                float turn=_Swirl*saturate(1-r)+_Spin*_Clock;
                float s,c;sincos(turn,s,c);
                float2 swirled=float2(c*p.x-s*p.y,s*p.x+c*p.y);
                // A wrapped layer (a tube, a ribbon) keeps its own U so the seam closes. The masks hold about four features
                // across, so a scale of 4 is one pass of the texture.
                float2 q=((_Wrapped>0?i.uv:swirled)*_Scale.xy+_Scroll.xy*_Clock)*.25;
                q+=(Fine(q*_RoughScale+.37)-.5)*_Rough*.12;
                float v=lerp(Cloud(q),Cells(q),_Cells);
                float inside=step(r,1);
                float shape=lerp(1,saturate(1-r)*inside,_Radial);
                if(_Ring.z>0)shape*=saturate(1-abs(r-_Ring.x)/max(_Ring.y,.001))*inside;
                shape*=lerp(1,saturate(1-i.uv.y),_Vertical.x)*lerp(1,saturate(i.uv.y),_Vertical.y);
                v*=shape;
                float cut=lerp(_CutStart,_CutEnd,_Age);
                float mask=smoothstep(cut,cut+_Soft,v);
                float core=smoothstep(cut+_Band,cut+_Band+_Soft,v);
                half3 col=lerp(_Color.rgb,_CoreColor.rgb,core);
                // The kit comes out of Blender wound so that its outside is the back face here.
                bool outside=IS_FRONT_VFACE(face,_Flip>0,_Flip<=0);
                col=outside?col:_BackColor.rgb;
                float a=mask*_Color.a*_Opacity;
                // Nothing hangs a hand's breadth before the eye: a crown or a wall of wisps round the caster drew as one white
                // sheet over the view. And a standing sheet thins at its edges, as smoke does.
                a*=smoothstep(_Close*.3,_Close,-i.at.z);
                float face3=abs(dot(normalize(i.nor+1e-5),normalize(i.at)));
                a*=lerp(1,smoothstep(.08,.72,face3),_Graze);
                return half4(col*a,a*(1-_Additive*.55));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
