// The throne hall of Kista (Art/ThroneHall): cut stone, worn paving, black basalt, bronze, velvet, leaded glass. One material
// draws it all; what a point is made of travels with its normal. Blocks, edges, wear and shade are in the mesh. How the
// braziers, the windows, the moon and the candles light every point was measured with everything standing in its place
// (Art/ThroneHall/light.py) and lies in one picture, read by the number of the point and the number of the piece.
//   Lamps with rendering layer 6 (0x20) are the hall's braziers: what stands between them and a stone is in the measurement.
Shader "Dungeon/RoyalStone"
{
    Properties
    {
        [NoScaleOffset] _Grain("Wall stone, paving, basalt, bronze",2DArray)=""{}
        [NoScaleOffset] _Weave("Velvet",2D)="gray"{}
        [NoScaleOffset][Normal] _WeaveN("Velvet relief",2D)="bump"{}
        [NoScaleOffset] _Banner("Banner",2D)="gray"{}
        [NoScaleOffset] _Carved("Armour of the stone kings",2DArray)="bump"{}
        [NoScaleOffset] _Round("The hall all round",Cube)="black"{}
        [NoScaleOffset] _Light("Measured light",2D)="black"{}
        _Tops("Full scale of the measured light",Vector)=(1,1,1,1)
        _Relief("Relief",Range(0,3))=1
        _Shine("Reflections",Range(0,3))=1
        _Glow("Glass",Range(0,6))=1.5
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True"}
        LOD 300
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tops;
            half _Relief,_Shine,_Glow;
        CBUFFER_END
        #define STONE 0
        #define SLAB 1
        #define BASALT 2
        #define BRONZE 3
        #define VELVET 4
        #define GLASS 5
        #define IRON 6
        #define COAL 7
        #define THREAD 8
        #define BANNER 9
        #define CARVED 10
        #define WEB 11
        uint Kind(float w){return (uint)(w*100+.5);}
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags{"LightMode"="UniversalForward"}
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D_ARRAY(_Grain);SAMPLER(sampler_Grain);TEXTURE2D(_Weave);SAMPLER(sampler_Weave);TEXTURE2D(_WeaveN);TEXTURE2D(_Banner);SAMPLER(sampler_Banner);TEXTURE2D_ARRAY(_Carved);SAMPLER(sampler_Carved);
            TEXTURECUBE(_Round);SAMPLER(sampler_Round);TEXTURE2D(_Light);
            // Set by ThroneHall: the way from the world into the hall; its fires (brightness, flare, how much more light the stone
            // gives back than was measured, how much brighter than a common brazier); what colour its lights are.
            float4 _HallX,_HallY,_HallZ;
            float4 _HallFire;
            half4 _HallFlame,_HallMoon,_HallCandle;
            // Who stands in the hall: the middle of each, in the hall's own axes, and half their height.
            float4 _HallBodies[6];float _HallBodyCount;
            // How much of the light that comes from there (a cone, wide as the tangent of its half angle) they keep off. Each is taken
            // as an egg, .4 as wide as it is tall; drawn out to a ball, the ray's nearest pass by it says how much of the cone is covered.
            half Bodies(float3 room,float3 way,half wide)
            {
                half left=1;
                [loop] for(int k=0;k<(int)_HallBodyCount;k++)
                {
                    float big=_HallBodies[k].w*.46;float3 to=_HallBodies[k].xyz-room;
                    [branch] if(dot(to,to)<200)
                    {
                        to.y*=.4;float3 w=normalize(way*float3(1,.4,1));float t=dot(to,w);float past=sqrt(max(0,dot(to,to)-t*t)),cone=max(.04,t*wide);
                        left*=1-(t>0?saturate((big+cone-past)/(2*min(big,cone)))*min(1,big*big/(cone*cone)):0)*smoothstep(0,big,t);
                    }
                }
                return 1-left;
            }

            struct Input{float4 position:POSITION;float4 normal:NORMAL;float2 uv:TEXCOORD0;half4 paint:COLOR;uint id:SV_VertexID;};
            struct Vary
            {
                float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 at:TEXCOORD1;half3 normal:TEXCOORD2;half4 paint:TEXCOORD3;half4 light:TEXCOORD4;
                float3 own:TEXCOORD5;half fog:TEXCOORD6;nointerpolation uint kind:TEXCOORD7;
            };
            Vary Vert(Input i)
            {
                Vary o=(Vary)0;o.at=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(o.at);o.normal=TransformObjectToWorldNormal(i.normal.xyz);
                o.uv=i.uv;o.paint=i.paint;o.own=i.position.xyz;o.kind=Kind(i.normal.w);
                uint k=unity_RendererUserValue+i.id;o.light=LOAD_TEXTURE2D_LOD(_Light,int2(k&2047,k>>11),0);
                #if !defined(_FOG_FRAGMENT)
                    o.fog=ComputeFogFactor(o.clip.z);
                #endif
                return o;
            }

            // Colour and smoothness; metal, tiles per metre, which picture, relief.
            static const half4 BASE[12]={
                half4(.330,.326,.316,.17),half4(.235,.236,.242,.36),half4(.112,.120,.138,.70),half4(.265,.180,.092,.62),half4(.018,.030,.095,.10),
                half4(.02,.02,.03,.6),half4(.095,.095,.10,.46),half4(.018,.018,.020,.2),half4(.50,.37,.17,.45),half4(.055,.095,.270,.10),half4(.345,.338,.322,.20),half4(.335,.328,.312,.14)};
            static const half4 MAKE[12]={
                half4(0,.769,0,1),half4(0,.625,1,1),half4(0,.625,2,1),half4(1,1.25,3,1),half4(0,1,0,0),
                half4(0,1,0,0),half4(.85,1.25,3,1.3),half4(0,2,1,1.6),half4(.55,1.25,3,.4),half4(0,1,0,0),half4(0,1.1,0,.55),half4(0,.769,0,1)};

            // Crisp turned edges must not sparkle at a distance.
            half Settle(half smooth,half3 n){half3 a=ddx(n),b=ddy(n);half v=min(.22,.32*(dot(a,a)+dot(b,b)));half r=1-smooth;r*=r;return 1-sqrt(sqrt(saturate(r*r+v)));}
            half3 Lamp(Light l,BRDFData b,BRDFData broad,half3 n,half3 v,half seen,half near)
            {
                if((l.layerMask&0x40)!=0)return 0;   // the sheen on the king, for him alone
                bool own=(l.layerMask&0x20)!=0;half a=(own?min(l.distanceAttenuation,near)*seen:l.distanceAttenuation)*l.shadowAttenuation;half nl=saturate(dot(n,l.direction));
                half3 f=own?broad.diffuse+broad.specular*DirectBRDFSpecular(broad,n,l.direction,v):b.diffuse+b.specular*DirectBRDFSpecular(b,n,l.direction,v);
                return f*l.color*(a*nl);
            }
            // The fires of the passage burn beyond the great doors: they shine in as far as those stand open, and only through the arch.
            half Through(uint k,float3 room)
            {
                #if USE_CLUSTER_LIGHT_LOOP
                    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                        float4 p=_AdditionalLightsBuffer[k].position;
                    #else
                        float4 p=_AdditionalLightsPosition[k];
                    #endif
                    float3 l=float3(dot(_HallX,float4(p.xyz,1)),dot(_HallY,float4(p.xyz,1)),dot(_HallZ,float4(p.xyz,1)));
                    if(l.z>-29.95 || room.z<-29.43 || p.w==0)return 1;
                    float2 q=lerp(l.xy,room.xy,(-29.95-l.z)/(room.z-l.z));half wide=min(2.42,4.1*_HallMoon.w);
                    return smoothstep(-.05,.12,wide-abs(q.x))*smoothstep(-.08,.15,3.55+2.15*sqrt(saturate(1-q.x*q.x/5.86))-q.y);
                #else
                    return 1;
                #endif
            }
            half Panes(float2 q,out half shade,out float2 id)
            {
                // Lozenges of glass in lead.
                float2 d=float2(q.x/.19+q.y/.29,q.x/.19-q.y/.29);id=floor(d);float2 f=abs(frac(d)-.5),w=max(fwidth(d),1e-4);
                half2 lead=smoothstep(.455-w,.455+w,f);half fine=saturate(1.6-max(w.x,w.y)*2.2);
                shade=frac(sin(dot(id,float2(12.9898,78.233)))*43758.5453);return lerp(.80,1-max(lead.x,lead.y),fine);
            }

            half4 Frag(Vary i):SV_Target
            {
                uint kind=i.kind;half3 plain=normalize(i.normal);half3 v=GetWorldSpaceNormalizeViewDir(i.at);
                float4 at=float4(i.at,1);float3 room=float3(dot(_HallX,at),dot(_HallY,at),dot(_HallZ,at));
                half worn=i.paint.r,wide=i.paint.g,tone=i.paint.b-.5,near=i.paint.a;
                half seen=i.light.r;half3 got=i.light.gba*i.light.gba*_Tops.yzw;
                half4 make=MAKE[kind],look=BASE[kind];half3 base=look.rgb;half smooth=look.a,metal=make.x;half3 glow=0;

                // The stone kings: which way their armour faces, and how deep it lies, from a picture of the harness they were carved after.
                float2 skin=i.uv;half fold=1;half3 even=plain;
                [branch] if(kind==CARVED)
                {
                    float slice=floor(i.uv.x*.5);half4 t=SAMPLE_TEXTURE2D_ARRAY_GRAD(_Carved,sampler_Carved,float2(i.uv.x-2*slice,i.uv.y),slice,ddx(i.uv),ddy(i.uv));
                    plain=normalize(TransformObjectToWorldNormal(t.xyz*2-1));fold=t.a;near*=lerp(.35,1,fold);skin=i.own.xz+i.own.y*float2(.55,.83);
                }
                // The surface's own small relief: red and green its lean, blue its height, alpha a slow mottling.
                float2 uv=skin*make.y,ux=ddx(uv),uy=ddy(uv);half4 g=SAMPLE_TEXTURE2D_ARRAY_GRAD(_Grain,sampler_Grain,uv,make.z,ux,uy);half2 lean=(g.rg*2-1)*make.w*_Relief;
                // The webs of the vaults: level courses of small stones, drawn, for nobody comes nearer than a few metres.
                half joint=0;
                [branch] if(kind==WEB)
                {
                    float2 w=max(fwidth(i.uv),1e-4);float row=floor(i.uv.y/.34);float2 c=float2(i.uv.x/.78+frac(sin(row*12.9898)*43758.5453)*.7+.5*fmod(row,2),i.uv.y/.34),f=frac(c)-.5;float2 cell=floor(c);
                    float2 far=(.5-abs(f))*float2(.78,.34);half2 cut=saturate((.008+.5*w-far)/w)*saturate(.022/w);joint=max(cut.x,cut.y);
                    half2 turn=smoothstep(.030,.004,far)*sign(f)*saturate(.05/w);lean+=turn*.42;
                    tone+=(frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453)-.5)*.62;
                }
                [branch] if(kind==VELVET)
                {
                    float2 w=i.uv/.34;half4 t=SAMPLE_TEXTURE2D_GRAD(_Weave,sampler_Weave,w,ddx(i.uv)/.34,ddy(i.uv)/.34);half3 b=UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_WeaveN,sampler_Weave,w,ddx(i.uv)/.34,ddy(i.uv)/.34));lean=b.xy*.8;
                    base*=(.75+.5*t.r)*lerp(.45,1.1,t.g);half bald=saturate(worn*1.3+(t.a-.5)*.5-.55);base=lerp(base,half3(.085,.080,.075)*(.7+.6*t.r),bald*.8);
                }
                else if(kind==BANNER)
                {
                    bool back=i.uv.x>1.5;float2 w=float2(back?i.uv.x-2:i.uv.x,1-i.uv.y);half4 t=SAMPLE_TEXTURE2D_GRAD(_Banner,sampler_Banner,w,ddx(i.uv)*half2(1,-1),ddy(i.uv)*half2(1,-1));
                    lean=(t.rg*2-1)*half2(1,1);half gold=t.b*(back?.35:1);base*=1+t.a*.55;base*=lerp(1.05,.62,saturate(i.uv.y));
                    // Gold thread that has lost half its shine.
                    base=lerp(base,half3(.46,.335,.150)*(.75+.5*g.b),gold);metal=gold*.55;smooth=lerp(smooth,.46,gold);
                    half frayed=saturate(worn*1.4-.35);base=lerp(base,half3(.10,.105,.12),frayed*.6*(1-gold));
                }

                // How weather, feet and hands have changed it. Slow changes are read from the room, so they run on over the joints.
                half3 an=abs(plain);float2 q=room.xz+room.y*float2(.61,.47),fall=float2(room.x+room.z,room.y);
                half slow=SAMPLE_TEXTURE2D_ARRAY_LOD(_Grain,sampler_Grain,q*.105,0,3.5).a;half open=near*lerp(.55,1,wide);
                half crumb=g.b-.5;
                [branch] if(kind<=BASALT || kind>=CARVED)
                {
                    bool pale=kind!=BASALT;
                    // No two blocks came from the same bed.
                    base*=1+tone*(pale?.46:.5);base*=lerp(half3(1.035,1,.945),half3(.955,.995,1.05),saturate(tone*1.3+.5+(slow-.5)*.4));
                    base*=1+(g.a-.5)*(pale?.20:.14)+(slow-.5)*(pale?.26:.12)+crumb*(pale?.42:.25);
                    // Rain has come in through the vault for centuries and run down the walls; damp climbs from the floor.
                    half wall=1-smoothstep(.45,.8,an.y);
                    half run=SAMPLE_TEXTURE2D_ARRAY_LOD(_Grain,sampler_Grain,float2(fall.x*.42,fall.y*.028+.31),0,2.5).a;
                    base*=1-joint*.72;
                    if(kind==STONE || kind>=CARVED)
                    {
                        base*=lerp(1,.66,smoothstep(.60,.92,run)*wall*smoothstep(.2,3,room.y));
                        half damp=wall*smoothstep(1.7,.0,room.y+(slow-.5)*1.6);base*=lerp(1,.62,damp);smooth+=damp*.10;
                    }
                    // Edges rubbed to fresh stone, and dirt where no hand or foot comes.
                    half edge=saturate((worn*1.25+crumb*.7-.42)*2.);base=lerp(base,pale?base*1.35+.030:half3(.135,.140,.150),edge*(pale?.65:.75));smooth=lerp(smooth,.22,edge*.8);
                    half dirt=saturate((1-near)*1.15+(.5-g.b)*.35-.16);base*=lerp(half3(1,1,1),half3(.34,.31,.28),dirt);smooth=lerp(smooth,.10,dirt);
                    if(kind==SLAB || kind==BASALT)
                    {
                        // The way to the throne is worn smooth; along the walls it lies under dust.
                        half walked=saturate(1.25-abs(room.x)*.085)*saturate(1.4-dirt);half low=saturate(g.a*1.2-.15+(slow-.5)*.5);
                        smooth+=pale?walked*(1-low)*.34:-(1-walked)*.16-low*.07;half dust=saturate((1-walked)*1.1+low*(pale?.25:.10)-.12)*smoothstep(.6,.95,plain.y);
                        base=lerp(base,half3(.150,.146,.140)*(.8+.4*g.b),dust*(pale?.45:.62));smooth=lerp(smooth,.13,dust*.75);
                    }
                    else
                    {
                        half dust=smoothstep(.70,.97,plain.y)*saturate(.55+(slow-.5)*1.4+crumb);base=lerp(base,half3(.235,.228,.215),dust*.62);smooth=lerp(smooth,.06,dust);
                    }
                }
                else if(kind==BRONZE || kind==IRON)
                {
                    base*=1+tone*.35+(slow-.5)*.3;smooth+=(slow-.5)*.12+tone*.06;
                    half edge=saturate((worn*1.2+crumb*.8-.50)*2.2);base=lerp(base,kind==BRONZE?half3(.56,.41,.22):half3(.24,.24,.25),edge*.8);smooth=lerp(smooth,.70,edge*.6);
                    // Green where water stands, brown everywhere else.
                    half old=saturate((1-near)*1.7+(g.a-.5)*1.15+(slow-.5)*.5-.12)*(1-edge);old*=old*(3-2*old);
                    base=lerp(base,kind==BRONZE?lerp(half3(.060,.050,.040),half3(.085,.150,.125),saturate(g.a*1.5-.35)):half3(.075,.048,.034),old*.85);metal*=1-old*.85;smooth=lerp(smooth,.20,old);
                }
                else if(kind==THREAD)
                {
                    // Candle wax, by its tone; else gold thread.
                    half wax=step(.3,tone);base=lerp(base,half3(.60,.53,.40),wax);metal*=1-wax;smooth=lerp(smooth,.40,wax);glow+=_HallCandle.rgb*wax*.16;
                }
                else if(kind==COAL)
                {
                    half crack=saturate((.62-g.b)*2.4+(g.a-.5)*1.2)*saturate(1.2-near*.4);glow+=(_HallFlame.rgb*1.6+half3(.10,.22,.18))*crack*crack*_HallFire.x*.55;
                }
                else if(kind==GLASS)
                {
                    float2 w=an.x>.5?i.own.zy:i.own.xy;half shade;float2 id;half clear=Panes(w,shade,id);
                    half3 tint=lerp(half3(.86,.94,1.05),half3(1.10,1.02,.94),shade*shade);half dull=lerp(.62,1.12,frac(shade*7.31));
                    // The great window over the throne: the crown and its twelve rays, in old gold glass.
                    [branch] if(worn>.9 && abs(room.x)<1.7 && room.z>29)
                    {
                        float2 e=float2(room.x*.70/1.52+.5,1-(1.62-(room.y-14.6)*.70)/5.4);half gold=SAMPLE_TEXTURE2D_LOD(_Banner,sampler_Banner,e,0).b*step(1.2,(1-e.y)*5.4*0+2);
                        tint=lerp(tint,half3(2.3,1.05,.20),gold*.96);
                    }
                    glow=_HallMoon.rgb*worn*_Glow*clear*tint*dull+_HallMoon.rgb*worn*.05;base=.012;smooth=.35;
                }

                // Relief onto the surface. The way of the texture is found from how it changes over the screen.
                float3 px=ddx(i.at),py=ddy(i.at);float3 a1=cross(py,plain),a2=cross(plain,px);float2 du=ddx(skin),dv=ddy(skin);
                float3 tx=a1*du.x+a2*dv.x,ty=a1*du.y+a2*dv.y;float big=max(dot(tx,tx),dot(ty,ty));half3 n=plain;
                if(big>1e-20){float k=rsqrt(big);n=normalize(plain*sqrt(saturate(1-dot(lean,lean)))+(half3)(tx*k)*lean.x+(half3)(ty*k)*lean.y);}

                smooth=Settle(saturate(smooth),n);half alpha=1;
                BRDFData b,broad;InitializeBRDFData(base,metal,half3(0,0,0),smooth,alpha,b);InitializeBRDFData(base,metal,half3(0,0,0),max(.02,smooth-.10*smooth),alpha,broad);

                InputData inputData=(InputData)0;inputData.positionWS=i.at;inputData.positionCS=i.clip;inputData.normalWS=n;inputData.viewDirectionWS=v;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);inputData.shadowMask=half4(1,1,1,1);
                inputData.fogCoord=InitializeInputDataFog(float4(i.at,1),i.fog);
                half4 mask=half4(1,1,1,1);AmbientOcclusionFactor ao;ao.directAmbientOcclusion=1;ao.indirectAmbientOcclusion=1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    // The stones' own shade is measured. What the screen adds is the shade of whoever stands there.
                    ao=GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);half known=max(.25,lerp(1,wide*near,.75));ao.indirectAmbientOcclusion=saturate(ao.indirectAmbientOcclusion/known);ao.directAmbientOcclusion=saturate(ao.directAmbientOcclusion/known);
                #endif

                // Light that comes off the other stones, down from the windows and up from the candles.
                // It was measured on the plain shape. Fires and candles burn low and throw it up out of the middle of the hall, the windows
                // send it down: so it models what the measurement did not know, the tooling of a stone and the armour of a king.
                half3 inward=-_HallX.xyz*clamp(room.x*.09,-.5,.5),rise=normalize(even*(1+.8*an.y)+half3(0,-.8,0)+inward),sink=normalize(even*(1+.8*an.y)+half3(0,.8,0)+inward);
                half warm=saturate(dot(n,rise))/max(.3,dot(even,rise)),cool=saturate(dot(n,sink))/max(.3,dot(even,sink)),wax=warm;
                [branch] if(kind==CARVED)
                {
                    // Two groups of candles stand at his feet.
                    half2 with=.10,was=.10;
                    for(int s=0;s<2;s++){float3 d=TransformObjectToWorld(float3(s?.58:-.62,1.42,-.73))-i.at;float r2=max(.12,dot(d,d));d*=rsqrt(r2);with[s]+=saturate(dot(n,d))/r2;was[s]+=saturate(dot(even,d))/r2;}
                    wax=min(2.4,(with.x+with.y)/(was.x+was.y));
                }
                // Whoever stands in the hall keeps the windows' light from the stones behind him.
                got.y*=1-.92*Bodies(room,normalize(float3(0,14.5,29.5)-room),.12);
                half fires=_HallFire.x*_HallFire.w*_HallFire.z;half3 round_=(got.x*fires*warm*_HallFlame.rgb+got.y*_HallFire.z*1.7*cool*_HallMoon.rgb+got.z*wax*_HallCandle.rgb)*lerp(.12,1,fold);
                // Outside the doors nothing was measured: there it is as dark as the rest of the ruins.
                half away=step(room.z,-29.45)*saturate(.5-2*dot(n,_HallZ.xyz));round_+=away*lerp(unity_AmbientEquator.rgb,n.y>0?unity_AmbientSky.rgb:unity_AmbientGround.rgb,abs(n.y));
                half3 c=round_*(b.diffuse+b.specular*.5)*ao.indirectAmbientOcclusion;
                // What polished things mirror.
                half nv=saturate(dot(n,v));half3 r=reflect(-v,n);float3 way=float3(dot(_HallX.xyz,r),dot(_HallY.xyz,r),dot(_HallZ.xyz,r));
                float3 t=max((float3(-19.6,0,-29.6)-room)/way,(float3(19.6,24,29.6)-room)/way);float3 hit=room+way*min(t.x,min(t.y,t.z))-float3(0,2.4,-2);
                half rough=b.perceptualRoughness;half hide_=1-.92*Bodies(room,normalize(way),.03+rough*.6);half2 m=SAMPLE_TEXTURECUBE_LOD(_Round,sampler_Round,hit,rough*5).rg;
                half hide=saturate(pow(nv+open,exp2(-16*b.roughness-1))-1+open)*hide_;half fresnel=Pow4(1-nv);
                c+=(m.r*fires*_HallFlame.rgb+m.g*_HallFire.z*1.2*_HallMoon.rgb)*EnvironmentBRDFSpecular(b,fresnel)*hide*ao.indirectAmbientOcclusion*_Shine;

                half3 sum=0;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount=GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for(uint k=0;k<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);k++)sum+=Lamp(GetAdditionalLight(k,inputData,mask,ao),b,broad,n,v,seen,kind==BRONZE?.24:.62);
                    #endif
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        sum+=Through(lightIndex,room)*Lamp(GetAdditionalLight(lightIndex,inputData,mask,ao),b,broad,n,v,seen,kind==BRONZE?.24:.62);
                    LIGHT_LOOP_END
                #endif
                c+=sum*lerp(1,near,.35)*lerp(.4,1,fold)+glow;
                c=MixFog(c,inputData.fogCoord);
                return half4(c,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection,_LightPosition;
            struct Input{float4 position:POSITION;float4 normal:NORMAL;};
            float4 Vert(Input i):SV_POSITION
            {
                float3 p=TransformObjectToWorld(i.position.xyz),n=TransformObjectToWorldNormal(i.normal.xyz);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                float4 o=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,l)));
                return Kind(i.normal.w)==GLASS?float4(0,0,0,-1):o;
            }
            half4 Frag():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode"="DepthOnly"}
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p:POSITION):SV_POSITION{return TransformWorldToHClip(TransformObjectToWorld(p.xyz));}
            half Frag(float4 p:SV_POSITION):SV_Target{return p.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode"="DepthNormals"}
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input{float4 position:POSITION;float3 normal:NORMAL;};
            struct Vary{float4 clip:SV_POSITION;half3 normal:TEXCOORD0;};
            Vary Vert(Input i){Vary o;o.clip=TransformWorldToHClip(TransformObjectToWorld(i.position.xyz));o.normal=TransformObjectToWorldNormal(i.normal);return o;}
            void Frag(Vary i,out half4 normal:SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                ,out uint layers:SV_Target1
            #endif
            )
            {
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 q=saturate(PackNormalOctQuadEncode(normalize(i.normal))*.5+.5);normal=half4(PackFloat2To888(q),0);
                #else
                    normal=half4(NormalizeNormalPerPixel(i.normal),0);
                #endif
                #ifdef _WRITE_RENDERING_LAYERS
                    layers=EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
