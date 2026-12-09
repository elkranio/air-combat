Shader "AirCombat/ArcadeTracerGlow"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Intensity ("Emission strength", Range(0, 8)) = 1
        _Radial ("Radial disc (otherwise streak)", Range(0, 1)) = 0
        _HotTip ("Review: hot leading halo", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Intensity;
                half _Radial;
                half _HotTip;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Streak: fall off across width AND toward the trailing end.
                // Bright head: radial falloff in both UV directions.
                // Mesh UVs come directly from LineRenderer (no texture asset).
                half across = saturate(1.0h - abs(i.uv.y * 2.0h - 1.0h));
                half widthFade = across * across * (3.0h - 2.0h * across);
                half lengthFade = lerp(.45h, 1.0h, saturate(i.uv.x));
                half2 discUv = (i.uv - .5h) * 2.0h;
                half radial = saturate(1.0h - dot(discUv, discUv));
                half radialFade = radial * radial;
                half mask = lerp(widthFade * lengthFade, radialFade, _Radial);
                // Opt-in only on TRACER03's halo. Core, legacy rounds, muzzle
                // flashes and radial sprites retain the original shader path.
                half3 rgb = i.color.rgb * _Tint.rgb * _Intensity;
                if (_HotTip > .001h && _Radial < .5h)
                {
                    half u = saturate(i.uv.x);
                    // A continuous teardrop of light, not a separate round head.
                    half hot = smoothstep(.70h, .86h, u) * (1.0h - smoothstep(.93h, 1.0h, u));
                    half support = lerp(1.0h / 1.35h, 1.0h, hot);
                    half soft = saturate(1.0h - abs(i.uv.y * 2.0h - 1.0h) / support);
                    half softWidth = soft * soft * (3.0h - 2.0h * soft);
                    half softMask = softWidth * lengthFade * (1.0h - smoothstep(.96h, 1.0h, u));
                    half3 redGlow = half3(1.0h, .105h, .022h) * _Tint.rgb * _Intensity;
                    rgb = lerp(rgb, redGlow, hot * .86h) * (1.0h + .65h * hot);
                    mask = lerp(mask, softMask, _HotTip);
                }
                return half4(rgb, saturate(i.color.a * _Tint.a * mask));
            }
            ENDHLSL
        }
    }
}
