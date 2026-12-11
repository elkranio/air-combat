Shader "Hidden/AirCombat/TerrainWarning02"
{
    Properties
    {
        _WarningCenter ("Player X, section Y, Z, radius", Vector) = (0,78.001,0,22.5)
        _WarningStyle ("Style", Float) = 1
        _WarningStrength ("Pulse", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _WarningCenter;
                float _WarningStyle, _WarningStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }

            float Stroke(float d, float halfWidth, float aa)
            {
                return 1.0 - smoothstep(max(0.0, halfWidth-aa), halfWidth+aa, abs(d));
            }

            // Analytic lines independent of source triangle count and art UVs.
            float RepeatLine(float x, float width)
            {
                float d = abs(frac(x + 0.5) - 0.5);
                float aa = clamp(fwidth(x)*0.65, 0.012, 0.22);
                return (1.0-smoothstep(max(0.0,width-aa),width+aa,d)) * (1.0-smoothstep(0.24,0.65,fwidth(x)));
            }
            float TriGrid(float2 uv)
            {
                float2 q = uv/3.2;
                return max(RepeatLine(q.x,.045),max(RepeatLine(dot(q,float2(.5,.8660254)),.045),
                    RepeatLine(dot(q,float2(.5,-.8660254)),.045)));
            }
            float Hatch(float2 uv)
            {
                return RepeatLine((uv.x+uv.y*.8)/3.2,.09);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.world;
                float3 n = cross(ddx(p),ddy(p));
                n *= rsqrt(max(dot(n,n),1e-12));
                float3 w = abs(n); w = w*w; w /= max(w.x+w.y+w.z,1e-5);
                // Approximate metric distance along the local face to the actual
                // altitude section. A flat ledge cannot expand the band arbitrarily.
                float grade = sqrt(saturate(1.0-n.y*n.y));
                float h = (p.y-_WarningCenter.y)/max(grade,.24);
                float aa = clamp(fwidth(h)*.65,.045,.58);
                float radius = _WarningCenter.w;
                float range = length(p.xz-_WarningCenter.xz);
                float ends = 1.0-smoothstep(max(0.0,radius-2.8),radius,range);

                float grid = TriGrid(p.zy)*w.x + TriGrid(p.xz)*w.y + TriGrid(p.xy)*w.z;
                float hatch = Hatch(p.zy)*w.x + Hatch(p.xz)*w.y + Hatch(p.xy)*w.z;
                float core = Stroke(h,.63,aa);
                float halo = Stroke(h,1.65,aa);
                float alpha = max(.82*core,.20*halo);
                float3 color = float3(1.0,.13,.085);
                if (_WarningStyle > 1.5 && _WarningStyle < 2.5)
                {
                    // B: narrow, slightly inset tactical band with procedural
                    // triangular wire detail and one clear altitude contour.
                    float band = Stroke(h-0.7,2.1,aa);
                    float upperRail = Stroke(h-2.65,.15,aa)*band;
                    alpha = max(.76*Stroke(h,.37,aa),band*(.12+.54*grid));
                    alpha = max(alpha,.46*upperRail);
                    color = lerp(float3(1,.08,.07),float3(1,.36,.25),grid*.45);
                }
                else if (_WarningStyle >= 2.5)
                {
                    // C: a thin contour and short inward/high-side hazard strokes.
                    float inset = smoothstep(.18,.65,h)*(1.0-smoothstep(2.7,3.8,h));
                    alpha = max(.77*Stroke(h,.40,aa),.68*hatch*inset);
                    alpha = max(alpha,.10*inset);
                    color = float3(1,.19,.09);
                }
                alpha *= ends * _WarningStrength;
                clip(alpha-0.004);
                return half4(color,saturate(alpha));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
