Shader "AirCombat/Experiments/LynxNozzleRadiance"
{
    Properties
    {
        _Phase ("Engine phase", Float) = 0
        _Glow ("Nozzle mode", Float) = 0
        _CoolMode ("0 warm, 1 cruise, 2 maneuver", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Radiance"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Phase;
                float _Glow;
                float _CoolMode;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 coord : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float width = length(mul((float3x3)GetObjectToWorldMatrix(), float3(1,0,0)));
                if (_Glow > .5)
                {
                    // A localized optical halo. A small depth offset lets it spill
                    // across the nozzle rim, not through terrain or distant objects.
                    float3 centerVS = TransformWorldToView(origin);
                    centerVS.xy += v.positionOS.xy * width;
                    centerVS.z += .65;
                    o.positionCS = mul(UNITY_MATRIX_P, float4(centerVS,1));
                    o.coord = v.positionOS.xy;
                }
                else
                {
                    float t = saturate(-v.positionOS.z);
                    float3 axisWS = normalize(mul((float3x3)GetObjectToWorldMatrix(),float3(0,0,-1)));
                    float3 viewWS = GetWorldSpaceNormalizeViewDir(origin);
                    float3 rightWS = cross(viewWS, axisWS);
                    float rightLength = length(rightWS);
                    rightWS = rightLength > .001 ? rightWS / max(rightLength,.001) :
                        mul((float3x3)UNITY_MATRIX_I_V,float3(1,0,0));
                    float3 centerWS = TransformObjectToWorld(float3(0,0,v.positionOS.z));
                    float time = _Time.y * 10.0 + _Phase;
                    // Broadening, not narrowing into a solid pointed flame.
                    float envelope = lerp(.92,1.30,smoothstep(0,.65,t));
                    float curl = t*t * (.09*sin(time-9*t) + .045*sin(time*1.39-16*t));
                    float3 positionWS = centerWS + rightWS * width * (v.positionOS.x * envelope + curl);
                    o.positionCS = TransformWorldToHClip(positionWS);
                    o.coord = float2(v.positionOS.x,t);
                }
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float time = _Time.y * 10.0 + _Phase;
                if (_Glow > .5)
                {
                    float r2 = dot(i.coord,i.coord);
                    float edge = 1.0-smoothstep(.58,1.0,r2);
                    float halo = exp2(-4.5*r2) * edge;
                    float inner = exp2(-13.0*r2) * edge;
                    float core = exp2(-37.0*r2) * edge;
                    float shimmer = 1.0 + .045*sin(time) + .025*sin(time*1.71);
                    // Cold profiles keep the luminous source local to the nozzle.
                    // W uses the original warm path below without color changes.
                    if (_CoolMode > .5)
                    {
                        float powered = step(1.5,_CoolMode);
                        float flicker = 1.0 + lerp(.025,.07,powered)*sin(time*1.35);
                        float3 cold = float3(.075,.35,1)*halo*lerp(.13,.30,powered)
                                    + float3(.22,.74,1)*inner*lerp(.24,.54,powered)
                                    + float3(.72,.93,1)*core*lerp(.72,1.65,powered);
                        return half4(cold*flicker,0);
                    }
                    // True additive HDR source, with useful contrast even without Bloom.
                    float3 rgb = float3(1,.27,.055)*(.34*halo)
                               + float3(1,.56,.19)*(.65*inner)
                               + float3(1,.94,.78)*(2.4*core);
                    return half4(rgb*shimmer,0);
                }
                float u = i.coord.x;
                float t = saturate(i.coord.y);
                float flow = t*t * (.07*sin(time-11*t) + .045*sin(time*1.63-19*t));
                u -= flow;
                float radial = exp2(-5.4*u*u) * (1.0-smoothstep(.72,1.0,abs(u)));
                float axial = exp2(-3.7*t) * (1.0-smoothstep(.62,1.0,t));
                float turbulence = 1.0 + .10*t*sin(time-13*t+2*u) + .06*t*sin(time*1.31-21*t-3*u);
                float core = exp2(-15.0*u*u) * exp2(-8.0*t);
                if (_CoolMode > .5)
                {
                    float powered = step(1.5,_CoolMode);
                    float coldAxial = exp2(-lerp(5.2,3.8,powered)*t) * (1.0-smoothstep(.48,1.0,t));
                    float3 cold = float3(.065,.42,1)*radial*coldAxial*turbulence*lerp(.16,.60,powered)
                                + float3(.46,.86,1)*core*coldAxial*lerp(.20,.62,powered);
                    return half4(cold,0);
                }
                float3 rgb = float3(1,.34,.075)*(.68*radial*axial*turbulence)
                           + float3(1,.76,.44)*(.42*core*axial);
                return half4(rgb,0);
            }
            ENDHLSL
        }
    }
}
