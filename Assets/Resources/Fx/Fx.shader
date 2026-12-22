// Every particle of the effect book (FxBook.json, drawn by Assets/Scripts/Fx.cs). The sheets hold data, not colour:
//   R lit from above   G lit from below, or the hot core of a small shape   B heat   A shape
// so one flame is amber in the outer halls, crimson in the deep and azure by the throne, and one puff is stone dust or soot.
// _Look: 0 lit matter (its light is worked out on the CPU, at the place it was born, so dust never glows in the dark)
//        1 a glow   2 fire   3 ice   4 wet   5 a vapour that shines
// A shape fades where it meets the world and close to the eye, so no card is ever seen cutting a wall or filling the view.
Shader "Dungeon/Particles/Fx"
{
    Properties
    {
        [NoScaleOffset]_Sheet("Sheet",2D)="white"{}
        _Grid("Columns, rows, first cell, cells",Vector)=(8,8,0,64)
        _Look("Look",Float)=0
        _Film("Plays its frames over its life (1), round and round at so many a second (above 1), or holds one (0)",Float)=1
        _Gain("Brightness of what glows",Float)=1
        _Add("Light rather than matter",Range(0,1))=0
        _Soft("Fade against the world (1/m)",Float)=3
        _Near("Gone nearer than, whole beyond (m)",Vector)=(.18,.7,0,0)
        _Crisp("Edge",Float)=1
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Fx"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Grid,_Near;
            float _Look,_Film,_Gain,_Add,_Soft,_Crisp;
            CBUFFER_END
            TEXTURE2D(_Sheet);SAMPLER(sampler_Sheet);
            // uv, age (0..1), a number of the particle's own
            struct Attributes{float4 positionOS:POSITION;half4 color:COLOR;float4 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;half4 color:COLOR;float4 uv:TEXCOORD0;float2 eye:TEXCOORD1;};
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(w);
                float eye=-TransformWorldToView(w).z;
                // The same squared fog the rest of the place stands in.
                float f=unity_FogParams.x*eye;
                o.eye=float2(eye,exp2(-f*f));
                o.color=v.color;o.uv=v.uv;
                return o;
            }
            half4 Cell(float2 uv,float n)
            {
                float col=fmod(n,_Grid.x),row=floor(n/_Grid.x);
                float2 q=(float2(col,_Grid.y-1-row)+clamp(uv,.004,.996))/_Grid.xy;
                return SAMPLE_TEXTURE2D(_Sheet,sampler_Sheet,q);
            }
            half4 frag(Varyings i):SV_Target
            {
                float age=i.uv.z,own=i.uv.w;
                half4 s;
                if(_Film>0)
                {
                    float at=_Film>1?frac(own+_Time.y*_Film/_Grid.w)*_Grid.w:age*(_Grid.w-1.01);
                    float a=floor(at),b=_Film>1?fmod(a+1,_Grid.w):min(a+1,_Grid.w-1);
                    s=lerp(Cell(i.uv.xy,_Grid.z+a),Cell(i.uv.xy,_Grid.z+b),at-a);
                }
                else s=Cell(i.uv.xy,_Grid.z+floor(min(own*_Grid.w,_Grid.w-.01)));
                float2 suv=GetNormalizedScreenSpaceUV(i.positionCS);
                float gap=LinearEyeDepth(SampleSceneDepth(suv),_ZBufferParams)-i.eye.x;
                float fade=saturate(gap*_Soft)*saturate((i.eye.x-_Near.x)/max(.01,_Near.y-_Near.x));
                half3 tint=i.color.rgb;
                float shape=_Crisp>1.01?saturate((s.a-.5)*_Crisp+.5)*smoothstep(0,.12,s.a):s.a;
                float a=shape*i.color.a*fade;
                half3 c;float cover=1;
                if(_Look<.5)c=tint*(.30+.70*s.r);
                else if(_Look<1.5){c=lerp(tint,1,s.g*.72)*(.35+.65*s.g+.4*s.a)*_Gain;cover=1-_Add;}
                else if(_Look<2.5)
                {
                    // Deep at the edge, the fire's own colour in the body, nearly white at the heart; what has cooled is soot.
                    float h=s.b;
                    half3 deep=tint*tint*.55,hot=pow(saturate(tint)+.001,.40)*1.12;
                    half3 burn=lerp(deep,tint,smoothstep(.05,.42,h));burn=lerp(burn,hot,smoothstep(.50,.98,h));
                    float lit=smoothstep(.02,.22,h);
                    c=burn*_Gain*(.35+h*.95)*lit+half3(.013,.011,.011)*(.3+s.r)*(1-lit);
                    cover=1-_Add*lit;
                }
                else if(_Look<3.5)c=tint*(.35+.65*s.r)+lerp(tint,1,.5)*(s.g*.8+.12)*_Gain;
                else if(_Look<4.5)c=tint*(.55+.65*s.r)+half3(1,.9,.88)*s.g*.10*dot(tint,1);
                else{c=tint*(.25+.75*s.r)*_Gain;cover=1-_Add;}
                // Matter goes to the colour of the fog, light only goes out.
                float glow=(_Look>.5 && _Look<2.5) || _Look>4.5?1:0;
                c=lerp(unity_FogColor.rgb*(1-glow),c,i.eye.y);
                return half4(c*a,a*cover);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
