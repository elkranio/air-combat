Shader "TridentElite/MountainCloudStudy"
{
    Properties
    {
        _BaseColor("Cloud light", Color) = (0.92,0.93,0.93,1)
        _ShadowColor("Cloud shade", Color) = (0.61,0.68,0.72,1)
        _CloudNoise("Periodic density", 2D) = "white" {}
        _Opacity("Opacity", Range(0,1)) = 0.75
        _Softness("Edge softness", Range(0.01,1)) = 0.45
        _NoiseStrength("Density variation", Range(0,1)) = 0.3
        _Motion("Vertex displacement (units)", Range(0,5)) = 1.0
        _Flow("Density flow", Range(0,2)) = 1.0
        _Phase("Seed phase", Float) = 0
        _Solid("Opaque core", Float) = 0
        [HideInInspector] _SrcBlend("Src Blend", Float) = 5
        [HideInInspector] _DstBlend("Dst Blend", Float) = 10
        [HideInInspector] _ZWrite("Z Write", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "CloudForward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_CloudNoise); SAMPLER(sampler_CloudNoise);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _ShadowColor;
                float _Opacity, _Softness, _NoiseStrength, _Motion, _Flow, _Phase, _Solid;
                float _SrcBlend, _DstBlend, _ZWrite;
            CBUFFER_END
            // One clock for the comparison scene; no per-cloud CPU deformation.
            float _TridentCloudTime;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float t = _TridentCloudTime;
                float3 p = v.positionOS.xyz;
                float a = v.uv.x * 8.3 + v.uv.y * 3.1 + _Phase;
                float b = v.uv.x * 4.7 - v.uv.y * 5.2 + _Phase * 1.7;
                // Offset at t=0 is exactly zero; all variants have a repeatable reference.
                float wave = (sin(a + t * 0.19) - sin(a)) * 0.50
                           + (sin(b - t * 0.13) - sin(b)) * 0.27;
                float side = (sin(b + t * 0.11) - sin(b)) * 0.38;
                float edge = lerp(0.55, 1.0, 1.0 - v.color.a);
                // Position-only displacement keeps duplicated flat-shaded vertices welded visually.
                p += _Motion * edge * float3(side, wave, -side * 0.45);
                o.positionCS = TransformObjectToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _TridentCloudTime * _Flow;
                float2 uv = i.uv * float2(3.1, 1.45);
                float n1 = SAMPLE_TEXTURE2D(_CloudNoise, sampler_CloudNoise, uv + float2(t * 0.019 + _Phase * 0.17, t * 0.004)).r;
                float n2 = SAMPLE_TEXTURE2D(_CloudNoise, sampler_CloudNoise, uv * 1.73 + float2(-t * 0.010, t * 0.014 + _Phase * 0.29)).r;
                float density = n1 * 0.65 + n2 * 0.35;
                float3 normal = normalize(i.normalWS);
                Light mainLight = GetMainLight();
                float3 sun = mainLight.direction;
                float light = saturate(dot(normal, sun) * 0.52 + 0.48);
                float shade = saturate(0.35 + light * 0.52 + (density - 0.5) * _NoiseStrength * 0.30 + (i.color.r - 0.5) * 0.15);
                half3 col = lerp(_ShadowColor.rgb, _BaseColor.rgb, shade);
                // Authored envelope is static and reaches zero at the boundary.
                // Density moves inside it; the edge does not slide across the terrain.
                float mask = i.color.a * (0.85 + (density - 0.5) * _NoiseStrength * 1.25);
                float alpha = _Opacity * smoothstep(0.0, max(0.015, _Softness), mask);
                alpha *= saturate(1.0 + (density - 0.55) * _NoiseStrength);
                return half4(col, lerp(alpha, 1.0, _Solid));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
