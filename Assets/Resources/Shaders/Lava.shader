// What runs in the thing that was walled up in a Vigil Saint: the gold of its sealing, molten, and never cooled. An additive skin drawn over the
// parts of it that are open (a mesh of their own, the same points as the hide under it), so the hide itself stays an ordinary lit surface.
//   _HeatMap  red: how hot a place is; green: how far it lies from the heart of its wound (0..1); blue: how much light comes up through the flesh beside it
// It flows (two noises pull the heat along under a crust that floats on it), and with every beat a brighter band goes out from the hearts.
Shader "Dungeon/Lava"
{
    Properties
    {
        [NoScaleOffset] _HeatMap ("Heat (R hot, G from the heart, B under the skin)", 2D) = "black" {}
        _Heat ("Heat", Float) = 1
        _Glow ("Brightness", Float) = 2.6
        _Beat ("Beats a second", Float) = 0.9
        _Phase ("Where in the beat it is (a script keeps the time then: LavaGlow)", Float) = 0
        _Flow ("Flow", Float) = 1
        _Grain ("Fineness of the flow", Float) = 70
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+30" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Lava"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_HeatMap); SAMPLER(sampler_HeatMap);
            CBUFFER_START(UnityPerMaterial)
                float _Heat;
                float _Glow;
                float _Beat;
                float _Phase;
                float _Flow;
                float _Grain;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.uv = i.uv;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(w);
                return o;
            }
            float hash (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            // Black, the dull red of a poker, orange, yellow, and white where it is worst.
            float3 molten (float h)
            {
                h = clamp(h, 0, 1.7);
                float r = smoothstep(.02, .42, h) * (.9 + 1.5 * h);
                float g = pow(smoothstep(.22, .95, h), 1.35) * (.42 + .75 * h);
                float b = pow(smoothstep(.62, 1.30, h), 1.5) * .75;
                return float3(r, g, b);
            }
            float4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y * _Flow;
                float2 q = i.uv * _Grain;
                float n1 = noise(q + float2(t * .11, -t * .37)), n2 = noise(q * 2.7 - float2(t * .29, t * .17));
                // The melt draws the heat a little way along with it.
                float2 drag = (float2(n1, n2) - .5) * .0042;
                float3 m = SAMPLE_TEXTURE2D(_HeatMap, sampler_HeatMap, i.uv).rgb;
                float h = min(m.r * 1.15, SAMPLE_TEXTURE2D(_HeatMap, sampler_HeatMap, i.uv + drag).r * 1.05 + m.r * .15);
                float crust = smoothstep(.42, .70, noise(q * 1.6 + float2(-t * .05, -t * .21)) * .65 + n2 * .35);
                h *= 1 - .55 * crust * saturate(1.5 - _Heat * .6);
                h *= .80 + .45 * n1;
                // A beat, going out from the middle of every wound, and a second right after it.
                float ph = frac(_Time.y * _Beat + _Phase), a = (m.g - ph * 1.5) * 5.5, b = (m.g - (ph - .16) * 1.5) * 5.5;
                float beat = exp(-a * a) + .6 * exp(-b * b);
                float k = _Heat * (.78 + .55 * beat);
                float facing = saturate(dot(normalize(i.normalWS), normalize(i.viewWS)));
                float3 c = molten(h * k) * _Glow + m.b * k * float3(.62, .075, .016) * (.55 + .45 * facing);
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
