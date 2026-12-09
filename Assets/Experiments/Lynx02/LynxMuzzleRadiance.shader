Shader "AirCombat/Experiments/LynxMuzzleRadiance"
{
    Properties
    {
        _Age ("Normalized shot age", Float) = 0
        _Gas ("Gas mode", Float) = 0
        _Seed ("Shot seed", Float) = 0
        _Extent ("Half extent in world units", Vector) = (2.15,1.55,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // Flash outputs zero alpha (additive); gas outputs premultiplied alpha.
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Age;
                float _Gas;
                float _Seed;
                float4 _Extent;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                float3 axisWS = normalize(mul((float3x3)GetObjectToWorldMatrix(), float3(0,0,1)));
                float2 projected = mul((float3x3)UNITY_MATRIX_V, axisWS).xy;
                float2 along = length(projected) > .001 ? normalize(projected) : float2(1,0);
                float2 side = float2(-along.y, along.x);
                centerVS.xy += along * (v.positionOS.x * _Extent.x) + side * (v.positionOS.y * _Extent.y);
                // A small optical offset allows the source to spill over the muzzle rim.
                centerVS.z += lerp(.35, 0.0, _Gas);
                o.positionCS = mul(UNITY_MATRIX_P, float4(centerVS,1));
                o.p = v.positionOS.xy;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float age = saturate(_Age);
                float2 p = i.p;
                float r2 = dot(p,p);
                float edge = 1.0 - smoothstep(.56, 1.0, r2);
                if (_Gas > .5)
                {
                    // A tiny broken-up translucent puff, not a lingering smoke trail.
                    float2 q = p + .075 * age * float2(sin(p.y*8.0+_Seed),sin(p.x*7.0-_Seed));
                    float cloud = exp2(-3.8*dot(q,q));
                    float lobes = .72 + .16*sin(7.0*q.x+4.0*q.y+_Seed) + .12*sin(9.0*q.y-3.0*q.x-_Seed);
                    float fade = smoothstep(0.0,.13,age) * (1.0-smoothstep(.15,1.0,age));
                    float alpha = .24 * cloud * lobes * edge * fade;
                    float3 gas = lerp(float3(.64,.53,.42), float3(.66,.65,.60), age);
                    return half4(gas * alpha, alpha);
                }
                // Source-centered white core, directional tongue, warm optical halo.
                float2 coreP = p * float2(1.0,1.35);
                float core = exp2(-31.0*dot(coreP,coreP));
                float2 tongueP = (p-float2(.23,0))*float2(1.05,2.4);
                float tongue = exp2(-9.0*dot(tongueP,tongueP));
                float inner = exp2(-10.0*r2);
                float halo = exp2(-3.8*r2);
                float decay = (1.0-age)*(1.0-age);
                float shot = .94 + .06*sin(_Seed);
                float3 rgb = float3(1,.23,.045)*(.44*halo)
                           + float3(1,.53,.14)*(.82*inner)
                           + float3(1,.77,.36)*(.95*tongue)
                           + float3(1,.97,.86)*(3.1*core);
                return half4(rgb * edge * decay * shot, 0);
            }
            ENDHLSL
        }
    }
}
