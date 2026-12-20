// Section 25 (sp-lighting): additive, depth-tested scattering for URP, which has no volumetrics of its own.
//   _Mode 0  a glow around a light: a camera-facing quad, radial falloff (fire, magic and spell light in the air)
//   _Mode 1  a shaft: an open cone along +Z (uv.y 0 at the opening, 1 at the floor), soft at its silhouette edges,
//            brightest near the opening, with slow drifting striations of dust
// Solid stone in front of it hides it (ZTest LEqual), so nothing glows through a wall. Where the camera depth texture
// exists (_Soft 1) it fades where it meets a surface instead of cutting a hard line; it fades out close to the camera
// (no screen-filling overdraw when standing in a shaft) and with distance and fog.
Shader "Dungeon/Volumetric"
{
    Properties
    {
        _Color("Colour (premultiplied by strength)",Color)=(1,.8,.6,1)
        _Mode("Mode (0 glow, 1 shaft)",Float)=0
        _Soft("Soft intersection (needs the depth texture)",Float)=1
        _SoftRange("Soft range (m)",Float)=.6
        _NearFade("Near fade (m)",Float)=1.2
        _FarFade("Far fade (m)",Float)=38
        _Drift("Dust drift",Float)=1
    }
    SubShader
    {
        Tags{"RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Pass
        {
            Name "Scatter"
            Tags{"LightMode"="UniversalForward"}
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Mode,_Soft,_SoftRange,_NearFade,_FarFade,_Drift;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4,_Color)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings
            {
                float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 positionWS:TEXCOORD1;float3 normalWS:TEXCOORD2;
                float4 screen:TEXCOORD3;float fog:TEXCOORD4;float4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Varyings vert(Attributes v)
            {
                Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);
                float3 ws;
                if(_Mode<.5)
                {
                    // Billboard: the quad's corners spread along the camera's right and up, scaled by the object's size.
                    float3 centre=TransformObjectToWorld(float3(0,0,0));
                    float size=length(TransformObjectToWorld(float3(1,0,0))-centre);
                    float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
                    ws=centre+(right*v.positionOS.x+up*v.positionOS.y)*size;
                }
                else ws=TransformObjectToWorld(v.positionOS.xyz);
                o.positionWS=ws;o.positionCS=TransformWorldToHClip(ws);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.uv=v.uv;o.screen=ComputeScreenPos(o.positionCS);o.fog=ComputeFogFactor(o.positionCS.z);o.color=v.color;
                return o;
            }
            float Hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
            float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);}
            half4 frag(Varyings i,bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 tint=UNITY_ACCESS_INSTANCED_PROP(Props,_Color)*i.color;
                float3 toEye=GetCameraPositionWS()-i.positionWS;float dist=length(toEye);
                float a;
                if(_Mode<.5)
                {
                    float2 d=i.uv*2-1;float r2=dot(d,d);
                    a=saturate(1-r2);a=a*a*(.35+.65*exp(-r2*6));
                }
                else
                {
                    float3 n=normalize(i.normalWS)*(front?1:-1);
                    // Seen edge-on the shell is thin air: brightest face-on through its middle, soft at the silhouette.
                    float facing=abs(dot(n,toEye/dist));
                    float along=i.uv.y;
                    float stria=.65+.35*Noise(float2(i.uv.x*18,along*3-_Time.y*.05*_Drift));
                    a=pow(facing,1.6)*pow(saturate(1-along),1.3)*saturate(along*8)*stria;
                }
                a*=saturate((dist-_NearFade*.35)/max(.01,_NearFade));
                a*=saturate((_FarFade-dist)/(_FarFade*.25));
                if(_Soft>.5)
                {
                    float2 uv=i.screen.xy/i.screen.w;
                    float scene=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                    float self=LinearEyeDepth(i.positionCS.z,_ZBufferParams);
                    a*=saturate((scene-self)/max(.01,_SoftRange));
                }
                float3 c=tint.rgb*a;
                c=MixFogColor(c,half3(0,0,0),i.fog);
                return half4(c,0);
            }
            ENDHLSL
        }
    }
}
