Shader "Air Combat/River Study 07 Lower Surface"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.095,0.28,0.36,1)
        _ShallowColor ("Shallow water", Color) = (0.18,0.40,0.43,1)
        _Amplitude ("Wave height", Range(0,1)) = 0.82
        _WaveScale ("Wave frequency", Range(0.25,2)) = 0.48
        _Speed ("Wave animation", Range(0,3)) = 0.26
        _Contrast ("Facet lighting", Range(0,3)) = 1.45
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "Submerged faceted water"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BankMap); SAMPLER(sampler_BankMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor;
                float4 _BankBounds;
                float _Amplitude, _WaveScale, _Speed, _Contrast;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float crest : TEXCOORD1; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 ws=TransformObjectToWorld(positionOS);
                float2 uv=(ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 field=SAMPLE_TEXTURE2D_LOD(_BankMap,sampler_BankMap,uv,0).rg;
                float fade=smoothstep(1.0,13.0,field.g*64)*smoothstep(.2,4.0,field.r*32);
                float2 p=ws.xz*_WaveScale; float t=_Time.y*_Speed;
                // Independent travelling waves; actual mesh displacement, no painted crests.
                float height=sin(dot(p,float2(.19,.12))-t*1.05+2.6)*.68
                    +sin(dot(p,float2(.08,-.24))-t*.93+4.4)*.31
                    +sin(dot(p,float2(-.29,.10))-t*1.42+1.1)*.10;
                ws.y+=height*_Amplitude*fade;
                o.crest=height*fade; o.ws=ws;o.positionCS=TransformWorldToHClip(ws);return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // One constant normal per displaced triangle, regardless of vertex sharing.
                float3 n=normalize(cross(ddx(i.ws),ddy(i.ws)));
                n*=n.y<0?-1:1;
                float2 uv=(i.ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 field=SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv).rg;
                float depth=field.r*32, shore=field.g*64;
                half3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,(1-smoothstep(1,20,depth))*.65);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                float delta=dot(n,sun.direction)-sun.direction.y;
                // Darker, independently animated faceted layer beneath the top.
                col*=clamp(1+delta*_Contrast,.66,1.42);
                half shadow=lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
