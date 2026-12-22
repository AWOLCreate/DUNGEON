// The coals of a brazier in the ruins (KistaFlames): dark lumps under a skin of ash, glowing where they touch, in the colour
// of the fire that stands on them. The object's own value says the colour and how high the fire burns, as for the flame.
Shader "Dungeon/Coals"
{
    SubShader
    {
        Tags{"RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline"}
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Unused;
        CBUFFER_END
        struct Input{float4 position:POSITION;float3 normal:NORMAL;half4 colour:COLOR;};
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            struct Vary{float4 clip:SV_POSITION;float3 at:TEXCOORD0;half3 normal:TEXCOORD1;half2 lump:TEXCOORD2;half fog:TEXCOORD3;nointerpolation half4 ink:TEXCOORD4;};
            Vary Vert(Input i)
            {
                Vary o;float3 w=TransformObjectToWorld(i.position.xyz);o.clip=TransformWorldToHClip(w);o.at=i.position.xyz;o.normal=TransformObjectToWorldNormal(i.normal);o.lump=i.colour.rg;o.fog=ComputeFogFactor(o.clip.z);
                uint v=unity_RendererUserValue;o.ink=half4(max(pow(half3(v&255,(v>>8)&255,(v>>16)&255)/255,2.2),1e-4),(v>>24)/170.);return o;
            }
            float Dot(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
            float Rough(float3 x){float3 i=floor(x),f=frac(x);f=f*f*(3-2*f);return lerp(lerp(lerp(Dot(i),Dot(i+float3(1,0,0)),f.x),lerp(Dot(i+float3(0,1,0)),Dot(i+float3(1,1,0)),f.x),f.y),lerp(lerp(Dot(i+float3(0,0,1)),Dot(i+float3(1,0,1)),f.x),lerp(Dot(i+float3(0,1,1)),Dot(i+float3(1,1,1)),f.x),f.y),f.z);}
            half4 Frag(Vary i):SV_Target
            {
                // lump: one number for every coal, and how high on it this point lies.
                half3 n=normalize(i.normal);float t=_Time.y;half crust=Rough(i.at*38+i.lump.x*17)*.6+Rough(i.at*90)*.4,breath=.75+.25*sin(t*(.7+i.lump.x)+i.lump.x*40);
                half low=saturate(1.25-i.lump.y*1.5),crack=smoothstep(.52,.30,crust);half glow=saturate(low*low*(.55+.6*crack)+crack*.35*step(.45,i.lump.x))*breath*saturate(i.ink.a*1.1);
                half ash=smoothstep(.45,.8,crust)*saturate(n.y)*(1-low*.7);
                half3 c=lerp(half3(.010,.010,.012),half3(.055,.052,.050),ash)*(1+2.5*pow(i.ink.rgb,.6)*saturate(i.ink.a)*saturate(.35+n.y));
                c+=1.9*pow(i.ink.rgb,.62)*glow+2.2*pow(i.ink.rgb,.25)*pow(glow,4);
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode"="DepthOnly"}
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Input i):SV_POSITION{return TransformObjectToHClip(i.position.xyz);}
            half4 Frag():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Vary{float4 clip:SV_POSITION;half3 normal:TEXCOORD0;};
            Vary Vert(Input i){Vary o;o.clip=TransformObjectToHClip(i.position.xyz);o.normal=TransformObjectToWorldNormal(i.normal);return o;}
            half4 Frag(Vary i):SV_Target{return half4(NormalizeNormalPerPixel(i.normal),0);}
            ENDHLSL
        }
    }
}
