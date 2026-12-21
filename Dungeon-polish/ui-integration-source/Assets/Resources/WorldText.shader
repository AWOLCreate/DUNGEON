// Words standing in the world (TextMesh labels on stations, boards and posts). Unity's built-in font shader draws them
// over everything, so a stall's name showed through the board, wall or counter in front of it, and a row of stalls
// piled their names into one heap. This one is the same alpha-from-the-glyph, colour-from-the-mesh text, tested
// against depth like anything else in the room. Kept in Resources (with WorldText.mat) so it ships in the build.
Shader "Dungeon/WorldText"
{
    // _Color is declared so a station that tints every renderer it owns finds it, but words keep their own colour: tinted,
    // a station's floating price turned the olive of its feedback light.
    Properties { _MainTex ("Font Texture", 2D) = "white" {} _Color ("Text Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest LEqual Cull Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) };
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color;
            // Drawn 3 cm nearer the eye than it stands, so words a few millimetres off their own board are never cut by
            // it, while the board itself (seen from behind), a wall or a counter in front of them still hides them.
            v2f vert(appdata v){ v2f o; float3 view=UnityObjectToViewPos(v.vertex); view*=max(0,1-0.03/max(length(view),0.2));
                o.pos=mul(UNITY_MATRIX_P,float4(view,1)); o.color=v.color; o.uv=TRANSFORM_TEX(v.uv,_MainTex); UNITY_TRANSFER_FOG(o,o.pos); return o; }
            fixed4 frag(v2f i):SV_Target { fixed4 c=i.color; c.a*=tex2D(_MainTex,i.uv).a; UNITY_APPLY_FOG(i.fogCoord,c); return c; }
            ENDCG
        }
    }
}
