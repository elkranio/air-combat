Shader "AirCombat/AirshowRibbonLite"
{
    Properties
    {
        _HalfWidth ("Effective half width", Float) = 13.5
        _Outside ("Outside corridor", Float) = 0
        [HideInInspector] _SectionCount ("Section count", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-21" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Same capacities as AirshowRibbonLiteView.
            CBUFFER_START(UnityPerMaterial)
                float4 _Segments[160];
                float4 _SectionRanges[6];
                float4 _SectionBounds[6];
                float _SectionOpacity[6];
                float _SectionCount, _HalfWidth, _Outside;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float2 xz : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(world);
                o.xz = world.xz;
                return o;
            }

            float JoinOpacity(float a, float b)
            {
                return 2 * a * b / max(.0001, a + b);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float radius = _HalfWidth + 1;
                float best = radius * radius;
                float along = 0;
                int owner = -1;
                for (int section = 0; section < (int)_SectionCount; section++)
                {
                    if (_SectionOpacity[section] <= 0) continue;
                    float4 bounds = _SectionBounds[section];
                    if (any(i.xz < bounds.xy) || any(i.xz > bounds.zw)) continue;
                    int2 range = (int2)_SectionRanges[section].xy;
                    for (int j = range.x; j < range.y; j++)
                    {
                        float4 segment = _Segments[j];
                        float2 edge = segment.zw - segment.xy;
                        float2 offset = i.xz - segment.xy;
                        float t = saturate(dot(offset, edge) / max(.000001, dot(edge, edge)));
                        float2 delta = offset - edge * t;
                        float distanceSquared = dot(delta, delta);
                        if (distanceSquared >= best) continue;
                        best = distanceSquared;
                        owner = section;
                        along = (j - range.x + t) / (range.y - range.x);
                    }
                }

                // Width comes from the same capsule boundary as the course.
                // Derive antialiasing from the world footprint of one pixel,
                // which stays stable when the nearest segment changes.
                float aa = clamp(max(length(ddx(i.xz)), length(ddy(i.xz))) * .5, .04, .8);
                if (owner < 0) return 0;
                float inset = _HalfWidth - sqrt(best);
                float rail = 1 - smoothstep(.17 - aa, .17 + aa, abs(inset));
                float band = smoothstep(-aa, aa, inset) * saturate(1 - inset / 4.4) * .47;
                float alpha = lerp(band, .81, rail);

                // Both adjoining spans share the opacity at the gate. The
                // fading section reaches zero without a second blend over it.
                float level = _SectionOpacity[owner];
                float before = owner > 0 ? _SectionOpacity[max(0, owner - 1)] : 0;
                float after = owner + 1 < _SectionCount ? _SectionOpacity[min(owner + 1, 5)] : 0;
                float start = lerp(JoinOpacity(before, level), level, smoothstep(0, .34, along));
                float end = lerp(JoinOpacity(level, after), level, smoothstep(0, .34, 1 - along));
                float opacity = along < .5 ? start : end;
                half3 tint = lerp(half3(.36, .81, .95), half3(1, .22, .16), _Outside);
                return half4(tint, saturate(alpha * lerp(1, 1.4, _Outside)) * opacity);
            }
            ENDHLSL
        }
    }
}
