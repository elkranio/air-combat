Shader "Air Combat/River Study 10 Surface Detail"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.19,0.38,0.48,1)
        _ShallowColor ("Shallow water", Color) = (0.36,0.56,0.58,1)
        _Amplitude ("Wave height", Range(0,2)) = 0.55
        _WaveScale ("Wave frequency", Range(0.25,2)) = 0.60
        _Speed ("Wave animation", Range(0,3)) = 0.48
        _Contrast ("Facet lighting", Range(0,3)) = 1.24
        _CrestColor ("Crest light", Color) = (0.49,0.68,0.72,1)
        _CrestStrength ("Crest light strength", Range(0,1)) = 0.18
        _DetailColor ("Surface glint tint", Color) = (0.56,0.75,0.77,1)
        _DetailStrength ("Surface glint strength", Range(0,1)) = 0.42
        _DetailDensity ("Surface glint density", Range(0,1)) = 0.62
        _ToneStrength ("Subtle body color variation", Range(0,0.15)) = 0.045
        _BranchFlow ("Branch alignment", Range(0,1)) = 1
        _FoamColor ("Shore foam", Color) = (0.83,0.89,0.86,1)
        _FoamStrength ("Shore foam opacity", Range(0,1)) = 0.54
        _FoamWidth ("Shore foam width", Range(1,12)) = 4.5
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "Surface detail"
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
                half4 _DeepColor, _ShallowColor, _CrestColor, _FoamColor, _DetailColor;
                float4 _BankBounds;
                float _Amplitude, _WaveScale, _Speed, _Contrast;
                float _CrestStrength, _FoamStrength, _FoamWidth, _ToneStrength, _BranchFlow;
                float _DetailStrength, _DetailDensity;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float crest : TEXCOORD1; };
            // Three continuous authored phase fields, not a local direction
            // multiplied by absolute position (which would cause phase seams).
            // M04 LAYOUT02: NE and SE arms converge toward the western arm.
            float ChannelWave(float2 p, float t, float2 flow)
            {
                float2 crossFlow=float2(-flow.y,flow.x);
                float a=dot(p,flow), b=dot(p,crossFlow);
                return sin(a*.235+b*.045-t*1.35)*.70
                    +sin(a*.14-b*.18-t*1.13+1.7)*.26
                    +sin(a*.19+b*.22-t*1.71+3.1)*.12;
            }
            float2 BranchWeights(float2 relative)
            {
                float mixWidth=lerp(150.0,42.0,smoothstep(80.0,430.0,relative.x));
                return float2(smoothstep(-180.0,380.0,relative.x),smoothstep(-mixWidth,mixWidth,relative.y));
            }
            float RiverHeight(float2 xz, float t)
            {
                float2 relative=xz-float2(-65,-65);
                float2 p=relative*_WaveScale;
                float west=ChannelWave(p,t,float2(-1,0));
                float northeast=ChannelWave(p,t,float2(-.83,-.557763));
                float southeast=ChannelWave(p,t,float2(-.83,.557763));
                // Blend HEIGHT, not direction or phase, through the confluence.
                // Narrowing the N/S blend away from the junction separates the arms.
                float2 weights=BranchWeights(relative);
                float localHeight=lerp(west,lerp(southeast,northeast,weights.y),weights.x);
                // Zero gives a single west-going comparison direction.
                return lerp(west,localHeight,_BranchFlow);
            }
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 ws=TransformObjectToWorld(positionOS);
                float2 uv=(ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 field=SAMPLE_TEXTURE2D_LOD(_BankMap,sampler_BankMap,uv,0).rg;
                float fade=smoothstep(1.0,13.0,field.g*64)*smoothstep(.2,4.0,field.r*32);
                float t=_Time.y*_Speed;
                float height=RiverHeight(ws.xz,t);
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
            // The dominant wave phase also drives a narrow light band. A
            // sparse, anisotropic envelope breaks it into short crest fragments.
            // Evaluate in world space, independently of camera and triangle edges.
            float ChannelDetail(float2 relative, float t, float2 flow)
            {
                float2 crossFlow=float2(-flow.y,flow.x);
                float a=dot(relative,flow), b=dot(relative,crossFlow);
                float phase=(a*.235+b*.045)*_WaveScale-t*1.35;
                float band=smoothstep(.86,.985,sin(phase));
                float2 envelope=float2(a*.042-t*.17,b*.085+11.7);
                float patch=Noise(envelope);
                float cutoff=lerp(.84,.40,_DetailDensity);
                float fragments=smoothstep(cutoff,min(.98,cutoff+.16),patch);
                // Subpixel/overview fade; do not make glitter from tiny crests.
                float resolved=1-smoothstep(.28,.95,fwidth(phase));
                return band*fragments*resolved;
            }
            float RiverDetail(float2 xz, float t)
            {
                float2 relative=xz-float2(-65,-65);
                float2 weights=BranchWeights(relative);
                float west=ChannelDetail(relative,t,float2(-1,0));
                float northeast=ChannelDetail(relative,t,float2(-.83,-.557763));
                float southeast=ChannelDetail(relative,t,float2(-.83,.557763));
                return lerp(west,lerp(west,lerp(southeast,northeast,weights.y),weights.x),_BranchFlow);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // One constant normal per displaced triangle, regardless of vertex sharing.
                float3 n=normalize(cross(ddx(i.ws),ddy(i.ws)));
                n*=n.y<0?-1:1;
                float2 uv=(i.ws.xz-_BankBounds.xy)*_BankBounds.zw;
                float2 field=SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv).rg;
                float depth=field.r*32, shore=field.g*64;
                // More channel/shallows contrast without a glowing shoreline.
                float shallow=(1-smoothstep(.8,24,depth))*(1-smoothstep(16,56,shore));
                half3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow*.82);
                // Extremely low contrast, large-scale color only. No extra
                // bump noise or secondary moving strokes on the water body.
                float body=Noise((i.ws.xz+float2(_Time.y*.65,0))*.018);
                col*=1.0+(body*2.0-1.0)*_ToneStrength;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                float delta=dot(n,sun.direction)-sun.direction.y;
                // Calm base shading; the brighter accent is restricted to high,
                // sun-facing parts of the real waves rather than a moving texture.
                col*=clamp(1+delta*_Contrast,.80,1.23);
                // Blend the color accent across the crest; a broad, weak gate
                // replaces the bright needle-like triangles from mode 5.
                float crest=smoothstep(.38,.88,i.crest)*smoothstep(-.012,.075,delta);
                float patch=smoothstep(.25,.78,Noise(i.ws.xz*.032+float2(_Time.y*.03,19)));
                col=lerp(col,_CrestColor.rgb,crest*patch*_CrestStrength);

                float surfaceDetail=RiverDetail(i.ws.xz,_Time.y*_Speed);
                // Keep glints on the actual wave family, but do not require a
                // perfectly sun-facing triangle: that would recreate needle highlights.
                float waterMask=smoothstep(4,16,shore)*smoothstep(1,5,depth);
                float crestGate=lerp(.55,1,smoothstep(-.05,.60,i.crest));
                col=lerp(col,_DetailColor.rgb,saturate(surfaceDetail*waterMask*crestGate*_DetailStrength));

                // Narrow broken contact foam. Geometry remains pinned at shore.
                // Preserve the original bank foam formula.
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
                col=lerp(col,_FoamColor.rgb,saturate(max(lip,flecks*.70))*_FoamStrength);
                half shadow=lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
