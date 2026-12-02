Shader "AirCombat/StylizedRiver"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.085,0.25,0.31,1)
        _ShallowColor ("Shallow", Color) = (0.20,0.39,0.37,1)
        _FlowSpeed ("Flow speed", Float) = 1
        _RippleStrength ("Surface lighting", Range(0,1)) = 0.65
        _WaveHeight ("Wave height", Range(0,1.5)) = 0.55
        _Specular ("Sun glints", Range(0,1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor, _ShallowColor;
            float _FlowSpeed, _RippleStrength, _WaveHeight, _Specular;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            float3 Wave(float2 p, float t, float2 k, float speed, float amplitude)
            {
                float phase=dot(p,k)-t*speed;
                return float3(amplitude*sin(phase), amplitude*k*cos(phase));
            }
            float3 Surface(float2 p, float t)
            {
                return Wave(p,t,float2(.14,.20),.85,.52)+Wave(p,t,float2(-.21,.11),.67,.31)
                    +Wave(p,t,float2(.08,-.28),.93,.17);
            }
            Varyings vert(Attributes v)
            {
                Varyings o; o.world=TransformObjectToWorld(v.positionOS.xyz); o.uv=v.uv;
                float edge=min(v.uv.x,1-v.uv.x);
                o.world.y+=Surface(o.world.xz,_Time.y*_FlowSpeed).x*_WaveHeight*smoothstep(.01,.10,edge);
                o.positionCS=TransformWorldToHClip(o.world); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p=i.world.xz; float t=_Time.y*_FlowSpeed;
                float edge=min(i.uv.x,1-i.uv.x);
                float shallow=1-smoothstep(.008,.075,edge);
                float3 w=Surface(p,t)*_WaveHeight;
                float3 detail=Wave(p,t,float2(.62,.44),1.6,.12)+Wave(p,t,float2(-.43,.81),1.3,.09)
                    +Wave(p,t,float2(.91,-.32),1.9,.065);
                float2 slope=(w.yz+detail.yz)*_RippleStrength;
                float3 n=normalize(float3(-slope.x,1,-slope.y));
                float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #endif
                Light sun=GetMainLight(shadowCoord);
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float3 h=SafeNormalize(sun.direction+view);
                float diffuse=saturate(dot(n,sun.direction));
                float spec=pow(saturate(dot(n,h)),32)*_Specular*sun.shadowAttenuation;
                float fresnel=pow(1-saturate(dot(n,view)),4);
                float3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow);
                col*=.72+.48*diffuse*sun.shadowAttenuation;
                col+=sun.color*spec+float3(.12,.19,.22)*fresnel;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
