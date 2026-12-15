// Translucent animated aura drawn on a flat quad (UV 0..1 = the aura's diameter):
// a faint fill, rings of waves travelling outward (or inward / as a spiral) and a glowing, optionally dashed rim.
Shader "Slopocalypse/AuraWaves"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.3, 1, 0.6, 1)
        _FillAlpha ("Fill Alpha", Range(0, 1)) = 0.07
        _WaveAlpha ("Wave Alpha", Range(0, 1)) = 0.45
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.6
        _WaveCount ("Waves Across The Radius", Float) = 3.2
        _WaveSpeed ("Wave Speed (+ outward, - inward)", Float) = 0.5
        _WaveSharpness ("Wave Sharpness", Float) = 11
        _Twist ("Spiral Arms (integer, 0 = rings)", Float) = 0
        _Dashes ("Rim Dashes (0 = solid)", Float) = 0
        _Glow ("Glow On Waves And Rim", Float) = 2.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AuraWaves"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _FillAlpha;
                half _WaveAlpha;
                half _RimAlpha;
                float _WaveCount;
                float _WaveSpeed;
                float _WaveSharpness;
                float _Twist;
                float _Dashes;
                float _Glow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 p : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.p = v.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.p);
                float aa = max(fwidth(r), 1e-4);
                float inside = 1.0 - smoothstep(1.0 - aa * 1.5, 1.0, r);
                float angle = atan2(i.p.y, i.p.x) * 0.15915494 + 0.5; // 0..1
                float t = _Time.y;

                // Waves: a crisp front on the side they travel toward, a soft tail behind.
                float dir = _WaveSpeed >= 0.0 ? 1.0 : -1.0;
                float phase = frac(dir * (t * _WaveSpeed - r * _WaveCount + angle * _Twist));
                float waveAA = aa * _WaveCount * 1.5;
                float wave = max(exp(-phase * _WaveSharpness), smoothstep(1.0 - waveAA, 1.0, phase));
                wave *= smoothstep(0.06, 0.3, r) * (1.0 - 0.5 * r);

                // Rim: thin bright ring, optionally broken into slowly turning dashes (signal look).
                float rim = smoothstep(0.9, 0.98, r);
                rim *= rim;
                float d = frac(angle * _Dashes + t * 0.05);
                // Analytic width (fwidth would jump at the atan2 seam): one pixel = about aa / (2 pi r) turns.
                float da = max(aa * _Dashes / (6.2831853 * max(r, 1e-3)), 1e-4) * 1.5;
                float dash = smoothstep(0.0, da, d) * (1.0 - smoothstep(0.6 - da, 0.6, d));
                rim *= lerp(1.0, 0.3 + 0.7 * dash, step(0.5, _Dashes));

                float fill = _FillAlpha * (0.3 + 0.7 * r * r);
                float pulse = 0.85 + 0.15 * sin(t * 3.0);
                float alpha = saturate(fill + wave * _WaveAlpha + rim * _RimAlpha * pulse) * inside * _Color.a;
                half3 col = _Color.rgb * (1.0 + (_Glow - 1.0) * saturate(rim + wave * 0.6));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
