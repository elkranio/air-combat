Shader "Air Combat/River Study 11 Water Art"
{
    Properties
    {
        _DeepColor ("Channel shadow", Color) = (0.10,0.255,0.34,1)
        _CurrentColor ("Submerged current", Color) = (0.205,0.405,0.445,1)
        _SurfaceColor ("Lit surface", Color) = (0.32,0.51,0.56,1)
        _ShallowColor ("Shallows", Color) = (0.33,0.49,0.45,1)
        _FoamColor ("Bank foam", Color) = (0.73,0.82,0.77,1)
        _Amplitude ("Wave height", Range(0,4)) = 2.15
        _Speed ("Motion", Range(0,2)) = 0.62
        _FacetWeight ("Geometric facets", Range(0,1)) = 0.43
        _FoamStrength ("Bank foam coverage", Range(0,1)) = 0.59
        _BankMap ("Baked depth / bank distance", 2D) = "black" {}
        _BankBounds ("World min XZ / inverse size", Vector) = (0,0,1,1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "Water surface and body"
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
                half4 _DeepColor, _CurrentColor, _SurfaceColor, _ShallowColor, _FoamColor;
                float4 _BankBounds;
                float _Amplitude, _Speed, _FacetWeight, _FoamStrength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ws : TEXCOORD0;
                float4 water : TEXCOORD1;
            };

            // Height, analytical slope in world XZ, and a slower current tone.
            // Keep each wave phase continuous and gently bend it across the channel.
            float4 Channel(float2 p, float t, float2 flow)
            {
                float2 crossFlow = float2(-flow.y, flow.x);
                float a = dot(p, flow), b = dot(p, crossFlow);
                float warp, warpSlope;
                sincos(a*.016 + b*.052 + .7, warp, warpSlope);
                float phaseA = a*.103 + b*.026 + .88*warp - t*.85;
                float phaseB = a*.090 - b*.106 - .55*warp - t*.66 + 1.8;
                float hA, slopeA, hB, slopeB;
                sincos(phaseA, hA, slopeA);
                sincos(phaseB, hB, slopeB);
                float2 warpGradient = (.016*flow + .052*crossFlow) * warpSlope;
                float2 gradA = .103*flow + .026*crossFlow + .88*warpGradient;
                float2 gradB = .090*flow - .106*crossFlow - .55*warpGradient;
                float height = .73*(hA + .13*(hA*hA - .5)) + .27*hB;
                float2 slope = .73*slopeA*(1 + .26*hA)*gradA + .27*slopeB*gradB;
                float current = .74*sin(a*.038 + b*.051 + 1.05*warp - t*.36 + 2.6) + .26*hB;
                return float4(height, slope, current);
            }

            float4 River(float2 xz, float t)
            {
                float2 p = xz - float2(-65,-65);
                if (p.x <= -180.0) return Channel(p,t,float2(-1,0));
                float mixWidth = lerp(150.0,42.0,smoothstep(80.0,430.0,p.x));
                float north = smoothstep(-mixWidth,mixWidth,p.y);
                float4 arms;
                if (north <= 0) arms = Channel(p,t,float2(-.83,.557763));
                else if (north >= 1) arms = Channel(p,t,float2(-.83,-.557763));
                else arms = lerp(Channel(p,t,float2(-.83,.557763)),Channel(p,t,float2(-.83,-.557763)),north);
                if (p.x >= 380.0) return arms;
                return lerp(Channel(p,t,float2(-1,0)),arms,smoothstep(-180.0,380.0,p.x));
            }

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(positionOS);
                float2 uv = (ws.xz - _BankBounds.xy) * _BankBounds.zw;
                float2 bank = SAMPLE_TEXTURE2D_LOD(_BankMap,sampler_BankMap,uv,0).rg;
                // Pin the original footprint and keep crests above the near bed.
                float fade = smoothstep(1.6,15.0,bank.g*64) * smoothstep(.5,5.5,bank.r*32);
                o.water = River(ws.xz,_Time.y*_Speed);
                o.water.xyz *= fade;
                ws.y += o.water.x * _Amplitude;
                o.ws = ws;
                o.positionCS = TransformWorldToHClip(ws);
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
                float2 c = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),
                            lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);
            }

            float Foam(float2 xz, float shore, float depth, float wave)
            {
                float aa = clamp(fwidth(shore)*.75,.28,1.1);
                // Texture work stays in the narrow bank zone.
                if (shore > 15.0 || depth > 25.0) return 0;
                float2 p = xz + float2(.7,.19)*_Time.y*_Speed;
                float broad = Noise(p*.039);
                float fine = Noise(p*.097+float2(11.4,23.7));
                float breakup = .73*broad + .27*fine;
                float lobe = smoothstep(.39,.73,breakup);
                float reach = lerp(1.2,4.7,lobe) + .72*wave;
                float contact = 1 - smoothstep(reach-aa,reach+aa+.85,shore);
                float fringe = smoothstep(reach*.56,reach+aa,shore) *
                    (1-smoothstep(reach+1.5,reach+5.0,shore));
                fringe *= smoothstep(.51,.76,breakup);
                float coverage = contact*(.04+.85*lobe) + .28*fringe;
                return saturate(coverage) * (1-smoothstep(12,24,depth));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = (i.ws.xz - _BankBounds.xy) * _BankBounds.zw;
                float2 bank = SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv).rg;
                float depth = bank.r*32, shore = bank.g*64;
                float3 facet = normalize(cross(ddx(i.ws),ddy(i.ws)));
                facet *= facet.y < 0 ? -1 : 1;
                float2 slope = i.water.yz * _Amplitude;
                float3 smoothNormal = normalize(float3(-slope.x,1,-slope.y));
                // Bound steep triangles at the clipped footprint without losing
                // the flatter facet faces that make the water read as geometry.
                float agreement = smoothstep(.93,.998,dot(smoothNormal,facet));
                float3 n = normalize(lerp(smoothNormal,facet,_FacetWeight*agreement));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float lit = dot(n,sun.direction) - sun.direction.y;
                float crest = smoothstep(-.40,.85,i.water.x);
                float facing = smoothstep(-.15,.16,lit);
                float charge = lerp(.19,.62,crest) * lerp(.50,1.0,facing);

                // One opaque surface. Troughs expose the slower tonal field;
                // the crest and its lit face carry more of the surface tint.
                float current = smoothstep(-.90,.84,i.water.w);
                half3 body = lerp(_DeepColor.rgb,_CurrentColor.rgb,.19+.72*current);
                half3 col = lerp(body,_SurfaceColor.rgb,charge);
                col *= 1 + clamp(lit,-.23,.20)*.77;
                // A broad lit shoulder follows the displaced wave. It shares
                // the same height and normal as the rest of the water.
                float shoulder = smoothstep(.015,.16,lit)*lerp(.30,1,crest);
                col += (_SurfaceColor.rgb-_DeepColor.rgb)*(.24*shoulder);

                float shallows = (1-smoothstep(1,25,depth))*(1-smoothstep(12,53,shore));
                half3 shoal = _ShallowColor.rgb * (.84+.16*current+.16*lit);
                col = lerp(col,shoal,.86*shallows);
                float wetEdge = (1-smoothstep(.7,5.0,shore))*(1-smoothstep(1.5,13,depth));
                col *= 1 - .13*wetEdge;
                col = lerp(col,_FoamColor.rgb,Foam(i.ws.xz,shore,depth,i.water.x)*_FoamStrength);
                half shadow = lerp(sun.shadowAttenuation,1,GetMainLightShadowFade(i.ws));
                return half4(col*lerp(.46,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
