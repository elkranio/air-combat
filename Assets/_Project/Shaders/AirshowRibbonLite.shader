Shader "AirCombat/AirshowRibbonLite"
{
    Properties
    {
        _HalfWidth ("Effective half width", Float) = 13.5
        _Outside ("Outside corridor", Float) = 0
        [HideInInspector] _SectionCount ("Section count", Float) = 0
        [HideInInspector] _RenderStyle ("Course render style", Float) = 0
        [HideInInspector] _CurrentSection ("Current section", Float) = 0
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
                float _SectionCount, _HalfWidth, _Outside, _RenderStyle, _CurrentSection;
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

            half4 VectorRibbon(float inset, float aa, float distance, float opacity, float approach)
            {
                // A dark floor, a satin shoulder and one fine highlight give
                // depth without a second transparent surface at the seams.
                float inside = smoothstep(-aa, aa, inset);
                float shoulder = 1 - smoothstep(.3, min(5.2, _HalfWidth * .65), inset);
                float rim = 1 - smoothstep(.18 - aa, .18 + aa, abs(inset));
                float seam = min(2.35, _HalfWidth * .3);
                float stitch = 1 - smoothstep(.12, .12 + aa, abs(inset - seam));
                float phase = frac((distance - _Time.y * 1.15) / 18);
                float dash = smoothstep(.06, .12, phase) * (1 - smoothstep(.33, .39, phase));
                float detail = stitch * dash;

                half3 floorTint = lerp(half3(.035, .13, .20), half3(.28, .075, .07), _Outside);
                half3 shoulderTint = lerp(half3(.12, .70, .69), half3(.91, .21, .16), _Outside);
                half3 rimTint = lerp(half3(.74, .97, .94), half3(1, .50, .40), _Outside);
                shoulderTint = lerp(shoulderTint, half3(.91, .62, .31), approach * .56);
                rimTint = lerp(rimTint, half3(1, .83, .52), approach);
                half3 tint = lerp(floorTint, shoulderTint, shoulder);
                tint = lerp(tint, rimTint, saturate(rim + detail * .48));
                float body = inside * (.16 + .34 * shoulder);
                float alpha = lerp(body, .90, rim);
                alpha = max(alpha, detail * .59);
                return half4(tint, saturate(alpha * lerp(1, 1.22, _Outside)) * opacity);
            }

            half4 HolographicRails(float inset, float aa, float distance, float opacity, float active)
            {
                // A fine lit boundary over a dark fringe keeps the center clear
                // and gives the rails contrast against both grass and water.
                float edge = abs(inset);
                float rail = 1 - smoothstep(.24 - aa, .24 + aa, edge);
                float fringe = (1 - smoothstep(.32, .78 + aa, edge)) * .45;
                float phase = frac(distance / 10);
                float dash = smoothstep(.08, .14, phase) * (1 - smoothstep(.60, .68, phase));
                float strength = lerp(.67 + .20 * dash, .98, active);
                float face = rail * strength;
                float alpha = max(face, fringe);
                half3 preview = half3(.34, .82, .99);
                half3 lead = half3(.76, 1, .95);
                half3 ink = lerp(lerp(preview, lead, active), half3(1, .36, .26), _Outside);
                half3 tint = lerp(half3(.035, .15, .22), ink, face / max(.001, alpha));
                return half4(tint, alpha * opacity);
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
                if (_RenderStyle > 1.5)
                {
                    float2 distance = _SectionRanges[owner].zw;
                    float active = owner == (int)_CurrentSection
                        ? smoothstep(0, .13, along) * (1 - smoothstep(.87, 1, along)) : 0;
                    return HolographicRails(inset, aa, lerp(distance.x, distance.y, along), opacity, active);
                }
                if (_RenderStyle > .5)
                {
                    float2 distance = _SectionRanges[owner].zw;
                    // Finish the active accent before the shared section join.
                    float approach = owner == (int)_CurrentSection
                        ? smoothstep(.62, .80, along) * (1 - smoothstep(.91, 1, along)) * (1 - _Outside) : 0;
                    return VectorRibbon(inset, aa, lerp(distance.x, distance.y, along), opacity, approach);
                }
                half3 tint = lerp(half3(.36, .81, .95), half3(1, .22, .16), _Outside);
                return half4(tint, saturate(alpha * lerp(1, 1.4, _Outside)) * opacity);
            }
            ENDHLSL
        }
    }
}
