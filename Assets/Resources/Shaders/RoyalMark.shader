// What the Sovereign's arts write on the floor. A mark is a box of light: for every point of stone the eye sees inside it,
// this works out how far that point lies from the mark's border, lays a burning line there, and lights what is beside the
// line from it, each stone by the way its own surface turns. So a mark lies over joints, steps and rubble as light does.
// RoyalFire.cs sets what it is and how far it has come.
Shader "Dungeon/Royal Mark"
{
    Properties
    {
        [HDR] _Hot("In the line",Color)=(1.0,2.3,3.3,1)
        [HDR] _Body("On the stone",Color)=(.10,.46,1.7,1)
        [NoScaleOffset] _Map("Clouds (green)",2D)="gray"{}
        _Form("0 round, 1 lozenge, 2 straight, 3 ring, 4 way out, 5 seam; half width; half length; the closing line's size",Vector)=(0,1,1,0)
        _Power("Border, closing line, within, second border",Vector)=(1,0,.3,0)
        _More("Second border (seam: 1 on a level floor); gap: direction, half width; how far it has cracked",Vector)=(0,0,0,0)
        _Flow("Runs along it, metres a second; thickness of the lines; heart; strength of its cracks",Vector)=(0,1,0,0)
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Mark"
            Tags{"LightMode"="UniversalForward"}
            Blend One One ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot,_Body;float4 _Form,_Power,_More,_Flow;
            CBUFFER_END
            struct Input{float4 position:POSITION;};
            struct Vary{float4 clip:SV_POSITION;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position.xyz);return o;}
            // How a break runs through stone: straight for a hand's breadth, then off at an angle.
            float Zig(float y,float s){float i=floor(y),f=y-i;float2 h=frac(sin(float2(i,i+1)*127.1+s)*43758.5453);return lerp(h.x,h.y,f)-.5;}
            // How far from the border, in metres: less than nothing within it.
            float Edge(float2 p,float a,float b)
            {
                int form=(int)(_Form.x+.5);
                if(form==1)return (abs(p.x)+abs(p.y)-a)*.70711;
                if(form==2){float2 q=abs(p)-float2(a,b);return length(max(q,0))+min(max(q.x,q.y),0);}
                if(form==4){float turn=atan2(p.x,p.y)-_More.y;turn-=6.28319*round(turn/6.28319);return (abs(turn)-_More.z)*length(p);}
                if(form==5)return max(abs(p.x+Zig(p.y*1.9,3)*.30+Zig(p.y*6.1,7)*.09)-a,abs(p.y)-b);
                return length(p)-a;
            }
            // Where a ring is broken: 1 on the ring, 0 in its gap.
            half Whole(float2 p)
            {
                if(_More.z<=0 || _Form.x>3.5)return 1;
                float turn=atan2(p.x,p.y)-_More.y;turn-=6.28319*round(turn/6.28319);return smoothstep(-.05,.16,(abs(turn)-_More.z)*length(p));
            }
            float2 Cell(float2 c){return frac(sin(float2(dot(c,float2(127.1,311.7)),dot(c,float2(269.5,183.3))))*43758.5453);}
            // How far the nearest break of a floor that has cracked into pieces.
            float Break(float2 p)
            {
                float2 n=floor(p),f=p-n,near=0;float least=8;
                [loop] for(int j=-1;j<=1;j++)[loop] for(int i=-1;i<=1;i++){float2 r=float2(i,j)+Cell(n+float2(i,j))*.84+.08-f;float d=dot(r,r);if(d<least){least=d;near=r;}}
                least=8;
                [loop] for(int k=-1;k<=1;k++)[loop] for(int m=-1;m<=1;m++){float2 r=float2(m,k)+Cell(n+float2(m,k))*.84+.08-f,w=r-near;if(dot(w,w)>1e-4)least=min(least,dot(.5*(near+r),normalize(w)));}
                return least;
            }
            half Line(float d,float w){float k=d/w;return exp(-k*k);}
            half4 Frag(Vary i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 at=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP),own=TransformWorldToObject(at);
                if(any(abs(own)>1))discard;
                float4x4 m=GetObjectToWorldMatrix();float3 X=m._m00_m10_m20,Y=m._m01_m11_m21,Z=m._m02_m12_m22;float3 wide=float3(length(X),length(Y),length(Z));X/=wide.x;Z/=wide.z;
                float2 p=own.xz*wide.xz;float up=own.y*wide.y;
                float d=Edge(p,_Form.y,_Form.z);float2 g=float2(Edge(p+float2(.02,0),_Form.y,_Form.z)-d,Edge(p+float2(0,.02),_Form.y,_Form.z)-d)*50;
                float3 eye=at-GetCurrentViewPosition();float away=length(eye);
                // A line is never thinner than the eye can hold steady.
                float dot_=away*2/(_ScreenParams.y*abs(UNITY_MATRIX_P._m11))/max(.3,abs(eye.y)/away)*.62,thin=.016*_Flow.y,w=max(thin,dot_);half kept=sqrt(thin/w);
                float lod=log2(max(1,away*.3)),t=_Time.y;
                #define CLOUD(q) (SAMPLE_TEXTURE2D_LOD(_Map,sampler_Map,q,lod).g-.5)
                float2 run=float2(0,t*_Flow.x);float c1=CLOUD(p*.19+float2(t*.021,-t*.034)-run*.19),c2=CLOUD(p*.43+float2(-t*.052,t*.03)-run*.43);
                // It smoulders: broad slow clouds, and finer ones that tear them. Where two of them meet, a thread of fire creeps
                // over the stone.
                half burn=saturate(.55+c1*1.9+c2*1.5);float2 creep=p+float2(c2,c1)*.9;float c3=CLOUD(creep*.31+float2(-t*.017,t*.025)-run*.31),c4=CLOUD(creep*.77+float2(t*.04,.37)-run*.77);
                half vein=Line(c1*1.3+c3+c4*.45,.045+.02*saturate(lod*.5));half ember=.05+.34*burn*burn+1.35*vein*(.35+burn);
                half3 n=normalize(SampleSceneNormals(uv));half whole=Whole(p);
                // The line burns a finger above the stone and is a lamp to whatever lies near it.
                float3 to=-(X*g.x+Z*g.y)*d;to.y+=.05-(_Form.x>4.5?_More.x*up:up);float far=length(to);half beside=saturate(dot(n,to/max(far,1e-3))*1.15-.02)*.082/(far+.05);
                // Whoever stands in it is lit by it, but it is written on the stone and not on his boots.
                half level=saturate(n.y*1.6-.35),lies=smoothstep(.45,.80,n.y);
                if(_Form.x>4.5 && _More.x>0){half low=saturate(1.5-abs(up)*7);level*=low;lies*=low;}
                half line_=Line(d,w)*(.16+1.30*burn)*kept*whole*lies;
                half within=smoothstep(.02,-.10,d)*lerp(.40,1,exp(min(d,0)*1.7))*ember*level;
                if(_Form.x>2.5 && _Form.x<3.5)within=(d<0?exp(d*1.7):0)*(ember+.30*burn)*level*whole;
                if(_Form.x>3.5){float r=length(p);half span=smoothstep(_Form.y-.3,_Form.y+.3,r)*smoothstep(_Form.z+.6,_Form.z-.6,r);line_*=span;beside*=span;within*=span;}
                if(_Flow.x>0){half streak=saturate(CLOUD(float2(p.x*.62,p.y*.055-t*_Flow.x*.075))*3.1+.15);within*=.35+1.9*streak;}
                half3 e=_Hot.rgb*(line_*_Power.x)+_Body.rgb*(beside*_Power.x*whole+within*_Power.z);
                if(_Power.y>0){float a=Edge(p,_Form.y*_Form.w,_Form.z*_Form.w);e+=(_Hot.rgb*Line(a,w*.85)*kept*lies*(.25+1.1*burn)+_Body.rgb*(.10*exp(-abs(a)*9)*level))*_Power.y;}
                if(_Power.w>0){float a=length(p)-_More.x;e+=(_Hot.rgb*Line(a,w*.7)*kept*lies*(.2+burn)+_Body.rgb*(.10*exp(-abs(a)*8)*level))*_Power.w;}
                if(_Flow.z>0){float a=(abs(p.x)+abs(p.y)-_Flow.z)*.70711;e+=(_Hot.rgb*Line(a,w*.8)*kept*lies*(.3+.8*burn)+_Body.rgb*(smoothstep(.02,-.05,a)*(.25+burn)*level))*_Power.x;}
                if(_Flow.w>0)
                {
                    // The light works outwards through the stone from the middle: a net of breaks, wider as they near their time.
                    float often=clamp(2.7/_Form.y,.7,2.6);float2 q=p*often+float2(c1,c2)*.55;float b=Break(q)/often,come=saturate((_More.w*1.3-length(p)/(_Form.y*1.42))*3.2)*step(d,.02);
                    if(_Form.x>4.5)come=saturate(1.05-abs(p.x)*2.3)*saturate(1.6-abs(p.x)*4*(.5+burn))*step(d,.6)*step(abs(p.y),_Form.z);
                    float slit=max(dot_*.8,thin*(.35+.55*_More.w));half held=min(1,thin/slit);e+=(_Hot.rgb*(Line(b,slit)*come*held*lies*(.25+burn))+_Body.rgb*(.024/(b+.03)*come*level*(.3+burn)))*_Flow.w;
                }
                e*=smoothstep(1,.6,abs(own.y));
                return half4(MixFogColor(e,half3(0,0,0),ComputeFogFactor(TransformWorldToHClip(at).z)),0);
            }
            ENDHLSL
        }
    }
}
