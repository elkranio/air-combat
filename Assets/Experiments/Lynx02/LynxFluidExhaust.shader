Shader "AirCombat/Experiments/LynxFluidExhaust"
{
    Properties { _Phase ("Nozzle phase", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Phase;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 radialWS : TEXCOORD1;
                float t : TEXCOORD2;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                float t = saturate(-p.z);
                float2 radial = normalize(p.xy);
                // No displacement at the socket. Two broad, non-matching waves
                // bend the downstream envelope continuously, never carve bands.
                float time = _Time.y * 13.0 + _Phase;
                float aft = t * t;
                float swell = 1.0 + 0.065 * aft * sin(time * 1.12 - 4.0*t);
                p.xy *= swell;
                p.x += aft * (0.13*sin(time - 3.8*t) + 0.065*sin(time*1.63 - 5.3*t));
                p.y += aft * 0.075*sin(time*0.81 - 3.2*t + 1.3);
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.radialWS = TransformObjectToWorldNormal(float3(radial,0));
                o.t = t;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = saturate(i.t);
                float facing = dot(normalize(i.radialWS), GetWorldSpaceNormalizeViewDir(i.positionWS));
                // One visible half of the tube; no doubled transparent shell or
                // overlapping core mesh. Smooth radial mask makes a hot center.
                clip(facing - 0.001);
                float f = saturate(facing);
                float edge = smoothstep(0.0, 0.58, f);
                float tip = 1.0 - smoothstep(0.56, 1.0, t);
                float hot = pow(f, 9.0) * (1.0 - smoothstep(0.12, 0.80, t));
                // Linear-light palette: amber near the nozzle, orange downstream.
                // No repeating axial color stops, white diamonds or isolated blobs.
                half3 outer = lerp(half3(1.0,0.28,0.025), half3(1.0,0.075,0.004), t);
                half3 core = lerp(half3(1.0,0.88,0.50), half3(1.0,0.40,0.05), t);
                half3 rgb = lerp(outer, core, hot);
                return half4(rgb, edge * tip);
            }
            ENDHLSL
        }
    }
}
