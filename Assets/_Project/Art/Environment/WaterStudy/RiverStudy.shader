Shader "Air Combat/River Study"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.105,0.255,0.31,1)
        _ShallowColor ("Shallow water", Color) = (0.29,0.49,0.47,1)
        _RippleColor ("Ripple light", Color) = (0.40,0.59,0.60,1)
        _FoamColor ("Foam", Color) = (0.78,0.87,0.81,1)
        _FlowSpeed ("Flow", Range(0,20)) = 6.8
        _RippleStrength ("Ripple contrast", Range(0,1)) = 0.44
        _FoamStrength ("Foam opacity", Range(0,1)) = 0.82
        _FoamWidth ("Foam band (units)", Range(2,20)) = 7
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass
        {
            Name "River study"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BankMap); SAMPLER(sampler_BankMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor, _RippleColor, _FoamColor;
                float4 _BankBounds;
                float _FlowSpeed, _RippleStrength, _FoamStrength, _FoamWidth;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float2 flow : TEXCOORD1; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.flow = float2(dot(o.ws.xz,TransformObjectToWorldDir(float3(1,0,0)).xz),
                                dot(o.ws.xz,TransformObjectToWorldDir(float3(0,0,1)).xz));
                return o;
            }
            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            // Low-frequency warped ripples, fade the fine band before it aliases.
            float Ribbon(float phase, float width)
            {
                float s = abs(frac(phase)-.5);
                float aa = max(.012, fwidth(phase)*.55);
                return (1-smoothstep(width,width+aa,s))*(1-smoothstep(.22,.62,aa));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = (i.ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 bank = SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv).rg;
                float depth = bank.r*32;
                float shore = bank.g*64;
                float time = _Time.y;
                float2 p = i.flow;
                float2 f = p-float2(0,time*_FlowSpeed);
                float2 slow = p-float2(0,time*_FlowSpeed*.29);
                float broad = Noise(slow*float2(.021,.012));
                float tonePatch = Noise(slow*float2(.060,.035)+11.7);
                float shallow = 1-smoothstep(1,23,depth);
                half3 col = lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow);
                col *= .90 + .19*broad + .06*tonePatch;
                float warp = Noise(f*float2(.045,.033))*1.6;
                float phase = f.y*.078 + f.x*.019 + warp;
                float ribbons = Ribbon(phase,.047)*smoothstep(.38,.78,Noise(f*float2(.047,.071)+3.6));
                float phase2 = f.y*.135 - f.x*.026 + Noise(f*float2(.067,.041)+41.2)*1.3;
                float finer = Ribbon(phase2,.042)*smoothstep(.50,.83,Noise(f*float2(.091,.081)+22));
                col = lerp(col,_RippleColor.rgb,saturate((ribbons*.74+finer*.32)*_RippleStrength));
                // World-anchored shoreline: a thin broken lip and an outer irregular wash.
                // No camera-depth dependency; the same bank survives camera motion and zoom.
                float pattern = Noise(slow*float2(.24,.17)+13.7);
                float broken = smoothstep(.27,.58,pattern);
                float aa = clamp(fwidth(shore)*.6,.18,2.0);
                float width = max(2,_FoamWidth)*lerp(.60,1.30,pattern);
                float inner = (1-smoothstep(1.0,2.0+aa,shore))*lerp(.25,.78,broken);
                float outerAt = width*.70 + sin(time*1.35+tonePatch*6.28)*.85;
                float outer = (1-smoothstep(.55,1.35+aa,abs(shore-outerAt)))*broken;
                float wash = (1-smoothstep(0,width+aa,shore))*smoothstep(.38,.82,tonePatch)*.32;
                float foam = saturate(max(inner,outer*.77)+wash);
                col = lerp(col,_FoamColor.rgb,foam*_FoamStrength);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half shadow = lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
