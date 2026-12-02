Shader "AirCombat/StylizedRiver"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.10,0.29,0.36,1)
        _ShallowColor ("Shallow", Color) = (0.25,0.48,0.47,1)
        _RippleColor ("Ripple", Color) = (0.49,0.66,0.65,1)
        _FlowSpeed ("Flow speed", Float) = 1.0
        _RippleStrength ("Ripple strength", Range(0,1)) = 0.32
        _FoamStrength ("Bank foam", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor, _ShallowColor, _RippleColor;
            float _FlowSpeed, _RippleStrength, _FoamStrength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world); o.uv = v.uv; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p=i.world.xz; float t=_Time.y*_FlowSpeed;
                float edge=min(i.uv.x,1-i.uv.x);
                float broad=noise(p*0.018+float2(0,-t*0.045));
                float shallow=1-smoothstep(0.005,0.16,edge);
                float3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow*0.85+broad*0.12);
                float2 q=p+float2(0,-t*3.0);
                float warp=noise(q*0.045)*2.8;
                float wave=sin(q.y*0.29+q.x*0.065+warp);
                float broken=noise(float2(q.x*0.035,q.y*0.10));
                float crest=smoothstep(0.86,0.99,wave)*smoothstep(0.40,0.72,broken);
                float second=smoothstep(0.93,1.0,sin(p.y*0.48-p.x*0.11-t*1.1+noise(p*0.07)*3));
                col=lerp(col,_RippleColor.rgb,saturate((crest+second*0.24)*_RippleStrength));
                float foam=(1-smoothstep(0.004,0.019,edge))*smoothstep(0.48,0.77,noise(float2(p.x*0.05,p.y*0.09-t*0.12)));
                col=lerp(col,_RippleColor.rgb,foam*_FoamStrength);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
