Shader "AirCombat/AirshowCorridor"
{
    Properties
    {
        _Opacity ("Section opacity", Range(0, 1)) = 1
        _ActiveGate ("Active gate", Float) = 0
        _Outside ("Outside corridor", Float) = 0
        _Energy ("Energy mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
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
                half _Opacity, _ActiveGate, _Outside, _Energy;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 control : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 control : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color;
                o.control = v.control;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half active = _ActiveGate * i.control.x;
                half3 tint = lerp(i.color.rgb, half3(1, .77, .35), active);
                tint = lerp(tint, half3(1, .22, .16), _Outside);
                half energy = 1 - _Energy * .085h * (1 + sin(i.control.y * .38 - _Time.y * 1.35));
                half alpha = saturate(i.color.a * lerp(1, 1.4h, _Outside) + active * .15h);
                return half4(tint, alpha * _Opacity * energy);
            }
            ENDHLSL
        }
    }
}
