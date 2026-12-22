// The Last Sovereign's harness: blued and gilded plate, riveted mail, velvet and cut stone. The forms, edges and borders are
// in the mesh. What is rubbed bare, shaded or dusty is painted on its points (Art/Sovereign/bake.py), so broad plates stay
// clean and the marks sit where hands, straps and stone have been. His hall has no sky to mirror; polished metal here
// reflects the hall itself, as drawn in Hall() below: a dark floor, cold air, and tall slits of light between the piers.
Shader "Dungeon/Royal"
{
    Properties
    {
        [KeywordEnum(Metal,Mail,Cloth,Gem)] _Royal("Kind",Float)=0
        [MainColor] _BaseColor("Metal or dye",Color)=(.3,.4,.6,1)
        _Metallic("Metallic",Range(0,1))=1
        _Smoothness("Smoothness",Range(0,1))=.75
        _Hall("Reflection of the hall",Range(0,4))=1
        _Coat("Oil or wax over it",Range(0,1))=0
        [NoScaleOffset] _Map("Small marks",2D)="gray"{}
        [NoScaleOffset][Normal] _BumpMap("Relief",2D)="bump"{}
        _BumpScale("Relief strength",Range(0,2))=.5
        _Calm("Relief only where it is handled",Range(0,1))=0
        _Warm("How little of the hall's blue it takes",Range(0,1))=0
        _Tile("Metres across one tile",Vector)=(1,1,0,0)
        _WornColor("Bare metal",Color)=(.75,.77,.8,1)
        _WornSmooth("Bare metal smoothness",Range(0,1))=.6
        _Worn("Rubbed edges",Range(0,1))=1
        _TarnishColor("Tarnish",Color)=(.1,.08,.05,1)
        _Tarnish("Tarnish in the recesses",Range(0,1))=.5
        _Scratch("Hairlines where it is handled",Range(0,1))=.5
        _DustColor("Dust",Color)=(.25,.24,.23,1)
        _Dust("Dust and mud",Range(0,1))=1
        _Vary("Plate to plate",Range(0,.5))=.1
        _SheenColor("Pile of the velvet",Color)=(0,0,0,1)
        [HDR] _EmissionColor("Light of its own",Color)=(0,0,0,1)
        _Lit("Awake",Range(0,1))=0
        _Inner("Depth of the stone",Range(0,1))=0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True"}
        LOD 300
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_WornColor,_TarnishColor,_DustColor,_SheenColor;
            float4 _Tile;
            half4 _EmissionColor;
            half _Metallic,_Smoothness,_Hall,_Coat,_BumpScale,_Calm,_Warm,_WornSmooth,_Worn,_Tarnish,_Scratch,_Dust,_Vary,_Lit,_Inner,_Royal,_Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags{"LightMode"="UniversalForward"}
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ROYAL_METAL _ROYAL_MAIL _ROYAL_CLOTH _ROYAL_GEM
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _NORMALMAP 1
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #define _CLEARCOAT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);

            struct Input
            {
                float4 position:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;
                float2 uv:TEXCOORD0;float2 tone:TEXCOORD1;half4 paint:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Vary
            {
                float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 at:TEXCOORD1;half3 normal:TEXCOORD2;half4 tangent:TEXCOORD3;
                half4 paint:TEXCOORD4;half2 tone:TEXCOORD5;half fog:TEXCOORD6;float3 own:TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Vary Vert(Input i)
            {
                Vary o=(Vary)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(i.position.xyz);VertexNormalInputs n=GetVertexNormalInputs(i.normal,i.tangent);
                o.clip=p.positionCS;o.at=p.positionWS;o.normal=n.normalWS;o.tangent=half4(n.tangentWS,i.tangent.w*GetOddNegativeScale());
                o.uv=i.uv;o.tone=i.tone;o.paint=i.paint;o.own=i.position.xyz;
                #if !defined(_FOG_FRAGMENT)
                    o.fog=ComputeFogFactor(p.positionCS.z);
                #endif
                return o;
            }

            // What a polished plate sees of the throne hall. Rougher metal sees the same thing out of focus.
            half Slit(half2 flat_,half2 way,half wide,half blur)
            {
                half d=dot(flat_,way);return smoothstep(1-wide*(1+blur*7)-blur*.22,1-wide*.35*(1-blur),d);
            }
            // Where there is a real hall round him (ThroneHall sets these) he mirrors that one: the picture its own stones mirror, read
            // from where he stands. The drawn one below is for pictures of him alone.
            TEXTURECUBE(_HallRound);SAMPLER(sampler_HallRound);
            float4 _HallX,_HallY,_HallZ,_HallFire;half4 _HallFlame,_HallMoon;half _HallMirrored;
            static float3 stood;
            half3 Hall(half3 r,half rough)
            {
                [branch] if(_HallMirrored>.5)
                {
                    float4 at=float4(stood,1);float3 room=float3(dot(_HallX,at),dot(_HallY,at),dot(_HallZ,at)),way=float3(dot(_HallX.xyz,r),dot(_HallY.xyz,r),dot(_HallZ.xyz,r));
                    way=way+(abs(way)<1e-4)*1e-4;float3 t=max((float3(-19.6,0,-29.6)-room)/way,(float3(19.6,24,29.6)-room)/way);float3 hit=room+way*min(t.x,min(t.y,t.z))-float3(0,2.4,-2);
                    half2 m=SAMPLE_TEXTURECUBE_LOD(_HallRound,sampler_HallRound,hit,rough*5).rg;
                    return m.r*_HallFire.x*_HallFire.w*_HallFire.z*_HallFlame.rgb+m.g*_HallFire.z*1.2*_HallMoon.rgb;
                }
                half blur=rough*rough;half2 f=r.xz/max(1e-3,length(r.xz));half up=r.y;
                half tall=smoothstep(-.10-blur*.5,.10+blur*.6,up)*(1-smoothstep(.62-blur*.3,.90+blur*.1,up));
                // One great window, and three narrow ones: a round plate shows two at a time, never a row of stripes.
                half s=Slit(f,half2(.26,.966),.015,blur)+.55*Slit(f,half2(-.83,.558),.007,blur)+.60*Slit(f,half2(-.36,-.933),.012,blur)+.45*Slit(f,half2(.93,-.368),.006,blur);
                half3 c=half3(.60,.74,1)*s*tall*lerp(1.45,.36,saturate(blur*1.7));
                // The vault takes a little of that light; the floor hardly any, and the braziers stand low along both walls.
                c+=lerp(half3(.020,.026,.040),half3(.085,.115,.180),smoothstep(-.25-blur*.4,.85,up));
                half low=exp(-pow(abs((up+.03)/(.10+blur*.4)),2));half wall=abs(f.x);c+=half3(.10,.34,1)*low*smoothstep(.55-blur*.4,1,wall)*lerp(.55,.20,saturate(blur*1.6));
                return c;
            }
            half3 Mirror(half3 f0,half rough,half nv)
            {
                half g=1-max(rough,.02);half3 f=f0+(max(g.xxx,f0)-f0)*Pow4(1-nv)*(1-nv);half r=rough*rough;return f/(r*r+1);
            }
            // Crisp turned edges must not sparkle at a distance.
            half Settle(half smooth,half3 n)
            {
                half3 a=ddx(n),b=ddy(n);half v=min(.22,.32*(dot(a,a)+dot(b,b)));half r=1-smooth;r*=r;return 1-sqrt(sqrt(saturate(r*r+v)));
            }
            #if defined(_ROYAL_CLOTH)
            // The pile stands up: it catches light that only grazes it.
            half3 Pile(Light l,half3 n,half3 v,half shade)
            {
                half3 h=SafeNormalize(l.direction+v);half nl=saturate(dot(n,l.direction)*.8+.2),nh=saturate(dot(n,h)),nv=saturate(dot(n,v));
                half s=sqrt(max(1e-4,1-nh*nh)),d=(2+1/.38)*pow(s,1/.38)*.15915,k=1/(4*(nl+nv-nl*nv)+.02);
                return l.color*(l.distanceAttenuation*l.shadowAttenuation*nl*d*k*shade);
            }
            #endif

            half4 Frag(Vary i,bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.uv/_Tile.xy;half4 m=SAMPLE_TEXTURE2D(_Map,sampler_Map,uv);
                half3 bump=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv),_BumpScale*lerp(1,saturate(.03+i.tone.x*1.15),_Calm));
                half3 plain=normalize(i.normal);if(!front)plain=-plain;
                half3 tangent=i.tangent.xyz;half3 side=i.tangent.w*cross(plain,tangent);
                half3 v=GetWorldSpaceNormalizeViewDir(i.at);stood=i.at;
                half worn=i.paint.r,open=i.paint.g,dust=i.paint.b,near=i.paint.a,handled=i.tone.x,own=i.tone.y-.5;

                SurfaceData s=(SurfaceData)0;s.alpha=1;s.normalTS=half3(0,0,1);
                half3 base=_BaseColor.rgb,glow=_EmissionColor.rgb;half metal=_Metallic,smooth=_Smoothness,shade=lerp(1,open,.92)*lerp(1,near,.55);
                half3 n;
                #if defined(_ROYAL_GEM)
                    n=plain;
                #else
                    n=normalize(tangent*bump.x+side*bump.y+plain*bump.z);
                #endif

                #if defined(_ROYAL_METAL)
                    // Hairlines only where it is handled or struck; elsewhere the polish drifts a little and that is all.
                    half edge=saturate((worn*1.2+(m.b-.5)*.36-.68)*2.6)*_Worn;
                    half hollow=saturate((1-near)*1.55+(m.b-.5)*.42-.10);hollow=hollow*hollow*_Tarnish;
                    half line_=m.r*_Scratch*saturate(handled*1.35-.04);
                    base*=1+own*_Vary;smooth+=(m.g-.5)*.085+own*_Vary*.25-handled*.05*_Scratch+(m.a-.5)*.02;
                    base=lerp(base,_WornColor.rgb,edge);smooth=lerp(smooth,_WornSmooth,edge);
                    base=lerp(base,_WornColor.rgb,line_*.55);smooth-=line_*.22;
                    base=lerp(base,_TarnishColor.rgb,hollow);smooth=lerp(smooth,.30,hollow);metal=lerp(metal,metal*.45,hollow);
                    // The inside of a plate was never polished: as the hammer left it, and dark.
                    if(!front){base=lerp(half3(.034,.038,.050),_BaseColor.rgb*.22,_Warm)*(.8+.4*m.b);smooth=.40;metal=.9*_Metallic;shade*=.55;}
                #elif defined(_ROYAL_MAIL)
                    half ring=m.r;base=lerp(half3(.006,.007,.010),base*(.62+.76*m.b),ring)*lerp(.25,1,m.g);metal=ring*_Metallic;smooth=lerp(.10,_Smoothness+(m.b-.5)*.12,ring);shade*=m.g;
                    n=normalize(lerp(plain,n,.92));
                #elif defined(_ROYAL_CLOTH)
                    // Threadbare along its edges, darker down between the threads.
                    half bald=saturate((worn*1.1+(m.a-.5)*.4-.62)*2.2)*_Worn;
                    base*=(.78+.44*m.r)*lerp(.42,1.12,m.g)*(.95+.10*m.a);base=lerp(base,_WornColor.rgb*(.7+.6*m.r)*lerp(.5,1,m.g),bald*.65);
                    metal=0;shade*=lerp(.6,1,m.g);
                #endif
                #if !defined(_ROYAL_GEM)
                    // Dust and mud gather low down and in the corners; whatever stands proud is walked clean again.
                    half mud=saturate((dust*1.25-.30)+(m.b-.5)*dust*1.1+(1-near)*dust*.9-worn*.7)*_Dust;mud*=mud*(3-2*mud);
                    base=lerp(base,_DustColor.rgb*(.7+.6*m.b),mud*.8);metal*=1-mud*.9;smooth=lerp(smooth,.10,mud*.8);
                #endif

                half nv=saturate(dot(n,v));half3 r=reflect(-v,n);
                #if defined(_ROYAL_GEM)
                    // Cut stone: what leaves the eye bends into it, passes clouds and old breaks at different depths, and comes back
                    // off the cuts behind, so that every face shows another piece of the hall.
                    half3 deep=base;half cracks=0,fire=0;half3 heart=0;
                    if(_Inner>.01)
                    {
                        float3 cam=TransformWorldToObject(GetCurrentViewPosition()),vo=normalize(i.own-cam),no=normalize(TransformWorldToObjectNormal(n));
                        float3 in_=refract(vo,no,1/1.77);float3 p=i.own;
                        half cloud=0;float2 a=0;
                        [unroll] for(int k=0;k<4;k++)
                        {
                            float3 q=p+in_*(.018+.045*k);float2 w=(k&1)?q.xy*float2(1.7,1.9)+q.z*.6:q.xy*float2(-1.5,2.1)+q.z*.9+.37*k;
                            half4 c=SAMPLE_TEXTURE2D_LOD(_Map,sampler_Map,w,1.0);half fade=1-.21*k;
                            cracks+=c.r*fade*(k==0?.35:1);cloud+=(c.g-.5)*.5*fade;fire+=c.b*fade;a+=(c.a-.5)*(k==1?float2(1,.4):float2(-.3,.8));
                        }
                        // How far the way in leads before it meets the back of the stone.
                        float back=max(0,.125+p.z*_Tile.z);float way=clamp(back/max(.25,abs(in_.z)),.01,.34);
                        half3 lost=exp(-(1.04-deep)*way*lerp(17,7,_Lit));
                        float3 end=p+in_*way;float turn=atan2(end.y,end.x);float cut=floor(turn/6.2832*8+.5)/8*6.2832;
                        half3 facet=normalize(half3(cos(cut)*.62+a.x*.35,sin(cut)*.62+a.y*.35,-_Tile.z*(.72)));
                        half3 home=TransformObjectToWorldDir(reflect(in_,facet));
                        half3 inner=Hall(home,.16)*2.1+Hall(TransformObjectToWorldDir(in_),.5)*.4;
                        deep=lost*(1+cloud*.8);heart=deep*(inner+.035)*(1+cracks*1.2)+half3(.20,.50,1)*(cracks*.022+fire*.030);
                        // Awake, the light comes from the middle of it and is dammed and split by the breaks; each cut gives back its
                        // own share, so that it stays a stone.
                        float3 mid=end*float3(1,.62,1);half core=exp(-dot(mid.xy,mid.xy)*130),cutting=.22+.78*Pow4(saturate(dot(facet,-in_)*-1+.02))+.55*pow(nv,6);
                        heart+=_EmissionColor.rgb*_Lit*(core*(.5+.8*cloud)*cutting+cracks*.30*(.18+core)+.018)*lerp(.5,1,nv);
                    }
                    else heart=deep*(Hall(refract(-v,n,1/1.6),.25)*1.6+.03)+_EmissionColor.rgb*_Lit*.4;
                    smooth=.94;metal=0;base=deep*.10;glow=heart;
                    half rim=saturate(worn*1.3-.2);glow+=Hall(r,.12)*rim*.35;smooth=lerp(smooth,.72,rim);
                    glow*=lerp(.55,1,near);
                #endif

                smooth=Settle(saturate(smooth),n);
                s.albedo=base*lerp(1,near,.45);s.metallic=metal;s.smoothness=smooth;s.occlusion=shade;
                #if defined(_ROYAL_METAL)
                    s.clearCoatMask=front?_Coat*(1-mud):0;s.clearCoatSmoothness=.86;
                #endif
                s.emission=glow;

                InputData d=(InputData)0;d.positionWS=i.at;d.positionCS=i.clip;d.normalWS=n;d.viewDirectionWS=v;d.tangentToWorld=half3x3(tangent,side,plain);
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    d.shadowCoord=TransformWorldToShadowCoord(i.at);
                #endif
                d.fogCoord=InitializeInputDataFog(float4(i.at,1),i.fog);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                d.bakedGI=SampleSH(n);d.shadowMask=half4(1,1,1,1);

                // The hall in his armour, over what the lamps do.
                half rough=1-smooth;half3 f0=lerp(half3(.04,.04,.04),s.albedo,metal);
                half hide=saturate(pow(nv+shade,exp2(-16*rough-1))-1+shade);
                half3 seen=Hall(r,rough);seen=lerp(seen,dot(seen,half3(.32,.42,.26)).xxx,_Warm);
                s.emission+=seen*Mirror(f0,rough,nv)*hide*_Hall;
                // Between the eye and the great windows he stands dark, with the moon along his edges.
                [branch] if(_HallMirrored>.5)
                {
                    float3 over=normalize(_HallZ.xyz*2+_HallY.xyz);half edge=1-saturate(dot(plain,v));edge=edge*edge*edge*saturate(1.35-1.2*length(fwidth(plain)));   // not on the hair-thin bevels, where it would flicker
                    s.emission+=_HallMoon.rgb*(_HallFire.z*3.2*edge*saturate(dot(n,over)*1.2+.35)*saturate(-dot(v,over)*1.3)*shade)*lerp(half3(.6,.7,.9),f0,.5);
                }
                #if defined(_ROYAL_METAL)
                    s.emission+=Hall(reflect(-v,plain),.13)*Mirror(.04,.13,saturate(dot(plain,v)))*s.clearCoatMask*shade*_Hall;
                #endif
                half4 c=UniversalFragmentPBR(d,s);

                #if defined(_ROYAL_CLOTH)
                    AmbientOcclusionFactor ao=CreateAmbientOcclusionFactor(d,s);half4 mask=half4(1,1,1,1);half3 pile=0;half soft=shade*(1-mud*.8);
                    InputData inputData=d;
                    pile+=Pile(GetMainLight(d,mask,ao),n,v,soft);
                    #if defined(_ADDITIONAL_LIGHTS)
                        uint pixelLightCount=GetAdditionalLightsCount();
                        #if USE_CLUSTER_LIGHT_LOOP
                            [loop] for(uint k=0;k<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);k++)pile+=Pile(GetAdditionalLight(k,d,mask,ao),n,v,soft);
                        #endif
                        LIGHT_LOOP_BEGIN(pixelLightCount)
                            pile+=Pile(GetAdditionalLight(lightIndex,d,mask,ao),n,v,soft);
                        LIGHT_LOOP_END
                    #endif
                    c.rgb+=(pile+Hall(n,1)*Pow4(1-nv)*soft*.8)*_SheenColor.rgb;
                #endif
                c.rgb=MixFog(c.rgb,d.fogCoord);
                return half4(c.rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0 Cull[_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection,_LightPosition;
            struct Input{float4 position:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            float4 Vert(Input i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);float3 p=TransformObjectToWorld(i.position.xyz),n=TransformObjectToWorldNormal(i.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,l)));
            }
            half4 Frag():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode"="DepthOnly"}
            ZWrite On ColorMask R Cull[_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Input{float4 position:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
            float4 Vert(Input i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);return TransformObjectToHClip(i.position.xyz);}
            half Frag(float4 p:SV_POSITION):SV_Target{return p.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode"="DepthNormals"}
            ZWrite On Cull[_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input{float4 position:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 clip:SV_POSITION;half3 normal:TEXCOORD0;};
            Vary Vert(Input i){Vary o;UNITY_SETUP_INSTANCE_ID(i);o.clip=TransformObjectToHClip(i.position.xyz);o.normal=TransformObjectToWorldNormal(i.normal);return o;}
            void Frag(Vary i,bool front:SV_IsFrontFace,out half4 normal:SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                ,out uint layers:SV_Target1
            #endif
            )
            {
                if(!front)i.normal=-i.normal;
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
    FallBack "Universal Render Pipeline/Lit"
}
