Shader "Air Combat/River Study 06 Underbody"
{
    Properties
    {
        _DeepColor ("Deep water", Color) = (0.20,0.40,0.49,1)
        _ShallowColor ("Shallow water", Color) = (0.31,0.50,0.53,1)
        _Amplitude ("Wave height", Range(0,2)) = 0.55
        _WaveScale ("Wave frequency", Range(0.25,2)) = 0.60
        _Speed ("Wave animation", Range(0,3)) = 0.48
        _Contrast ("Facet lighting", Range(0,3)) = 1.08
        _CrestColor ("Crest light", Color) = (0.49,0.68,0.72,1)
        _CrestStrength ("Crest light strength", Range(0,1)) = 0.18
        _ToneStrength ("Subtle body color variation", Range(0,0.15)) = 0.045
        _UnderColor ("Underbody tint", Color) = (0.13,0.30,0.34,1)
        _UnderStrength ("Underbody visibility", Range(0,0.6)) = 0.26
        _UnderDepth ("Virtual layer depth", Range(0,12)) = 5
        _UnderSpeed ("Underbody drift", Range(0,4)) = 0.85
        _UnderScale ("Underbody pattern scale", Range(0.25,2)) = 1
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
            Name "River underbody facets"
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
                half4 _DeepColor, _ShallowColor, _CrestColor, _FoamColor, _UnderColor;
                float4 _BankBounds;
                float _Amplitude, _WaveScale, _Speed, _Contrast;
                float _CrestStrength, _FoamStrength, _FoamWidth, _ToneStrength, _BranchFlow;
                float _UnderStrength, _UnderDepth, _UnderSpeed, _UnderScale;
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
            float RiverHeight(float2 xz, float t)
            {
                float2 relative=xz-float2(-65,-65);
                float2 p=relative*_WaveScale;
                float west=ChannelWave(p,t,float2(-1,0));
                float northeast=ChannelWave(p,t,float2(-.83,-.557763));
                float southeast=ChannelWave(p,t,float2(-.83,.557763));
                // Blend HEIGHT, not direction or phase, through the confluence.
                // Narrowing the N/S blend away from the junction separates the arms.
                float mixWidth=lerp(150.0,42.0,smoothstep(80.0,430.0,relative.x));
                float north=smoothstep(-mixWidth,mixWidth,relative.y);
                float arms=smoothstep(-180.0,380.0,relative.x);
                float localHeight=lerp(west,lerp(southeast,northeast,north),arms);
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
            // Slow, elongated color field in an imaginary layer below the surface.
            // Its drift is independent of the actual displaced upper mesh.
            float UnderChannel(float2 p, float2 flow, float t)
            {
                float2 across=float2(-flow.y,flow.x);
                float2 q=float2(dot(p,flow)-t,dot(p,across));
                q*=float2(.013,.032)*_UnderScale;
                return Noise(q+float2(31.7,12.4));
            }
            float UnderField(float2 p, float2 surfaceXZ)
            {
                float t=_Time.y*_UnderSpeed;
                float2 rel=surfaceXZ-float2(-65,-65);
                float width=lerp(150.0,42.0,smoothstep(80.0,430.0,rel.x));
                float north=smoothstep(-width,width,rel.y);
                float arms=smoothstep(-180.0,380.0,rel.x);
                float west=UnderChannel(p,float2(-1,0),t);
                float ne=UnderChannel(p,float2(-.83,-.557763),t);
                float se=UnderChannel(p,float2(-.83,.557763),t);
                return lerp(west,lerp(west,lerp(se,ne,north),arms),_BranchFlow);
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
                float shallow=(1-smoothstep(1,22,depth))*(1-smoothstep(12,48,shore));
                half3 col=lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow*.72);
                // Preserve the upper-layer color variation; the independent
                // virtual underbody is composed below before facet lighting.
                float body=Noise((i.ws.xz+float2(_Time.y*.65,0))*.018);
                col*=1.0+(body*2.0-1.0)*_ToneStrength;
                // Approximate a view ray into a virtual submerged color layer.
                // The normal offset suggests refraction without sampling the scene,
                // adding another mesh, or modifying depth/transparent rendering.
                float3 view=GetWorldSpaceNormalizeViewDir(i.ws);
                float layerDepth=min(depth,_UnderDepth);
                float2 below=i.ws.xz-view.xz*(layerDepth*.62/max(.30,view.y))
                    -n.xz*layerDepth*.60;
                float under=UnderField(below,i.ws.xz);
                float bodyVisibility=smoothstep(1.0,9.0,depth)*smoothstep(2.0,17.0,shore);
                float underMask=smoothstep(.25,.78,under)*bodyVisibility;
                col=lerp(col,_UnderColor.rgb,underMask*_UnderStrength);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                float delta=dot(n,sun.direction)-sun.direction.y;
                // Calm base shading; the brighter accent is restricted to high,
                // sun-facing parts of the real waves rather than a moving texture.
                col*=clamp(1+delta*_Contrast,.82,1.21);
                // Blend the color accent across the crest; a broad, weak gate
                // replaces the bright needle-like triangles from mode 5.
                float crest=smoothstep(.38,.88,i.crest)*smoothstep(-.012,.075,delta);
                float patch=smoothstep(.25,.78,Noise(i.ws.xz*.032+float2(_Time.y*.03,19)));
                col=lerp(col,_CrestColor.rgb,crest*patch*_CrestStrength);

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
                col=lerp(col,_FoamColor.rgb,saturate(max(lip,flecks*.70))*_FoamStrength);
                half shadow=lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
