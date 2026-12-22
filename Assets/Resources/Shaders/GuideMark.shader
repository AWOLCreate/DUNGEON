// The guide marker's pictures: one flat colour through a white mark's alpha, over everything (GuideMarker thins it
// behind walls itself), with no light and no fog.
Shader "Dungeon/GuideMark"
{
    Properties { _MainTex ("Mark", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_img v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord; return o; }
            fixed4 frag(v2f i):SV_Target { return fixed4(_Color.rgb,_Color.a*tex2D(_MainTex,i.uv).a); }
            ENDCG
        }
    }
}
