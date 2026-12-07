Shader "Air Combat/River Study 07 Upper Surface"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.26,0.49,0.60,1)
        _ShallowColor ("Shallow water", Color) = (0.34,0.57,0.62,1)
        _Amplitude ("Wave height", Range(0,1.3)) = 0.55
        _SurfaceOpacity ("Surface opacity", Range(0.25,1)) = 0.45
        _FresnelStrength ("Grazing opacity", Range(0,1)) = 0.28
        _WaveScale ("Wave frequency", Range(0.25,2)) = 0.60
        _Speed ("Wave animation", Range(0,3)) = 0.48
        _Contrast ("Facet lighting", Range(0,3)) = 1.1
        _CrestColor ("Crest light", Color) = (0.62,0.79,0.83,1)
        _CrestStrength ("Crest light strength", Range(0,1)) = 0.32
        _FoamColor ("Shore foam", Color) = (0.83,0.89,0.86,1)
        _FoamStrength ("Shore foam opacity", Range(0,1)) = 0.54
        _FoamWidth ("Shore foam width", Range(1,12)) = 4.5
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass
        {
            Name "Translucent upper water"
            Tags { "LightMode"="UniversalForwardOnly" }
            // Draw after the opaque lower layer, retain depth for later effects.
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BankMap); SAMPLER(sampler_BankMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor, _CrestColor, _FoamColor;
                float4 _BankBounds;
                float _Amplitude, _WaveScale, _Speed, _Contrast;
                float _CrestStrength, _FoamStrength, _FoamWidth;
                float _SurfaceOpacity, _FresnelStrength;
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
                float height=sin(dot(p,float2(.14,.20))-t*1.35)*.70
                    +sin(dot(p,float2(-.21,.09))-t*1.13+1.7)*.26
                    +sin(dot(p,float2(.29,-.16))-t*1.71+3.1)*.12;
                ws.y+=height*_Amplitude*fade;
                o.crest=height*fade; o.ws=ws;o.positionCS=TransformWorldToHClip(ws);return o;
            }
            float Hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 c=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),
                            lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);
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
                // Calm base shading; the brighter accent is restricted to high,
                // sun-facing parts of the real waves rather than a moving texture.
                col*=clamp(1+delta*_Contrast,.80,1.23);
                float crest=smoothstep(.33,.72,i.crest)*smoothstep(.005,.055,delta);
                col=lerp(col,_CrestColor.rgb,crest*_CrestStrength);

                // Narrow broken contact foam. Geometry remains pinned at shore.
                // Only the foam uses noise, not the water body.
                float2 fp=i.ws.xz*.19-float2(.09,.15)*_Time.y;
                float shape=Noise(fp), detail=Noise(fp*2.15+float2(17,31));
                float aa=clamp(fwidth(shore)*.5,.12,.75);
                float maskAA=clamp(fwidth(shape)*.6,.02,.10);
                float lipWidth=lerp(.55,1.45,shape);
                float lip=(1-smoothstep(lipWidth-aa,lipWidth+aa,shore));
                lip*=smoothstep(.30-maskAA,.30+maskAA,shape)*.82;
                float islands=shape*.72+detail*.28;
                float flecks=smoothstep(.69-maskAA,.69+maskAA,islands)
                    *smoothstep(1.25,2.1,shore)*(1-smoothstep(_FoamWidth*.68,_FoamWidth,shore));
                float foam=saturate(max(lip,flecks*.70));
                // The lower surface may intersect the shallow bed. Fade to an
                // opaque top there; never reveal dry terrain through the bank.
                float3 viewDir=GetWorldSpaceNormalizeViewDir(i.ws);
                float fresnel=pow(1-saturate(dot(n,viewDir)),1.5);
                float alpha=saturate(_SurfaceOpacity+_FresnelStrength*fresnel);
                float openWater=smoothstep(7.5,13.0,depth)*smoothstep(6.0,18.0,shore);
                alpha=lerp(1,alpha,openWater);
                // Foam is an opaque contribution, with its own coverage. Use
                // straight alpha output so it does not inherit water translucency.
                float3 foamCol=lerp(col,_FoamColor.rgb,_FoamStrength);
                float outAlpha=lerp(alpha,1,foam);
                float3 outCol=(col*alpha*(1-foam)+foamCol*foam)/max(outAlpha,.0001);
                half shadow=lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(outCol*lerp(.46,1,shadow),outAlpha);
            }
            ENDHLSL
        }
    }
}
