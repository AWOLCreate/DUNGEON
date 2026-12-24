// What a creature is made of and the ordinary lit shader cannot say: crystal that light goes into (Crystalback, Cursed Brute), skin so thin that a
// torch behind it shows through (the Bat's wings and ears, the Burrower's frills), smoke that comes apart (the Shadow Hound). A hide is still one mesh
// with one material: the blue of its mask says, point by point, how much of the other thing it is (Art/Bestiary/forge/ship.py), nought is plain hide.
// The slots have the names of the ordinary lit shader, so whatever flushes, fades or lights a creature reaches this one too (Health, FxBeast,
// CreatureVariants), and without this file the import falls back on that one (BestiaryImport). Everything here is opaque or cut out: it writes
// depth, casts shadows and costs one draw.
Shader "Dungeon/Beast Hide"
{
    Properties
    {
        [KeywordEnum(Plain,Crystal,Thin,Smoke)] _Beast("Made of",Float)=0
        [MainTexture] _BaseMap("Colour",2D)="white"{}
        [MainColor] _BaseColor("Tint; alpha: how much of it is there",Color)=(1,1,1,1)
        [NoScaleOffset][Normal] _BumpMap("Relief",2D)="bump"{}
        _BumpScale("Relief strength",Range(0,2))=1
        [NoScaleOffset] _MetallicGlossMap("Metal, sky, the other thing, smoothness",2D)="white"{}
        [HideInInspector][NoScaleOffset] _OcclusionMap("(the same picture)",2D)="white"{}
        _Metallic("Metallic",Range(0,1))=1
        _Smoothness("Smoothness",Range(0,1))=1
        _OcclusionStrength("Occlusion",Range(0,1))=1
        [NoScaleOffset] _EmissionMap("Light of its own",2D)="black"{}
        [HDR] _EmissionColor("Light of its own",Color)=(0,0,0,1)
        [Header(Crystal and thin skin)]
        [HDR] _ThroughColor("Colour of light that has come through",Color)=(.9,.3,.12,1)
        _Through("How much comes through",Range(0,4))=1
        _Gloss("Smoothness of crystal",Range(0,1))=.85
        _Shine("Mirror of crystal",Range(0,.2))=.05
        _EdgeColor("Edge of crystal",Color)=(.3,.6,.55,1)
        _Edge("How bright its edge",Range(0,1))=.5
        _EdgePower("How narrow its edge",Range(1,6))=1.8
        [Header(Smoke)]
        _Cutoff("Where a strand ends",Range(0,1))=.45
        _Near("Metres from the eye: gone, whole",Vector)=(.35,1.1,0,0)
        _Away("Metres from the eye: whole, thinnest",Vector)=(9,24,.45,0)
        _Turn("Seen on edge: gone, whole",Vector)=(.06,.5,0,0)
        _Thin("How much is left at its tip",Range(0,1))=.12
        [HDR] _SmokeColor("A little light in it",Color)=(.02,.09,.2,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
        // Asked for by scripts that know the ordinary shader; nothing here reads them.
        [HideInInspector] _Surface("",Float)=0
        [HideInInspector] _AlphaClip("",Float)=0
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True"}
        LOD 300
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor,_EmissionColor,_ThroughColor,_EdgeColor,_SmokeColor;
            float4 _Near,_Away,_Turn;
            half _BumpScale,_Metallic,_Smoothness,_OcclusionStrength,_Through,_Gloss,_Shine,_Edge,_EdgePower,_Cutoff,_Thin,_Beast,_Cull,_Surface,_AlphaClip;
        CBUFFER_END
        TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);TEXTURE2D(_MetallicGlossMap);SAMPLER(sampler_MetallicGlossMap);TEXTURE2D(_EmissionMap);SAMPLER(sampler_EmissionMap);
        // Every picture of a frame leaves out the same points, so depth, normals and colour agree.
        half Grain(float2 pixel){return frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715))));}
        // How much of a cut-out card is there. Strands are cut where they end. Smoke thins out: toward its tip, close to the eye, far off, and where a card is
        // seen on edge, which is where it would show that it is a card.
        half There(half alpha,half smoke,float2 uv,float3 at,bool seen)
        {
            half strand=saturate((alpha-_Cutoff)/max(fwidth(alpha),.02)+.5);
            half vapour=smoothstep(.08,.95,alpha)*lerp(_Thin,1,smoothstep(0,.75,uv.y));                 // uv.y: one at the root, nought at the tip (pelt.py)
            if(seen)
            {
                float3 to=GetCurrentViewPosition()-at;float far=length(to);float3 flat_=normalize(cross(ddy(at),ddx(at))+1e-12);
                vapour*=smoothstep(_Turn.x,_Turn.y,abs(dot(flat_,to/max(far,1e-4))))*smoothstep(_Near.x,_Near.y,far)*lerp(1,_Away.z,smoothstep(_Away.x,_Away.y,far));
            }
            return lerp(strand,vapour,smoke)*_BaseColor.a;
        }
        void Cut(float2 uv,float3 at,float2 pixel,bool seen)
        {
            #if defined(_BEAST_SMOKE)
                clip(There(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a,SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,uv).b,uv,at,seen)-max(Grain(pixel),.004));
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags{"LightMode"="UniversalForward"}
            ZWrite On Cull[_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _BEAST_PLAIN _BEAST_CRYSTAL _BEAST_THIN _BEAST_SMOKE
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _NORMALMAP 1
            #define _SPECULAR_SETUP 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input{float4 position:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary
            {
                float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 at:TEXCOORD1;half3 normal:TEXCOORD2;half4 tangent:TEXCOORD3;half fog:TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Vary Vert(Input i)
            {
                Vary o=(Vary)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(i.position.xyz);VertexNormalInputs n=GetVertexNormalInputs(i.normal,i.tangent);
                o.clip=p.positionCS;o.at=p.positionWS;o.normal=n.normalWS;o.tangent=half4(n.tangentWS,i.tangent.w*GetOddNegativeScale());o.uv=i.uv;
                #if !defined(_FOG_FRAGMENT)
                    o.fog=ComputeFogFactor(p.positionCS.z);
                #endif
                return o;
            }
            // Light that has gone in on the far side and comes out on this one: most where the lamp stands behind it, a little where it only grazes.
            half3 Behind(half3 l,half3 n,half3 v,half3 colour,half reach)
            {
                half round_=saturate(.35-dot(n,l)*.65),straight=pow(saturate(dot(v,-l)),5);return colour*(reach*(round_*round_*.55+straight*.9*round_));
            }
            // Facets and nails must not sparkle at a distance.
            half Settle(half smooth,half3 n)
            {
                half3 a=ddx(n),b=ddy(n);half v=min(.18,.25*(dot(a,a)+dot(b,b)));half r=1-smooth;r*=r;return 1-sqrt(sqrt(saturate(r*r+v)));
            }
            half4 Frag(Vary i,bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Cut(i.uv,i.at,i.clip.xy,true);
                half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv),m=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.uv);
                half3 bump=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                half3 plain=normalize(i.normal);
                #if !defined(_BEAST_SMOKE)
                    if(!front)plain=-plain;                      // a lock of hair has the normals of the coat it lies in, whichever side is seen
                #endif
                half3 side=i.tangent.w*cross(plain,i.tangent.xyz);
                half3 n=normalize(i.tangent.xyz*bump.x+side*bump.y+plain*bump.z),v=GetWorldSpaceNormalizeViewDir(i.at);
                half much=m.b,metal=m.r*_Metallic,smooth=m.a*_Smoothness,open=lerp(1,m.g,_OcclusionStrength),nv=saturate(dot(n,v));half3 base=c.rgb*_BaseColor.rgb;

                SurfaceData s=(SurfaceData)0;s.alpha=1;s.normalTS=half3(0,0,1);s.specular=lerp(half3(.04,.04,.04),base,metal);
                #if defined(_EMISSION)
                    s.emission=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb*_EmissionColor.rgb;
                #endif
                #if defined(_BEAST_CRYSTAL)
                    // Dark in the middle, where the eye looks deep into it, and pale along its edges, where the way through is short. The edge is lit by what
                    // lights the creature; in the dark it is dark.
                    half edge=pow(1-nv,_EdgePower)*_Edge*much*open;base=lerp(base,_EdgeColor.rgb*_BaseColor.rgb,edge);
                    smooth=lerp(smooth,_Gloss,much);metal*=1-much;s.specular=lerp(s.specular,_Shine.xxx,much);
                #elif defined(_BEAST_SMOKE)
                    // Smoke has no side: it takes light from everywhere, and shines a little of itself where it is neither root nor tip.
                    n=normalize(lerp(n,v,.6*much));smooth*=1-much;s.specular*=1-.8*much;half along=i.uv.y;s.emission+=_SmokeColor.rgb*(much*(.25+3*along*(1-along))*(1.2-c.a)*_BaseColor.a);
                #endif
                s.albedo=base*(1-metal);s.smoothness=Settle(saturate(smooth),n);s.occlusion=open;

                InputData inputData=(InputData)0;inputData.positionWS=i.at;inputData.positionCS=i.clip;inputData.normalWS=n;inputData.viewDirectionWS=v;inputData.tangentToWorld=half3x3(i.tangent.xyz,side,plain);
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord=TransformWorldToShadowCoord(i.at);
                #endif
                inputData.fogCoord=InitializeInputDataFog(float4(i.at,1),i.fog);inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                inputData.bakedGI=SampleSH(n);inputData.shadowMask=half4(1,1,1,1);
                half4 o=UniversalFragmentPBR(inputData,s);

                #if defined(_BEAST_CRYSTAL) || defined(_BEAST_THIN)
                [branch] if(much*_Through>.01)
                {
                    // Looked up without shadows: the shadow on this side is its own.
                    half reach=much*_Through*open;half3 through=0,tint=_ThroughColor.rgb*sqrt(max(base,.0001));uint layers=GetMeshRenderingLayer();
                    Light sun=GetMainLight();
                    #ifdef _LIGHT_LAYERS
                        if(IsMatchingLightLayer(sun.layerMask,layers))
                    #endif
                    {
                        half free_=1;
                        #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                            free_=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.at+sun.direction*.12));
                        #endif
                        through+=Behind(sun.direction,plain,v,sun.color,free_*sun.distanceAttenuation);
                    }
                    #if defined(_ADDITIONAL_LIGHTS)
                        uint pixelLightCount=GetAdditionalLightsCount();
                        #if USE_CLUSTER_LIGHT_LOOP
                            [loop] for(uint k=0;k<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);k++){Light a=GetAdditionalLight(k,i.at);through+=Behind(a.direction,plain,v,a.color,a.distanceAttenuation);}
                        #endif
                        LIGHT_LOOP_BEGIN(pixelLightCount)
                            Light a=GetAdditionalLight(lightIndex,i.at);
                            #ifdef _LIGHT_LAYERS
                                if(IsMatchingLightLayer(a.layerMask,layers))
                            #endif
                            through+=Behind(a.direction,plain,v,a.color,min(a.distanceAttenuation,4));
                        LIGHT_LOOP_END
                    #endif
                    o.rgb+=through*tint*reach;
                }
                #endif
                return half4(MixFog(o.rgb,inputData.fogCoord),1);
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
            #pragma shader_feature_local _BEAST_PLAIN _BEAST_CRYSTAL _BEAST_THIN _BEAST_SMOKE
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection,_LightPosition;
            struct Input{float4 position:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            Vary Vert(Input i)
            {
                Vary o;UNITY_SETUP_INSTANCE_ID(i);float3 p=TransformObjectToWorld(i.position.xyz),n=TransformObjectToWorldNormal(i.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                o.clip=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,l)));o.uv=i.uv;return o;
            }
            half4 Frag(Vary i):SV_Target{Cut(i.uv,0,i.clip.xy,false);return 0;}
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
            #pragma shader_feature_local _BEAST_PLAIN _BEAST_CRYSTAL _BEAST_THIN _BEAST_SMOKE
            #pragma multi_compile_instancing
            struct Input{float4 position:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 at:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Input i){Vary o=(Vary)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.at=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(o.at);o.uv=i.uv;return o;}
            half Frag(Vary i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);Cut(i.uv,i.at,i.clip.xy,true);return i.clip.z;}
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
            #pragma shader_feature_local _BEAST_PLAIN _BEAST_CRYSTAL _BEAST_THIN _BEAST_SMOKE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input{float4 position:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 clip:SV_POSITION;half3 normal:TEXCOORD0;float2 uv:TEXCOORD1;float3 at:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Input i){Vary o=(Vary)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.at=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(o.at);o.normal=TransformObjectToWorldNormal(i.normal);o.uv=i.uv;return o;}
            void Frag(Vary i,bool front:SV_IsFrontFace,out half4 normal:SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                ,out uint layers:SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Cut(i.uv,i.at,i.clip.xy,true);
                #if !defined(_BEAST_SMOKE)
                    if(!front)i.normal=-i.normal;
                #endif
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
