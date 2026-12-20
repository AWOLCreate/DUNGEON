// Section 22: the crimson telegraph of a blow that cannot be blocked. An additive Fresnel rim drawn as one extra material
// slot on the attacker's own renderers while the wind-up lasts; intensity comes from a MaterialPropertyBlock, so no
// material is ever made per frame. Unlit, no lights, distinct from torchlight (warm orange) by hue and by its rim shape.
Shader "Dungeon/DangerRim"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.06, 0.04, 1)
        _Intensity ("Intensity", Float) = 0
        _Power ("Rim power", Float) = 2.4
        _Fill ("Fill", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "DangerRim"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _Power;
                half _Fill;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(w);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normalWS), normalize(i.viewWS)));
                half rim = pow(1 - facing, _Power) + _Fill;
                return half4(_Color.rgb * rim * _Intensity, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
