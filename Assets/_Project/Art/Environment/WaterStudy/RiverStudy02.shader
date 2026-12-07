Shader "Air Combat/River Study 02 Lit Waves"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.13,0.29,0.35,1)
        _ShallowColor ("Shallow water", Color) = (0.30,0.47,0.45,1)
        _FoamColor ("Foam", Color) = (0.83,0.89,0.82,1)
        _GlintColor ("Sun glints", Color) = (0.77,0.87,0.83,1)
        _FlowSpeed ("Flow", Range(0,20)) = 4.2
        _NormalStrength ("Wave slope", Range(0,2)) = 1.15
        _LightContrast ("Wave light contrast", Range(0,3)) = 1.65
        _GlintStrength ("Specular glints", Range(0,1)) = 0.62
        _FoamStrength ("Foam opacity", Range(0,1)) = 0.9
        _FoamWidth ("Foam band (units)", Range(2,20)) = 7
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass
        {
            Name "Lit waves"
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
                half4 _DeepColor, _ShallowColor, _FoamColor, _GlintColor;
                float4 _BankBounds;
                float _FlowSpeed, _NormalStrength, _LightContrast, _GlintStrength, _FoamStrength, _FoamWidth;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float2 flow : TEXCOORD1; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.ws=TransformObjectToWorld(positionOS);
                o.positionCS=TransformWorldToHClip(o.ws);
                o.flow=float2(dot(o.ws.xz,TransformObjectToWorldDir(float3(1,0,0)).xz),
                              dot(o.ws.xz,TransformObjectToWorldDir(float3(0,0,1)).xz));
                return o;
            }
            float Hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            // Value and analytic gradient of a smooth random height field.
            // No stripe/crest decal: both sides of each bump respond to the light.
            float3 HeightGradient(float2 p)
            {
                float2 cell=floor(p), t=frac(p);
                float2 u=t*t*t*(t*(t*6.0-15.0)+10.0);
                float2 du=30.0*t*t*(t-1.0)*(t-1.0);
                float a=Hash(cell), b=Hash(cell+float2(1,0));
                float c=Hash(cell+float2(0,1)), d=Hash(cell+float2(1,1));
                float h=lerp(lerp(a,b,u.x),lerp(c,d,u.x),u.y);
                float gx=lerp(b-a,d-c,u.y)*du.x;
                float gy=lerp(c-a,d-b,u.x)*du.y;
                return float3(h,gx,gy);
            }
            float Noise(float2 p) { return HeightGradient(p).x; }
            float DetailFade(float2 p)
            {
                float footprint=max(length(ddx(p)),length(ddy(p)));
                return 1.0-smoothstep(.22,.62,footprint);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv=(i.ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 bank=SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv).rg;
                float depth=bank.r*32.0, shore=bank.g*64.0;
                float time=_Time.y;
                float2 p=i.flow;
                float2 drift=p-float2(0,time*_FlowSpeed*.36);
                float broad=Noise(drift*float2(.021,.017)+7.3);
                float shallow=(1-smoothstep(1.0,20.0,depth))*(1-smoothstep(9.0,42.0,shore));
                shallow*=lerp(.72,1.0,broad);
                half3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow);
                col*=lerp(.91,1.09,broad);

                // Two oblique, independent wave fields, elongated but finite in
                // both directions. Their phases drift at different speeds.
                float2 q1=float2(.057,.104)*(p-float2(.35,1.0)*time*_FlowSpeed);
                float2 axisX=float2(.8660254,.5), axisY=float2(-.5,.8660254);
                float2 rotated=float2(dot(p,axisX),dot(p,axisY));
                float2 q2=float2(.124,.185)*(rotated-float2(-.26,.62)*time*_FlowSpeed)+19.2;
                float3 w1=HeightGradient(q1), w2=HeightGradient(q2);
                float2 g1=w1.yz*float2(.057,.104)*2.65*DetailFade(q1);
                float2 g2=w2.yz*float2(.124,.185)*.92*DetailFade(q2);
                float2 slope=g1+axisX*g2.x+axisY*g2.y;
                slope*=_NormalStrength*lerp(.7,1.0,smoothstep(0,5,shore));
                float3 tangentX=TransformObjectToWorldDir(float3(1,0,0));
                float3 tangentZ=TransformObjectToWorldDir(float3(0,0,1));
                float3 n=normalize(float3(0,1,0)-tangentX*slope.x-tangentZ*slope.y);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 l=normalize(sun.direction);
                float3 v=GetWorldSpaceNormalizeViewDir(i.ws);
                float3 h=SafeNormalize(l+v);
                float diffuse=dot(n,l)-l.y;
                col*=clamp(1.0+diffuse*_LightContrast,.59,1.46);
                // Restrict highlights to favorable slopes; local patches
                // modulate density, but never draw lines across the river.
                float spec=pow(saturate(dot(n,h)),44.0);
                float broadSpec=pow(saturate(dot(n,h)),10.0);
                float glintGate=smoothstep(.48,.75,Noise(q2*.77+42.0));
                float glint=smoothstep(.13,.74,spec)*glintGate;
                col=lerp(col,_GlintColor.rgb,saturate((glint*.65+broadSpec*.07)*_GlintStrength));

                // Keep the baked shoreline anchor but replace the soft double
                // ribbon with a narrow broken lip and detached irregular pieces.
                float2 fp=p-float2(0,time*_FlowSpeed*.18);
                float shape=Noise(fp*float2(.22,.30)+15.6);
                float breakup=Noise(fp*float2(.43,.36)+48.0);
                float maskAA=max(.025,min(.11,fwidth(shape)*.65));
                float shoreAA=clamp(fwidth(shore)*.55,.09,.75);
                float lipWidth=lerp(.55,1.9,shape);
                float lip=(1-smoothstep(lipWidth-shoreAA,lipWidth+shoreAA,shore));
                lip*=smoothstep(.25-maskAA,.25+maskAA,shape)*.82;
                float band=1-smoothstep(_FoamWidth*.73,_FoamWidth,shore);
                float detach=smoothstep(1.5,2.7,shore);
                float islands=shape*.72+breakup*.28;
                float pulse=.035*sin(time*1.6+broad*6.28);
                float pieces=smoothstep(.60+pulse-maskAA,.60+pulse+maskAA,islands)*band*detach;
                float foam=saturate(max(lip,pieces));
                col=lerp(col,_FoamColor.rgb,foam*_FoamStrength);
                half shadow=lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
