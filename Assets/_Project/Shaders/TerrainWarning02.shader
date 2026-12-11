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

            // The pattern is anchored to world coordinates, not to the moving
            // aircraft. Use the dominant axis of the horizontal face contour.
            // Crossfade the two axes near diagonal facets to avoid hard switches.
            float Capsule(float along, float h, float halfLength, float radius, float aa)
            {
                float d = length(float2(max(abs(along)-halfLength,0.0),h));
                return 1.0-smoothstep(max(0.0,radius-aa),radius+aa,d);
            }
            float LinePattern(float coord, float axis, float h, float hAA)
            {
                float metric = max(axis,.6);
                float period = _WarningStyle < 4.5 ? 6.4 : (_WarningStyle < 5.5 ? 3.8 : 9.0);
                float d = (frac(coord/period+0.5)-0.5)*period/metric;
                float aa = clamp(max(hAA,fwidth(coord)*.65/metric),.045,.58);
                if (_WarningStyle < 4.5)
                    return Capsule(d,h,1.65/metric,.57,aa);
                if (_WarningStyle < 5.5)
                    return Capsule(d,h,0.0,.76,aa);
                float dotD = (frac(coord/period)-0.5)*period/metric;
                return max(Capsule(d,h,1.65/metric,.57,aa),Capsule(dotD,h,0.0,.70,aa));
            }
            float ClassicLine(float3 p, float3 n, float h, float aa)
            {
                float2 tangent = abs(float2(n.z,n.x));
                tangent /= max(length(tangent),1e-5);
                float blend = smoothstep(-.10,.10,tangent.x-tangent.y);
                return lerp(LinePattern(p.z,tangent.y,h,aa),LinePattern(p.x,tangent.x,h,aa),blend);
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
                else if (_WarningStyle >= 2.5 && _WarningStyle < 3.5)
                {
                    // C: a thin contour and short inward/high-side hazard strokes.
                    float inset = smoothstep(.18,.65,h)*(1.0-smoothstep(2.7,3.8,h));
                    alpha = max(.77*Stroke(h,.40,aa),.68*hatch*inset);
                    alpha = max(alpha,.10*inset);
                    color = float3(1,.19,.09);
                }
                else if (_WarningStyle >= 3.5)
                {
                    // D/E/F: no continuous rail or solid halo between marks.
                    // The disk, actual surface, altitude and pulse are shared.
                    alpha = .92*ClassicLine(p,n,h,aa);
                    color = float3(1,.13,.085);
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
