// Everything on a creature that has no body: fire in a furnace or a jaw, cold light behind a visor, smoke off a shadow, sparks, the shine that runs along a
// crystal. One sheet of ribbons to a creature (BeastFire.cs), drawn at once; what each is is written in its points. No picture is read: the
// shapes are noise and cells, one laid over another, cut in clean steps. Art/Bestiary/forge/fire.py draws the same thing for the films.
Shader "Dungeon/Beast Flame"
{
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+6" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Flame"
            Tags{"LightMode"="UniversalForward"}
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Input{float3 position:POSITION;float4 hue:COLOR;float4 uv:TEXCOORD0;};      // hue.a how much of it there is; uv: across, along, a number of its own, what it is + how long for its width / 100
            struct Vary{float4 clip:SV_POSITION;float4 uv:TEXCOORD0;half4 hue:TEXCOORD1;half fog:TEXCOORD2;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position);o.uv=i.uv;o.hue=i.hue;o.fog=ComputeFogFactor(o.clip.z);return o;}

            float Hash(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x*37.7);}
            float Noise(float2 p){float2 i=floor(p),f=p-i;f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
            float Cloud(float2 p){return Noise(p)*.57+Noise(p*2.03+7.1)*.29+Noise(p*4.1+3.7)*.14;}
            float Cells(float2 p){float2 i=floor(p),f=p-i;float d=4;for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 g=float2(x,y),h=float2(Hash(i+g),Hash(i+g+19.7));float2 r=g+h-f;d=min(d,dot(r,r));}return sqrt(d);}

            half4 Frag(Vary i):SV_Target
            {
                float t=_Time.y,x=i.uv.x,y=saturate(i.uv.y),seed=i.uv.z,kind=floor(i.uv.w),tall=frac(i.uv.w)*100;half3 hue=i.hue.rgb;half much=i.hue.a;half3 light=0;half cover=0;
                if(kind<1)
                {
                    // Fire. Torn upward: slow swells that lean it, quick cells that eat holes in it, thinner the higher it has got.
                    float2 q=float2(x*.75+seed*13.7,y*tall*.75-t*(2.1+seed*.7));
                    float lean=(Cloud(q*.8)-.5)*1.7*y,w=(1-pow(y,1.6))*smoothstep(-.12,.16,y)*.92+.04;
                    float d=1-abs(x+lean)/w+(Cloud(q*1.7)-.5)*1.15-Cells(q*2.1+float2(0,-t*.6))*.35*smoothstep(0,.5,y)-y*.35+.10;
                    half thin=smoothstep(.04,.16,d),full=smoothstep(.34,.46,d),hot=smoothstep(.70,.84,d)*(1-.6*y);
                    light=(hue*hue*.42*thin+hue*1.25*full+(hue*.6+.75)*1.5*hot)*much;cover=thin*.34*much;
                }
                else if(kind<2)
                {
                    // Smoke, or a shadow coming apart: dark, with its colour only where it is thinnest.
                    float2 q=float2(x*.8+seed*9.1,y*tall*.5-t*(.55+seed*.3));
                    float lean=(Cloud(q*.7)-.5)*1.5*y,w=.45+.5*y;
                    float d=(1-abs(x+lean)/w)*1.1+(Cloud(q*1.6)-.5)*1.3-Cells(q*1.5)*.3-y*.25;
                    half thick=smoothstep(.05,.62,d)*smoothstep(0,.12,y)*(1-smoothstep(.55,1,y)),rim=smoothstep(.04,.16,d)*(1-smoothstep(.16,.42,d))*(1-y)*smoothstep(0,.12,y);
                    light=((hue*.030+.008)*thick*(.6+.8*Cloud(q*2.2))+hue*rim*pow(1-y,3)*.45)*much;cover=thick*.72*much;
                }
                else if(kind<3)
                {
                    // A light turning on itself inside something hollow.
                    float2 p=float2(x,y*2-1);float r=length(p),a=atan2(p.y,p.x)+r*3.2-t*(.7+seed*.5);
                    float n=Cloud(float2(cos(a),sin(a))*(.8+r*1.6)+seed*7+float2(0,t*.3)),c=Cells(float2(cos(a),sin(a))*(1.2+r*2)+seed*5-t*.4);
                    float g=saturate(1-r);half swirl=smoothstep(.40,.58,n+g*.35-c*.14);
                    light=hue*(g*g*.55+swirl*g*1.1+pow(g,5)*1.6)*much;cover=0;
                }
                else if(kind<4)
                {
                    // A spark: a hot point and the short streak behind it.
                    float g=saturate(1-length(float2(x,y*2-1)));light=(hue*g*g*1.6+(hue*.4+.6)*pow(g,6)*3)*much;cover=0;
                }
                else
                {
                    // A glint: four thin rays and a point, there and gone.
                    float2 p=abs(float2(x,y*2-1));float g=exp(-p.x*20)*pow(saturate(1-p.y),2.2)+exp(-p.y*20)*pow(saturate(1-p.x),2.2)*.7+pow(saturate(1-length(p)*2.2),3);
                    light=(hue*.8+.35)*g*1.7*much;cover=0;
                }
                float back=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)),_ZBufferParams);half soft=saturate((back-i.clip.w)*14+.12)*saturate((i.clip.w-.25)*2);
                return half4(MixFogColor(light,half3(0,0,0),i.fog)*soft,cover*soft);
            }
            ENDHLSL
        }
    }
}
