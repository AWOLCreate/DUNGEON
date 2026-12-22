// Pieces of the hall's floor that his blows break out of it: the worn face they had and the raw stone where they split, from
// the hall's own surfaces (ThroneHallKit). They move, so what the stones round about throw on them is not measured for each
// but read from the picture of the hall all round; the lamps shine on them as on anybody.
//   Paint: red how far an edge is rubbed, green 0 split stone, .5 pale paving, 1 black basalt, blue its tone, alpha how open it lies.
Shader "Dungeon/Royal Rubble"
{
    Properties
    {
        [NoScaleOffset] _Grain("Wall stone, paving, basalt, bronze",2DArray)=""{}
        [NoScaleOffset] _Round("The hall all round",Cube)="black"{}
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True"}
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Unused;
            CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags{"LightMode"="UniversalForward"}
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D_ARRAY(_Grain);SAMPLER(sampler_Grain);TEXTURECUBE(_Round);SAMPLER(sampler_Round);
            // Set by ThroneHall, as for RoyalStone.shader.
            float4 _HallX,_HallY,_HallZ,_HallFire;half4 _HallFlame,_HallMoon,_HallCandle;
            struct Input{float4 position:POSITION;float3 normal:NORMAL;half4 paint:COLOR;};
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;float3 own:TEXCOORD1;half3 normal:TEXCOORD2;half4 paint:TEXCOORD3;half3 flat_:TEXCOORD4;half fog:TEXCOORD5;};
            Vary Vert(Input i){Vary o;o.own=i.position.xyz;o.at=TransformObjectToWorld(o.own);o.clip=TransformWorldToHClip(o.at);o.normal=TransformObjectToWorldNormal(i.normal);o.flat_=i.normal;o.paint=i.paint;o.fog=ComputeFogFactor(o.clip.z);return o;}
            half4 Frag(Vary i):SV_Target
            {
                half split=1-saturate(i.paint.g*4),black=saturate(i.paint.g*2-1);half3 an=abs(i.flat_);
                float2 uv=an.z>max(an.x,an.y)?i.own.xy:an.x>an.y?i.own.zy:i.own.xz;
                half4 g=SAMPLE_TEXTURE2D_ARRAY(_Grain,sampler_Grain,uv*lerp(.55,.95,split),split>.5?0:1+round(black));
                half3 side=normalize(cross(i.normal,half3(.31,.87,.38))),over=cross(side,i.normal);half2 lean=(g.rg*2-1)*lerp(.95,1.7,split);
                half3 n=normalize(i.normal+side*lean.x+over*lean.y);
                half3 base=lerp(lerp(half3(.200,.200,.205),half3(.026,.029,.037),black),half3(.120,.124,.134),split);half smooth=lerp(lerp(.34,.62,black),.12,split);
                base*=1+(i.paint.b-.5)*.5+(g.a-.5)*.3+(g.b-.5)*lerp(.3,.9,split);
                half rubbed=saturate(i.paint.r*1.2+(g.b-.5)*.8-.35);base=lerp(base,half3(.165,.170,.180),rubbed*.8);smooth=lerp(smooth,.15,rubbed);
                InputData d=(InputData)0;d.positionWS=i.at;d.positionCS=i.clip;d.normalWS=n;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.at);d.fogCoord=i.fog;d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);d.shadowMask=1;
                half2 all_=SAMPLE_TEXTURECUBE_LOD(_Round,sampler_Round,float3(dot(_HallX.xyz,n),dot(_HallY.xyz,n),dot(_HallZ.xyz,n)),5).rg;
                d.bakedGI=(1.35*(all_.r*_HallFire.x*_HallFire.w*_HallFire.z*_HallFlame.rgb+all_.g*_HallFire.z*1.45*_HallMoon.rgb)+.012*_HallCandle.rgb)*i.paint.a;
                SurfaceData s=(SurfaceData)0;s.albedo=base;s.metallic=0;s.smoothness=smooth;s.occlusion=i.paint.a;s.alpha=1;
                half4 c=UniversalFragmentPBR(d,s);c.rgb=MixFog(c.rgb,i.fog);return half4(c.rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection,_LightPosition;
            struct Input{float4 position:POSITION;float3 normal:NORMAL;};
            float4 Vert(Input i):SV_POSITION
            {
                float3 w=TransformObjectToWorld(i.position.xyz),n=TransformObjectToWorldNormal(i.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l=normalize(_LightPosition-w);
                #else
                    float3 l=_LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w,n,l)));
            }
            half4 Frag():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode"="DepthNormals"}
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            struct Input{float4 position:POSITION;float3 normal:NORMAL;};
            struct Vary{float4 clip:SV_POSITION;half3 normal:TEXCOORD0;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position.xyz);o.normal=TransformObjectToWorldNormal(i.normal);return o;}
            void Frag(Vary i,out half4 normal:SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                ,out uint layers:SV_Target1
            #endif
            )
            {
                normal=half4(normalize(i.normal),0);
                #ifdef _WRITE_RENDERING_LAYERS
                    layers=EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }
}
