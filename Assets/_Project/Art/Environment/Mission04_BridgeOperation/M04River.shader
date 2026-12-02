Shader "Air Combat/M04 River"
{
    Properties
    {
        _DeepColor ("Channel", Color) = (0.224, 0.416, 0.465, 1)
        _ShallowColor ("Shallows", Color) = (0.29, 0.465, 0.485, 1)
        _CrestColor ("Crests", Color) = (0.45, 0.57, 0.58, 1)
        _FoamColor ("Bank foam", Color) = (0.62, 0.70, 0.68, 1)
        _FlowSpeed ("Current (m/s)", Float) = 6.8
        _CrestStrength ("Crest contrast", Range(0, 1)) = 0.68
        _FoamStrength ("Bank foam opacity", Range(0, 1)) = 0.58
    }

    SubShader
    {
        // Draw after the bed depth is available, then write depth for subsequent effects.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }

        Pass
        {
            Name "River surface"
            Tags { "LightMode" = "UniversalForwardOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _CrestColor;
                half4 _FoamColor;
                float _FlowSpeed;
                half _CrestStrength;
                half _FoamStrength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 river : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                float2 right = TransformObjectToWorldDir(float3(1, 0, 0)).xz;
                float2 downstream = TransformObjectToWorldDir(float3(0, 0, 1)).xz;
                output.river = float2(dot(output.positionWS.xz, right), dot(output.positionWS.xz, downstream));
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Corner(float2 lattice, float2 offset)
            {
                float radius = max(0, 0.5 - dot(offset, offset));
                float2 gradient;
                sincos(Hash(lattice) * TWO_PI, gradient.x, gradient.y);
                float falloff = radius * radius;
                return falloff * falloff * dot(gradient, offset);
            }

            float Noise(float2 p)
            {
                // Three weighted gradients on a triangular lattice.
                const float skew = 0.3660254;
                const float unskew = 0.2113249;
                float2 cell = floor(p + (p.x + p.y) * skew);
                float2 a = p - cell + (cell.x + cell.y) * unskew;
                float2 middle = a.x > a.y ? float2(1, 0) : float2(0, 1);
                float2 b = a - middle + unskew;
                float2 c = a - 1 + 2 * unskew;
                return 65 * (Corner(cell, a) + Corner(cell + middle, b) + Corner(cell + 1, c));
            }

            float BedDepth(float2 uv, float waterY)
            {
                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (raw <= 0.00001) return 30;
                    float clipDepth = raw;
                #else
                    if (raw >= 0.99999) return 30;
                    float clipDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                // Inverse VP preserves the per-pixel ray origin of the orthographic camera.
                float3 bed = ComputeWorldSpacePosition(uv, clipDepth, UNITY_MATRIX_I_VP);
                return waterY - bed.y;
            }

            half BankRim(float2 uv, float waterY)
            {
                float aboveWater = -BedDepth(uv, waterY);
                return smoothstep(0.5, 2, aboveWater) * (1 - smoothstep(17.5, 20, aboveWater));
            }

            float2 Crest(float2 flow, float time)
            {
                // Offset each short crest within its cell. The tapered ends stay inside
                // the cell, so no seam is visible when a mark drifts downstream.
                const float2 cellSize = float2(23, 16);
                float2 p = flow / cellSize;
                float2 cell = floor(p);
                float2 offset = float2(Hash(cell + 19.41), Hash(cell - 13.27));
                float2 shape = float2(Hash(cell + 3.16), Hash(cell - 31.52));
                float2 local = (frac(p) - lerp(0.32, 0.68, offset)) * cellSize;
                float halfLength = lerp(2.6, 6.7, shape.x);
                float end = saturate(1 - abs(local.x) / halfLength);
                float width = lerp(0.7, 1.55, shape.y) * saturate(end * 1.8);
                float slope = lerp(0.24, 0.53, offset.y);
                float bend = (shape.y - 0.5) * 0.37;
                float across = local.y - slope * local.x + bend * abs(local.x);
                float tip = halfLength - abs(local.x);
                float faceEdge = min(tip, min(across, width - across));
                float rimEdge = min(tip, min(across, width * 0.42 - across));
                // Derivatives of flow stay continuous at cell boundaries.
                float aa = max(0.02, 0.48 * max(fwidth(flow.x), fwidth(flow.y)));
                float2 coverage = smoothstep(-aa, aa, float2(faceEdge, rimEdge));
                float phase = time * lerp(0.65, 1.15, shape.y) + Hash(cell + 73.86) * TWO_PI;
                float activity = lerp(0.25, 1, smoothstep(-0.15, 0.88, sin(phase)));
                return coverage * activity * smoothstep(0.43, 0.88, Hash(cell));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;
                float travel = time * _FlowSpeed;
                float2 flow = input.river - float2(0, travel);
                float2 slowFlow = input.river - float2(0, travel * 0.38);
                float broad = Noise(slowFlow * float2(0.029, 0.019));

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = max(0, BedDepth(screenUV, input.positionWS.y));
                half shallow = 1 - smoothstep(0.4, 19, depth);
                half bank = (1 - smoothstep(0.25, 2.8, depth)) * smoothstep(-0.4, 0.4, broad);
                half3 water = lerp(_DeepColor.rgb, _ShallowColor.rgb, shallow);
                half tone = smoothstep(0.15, 0.44, broad) - smoothstep(0.18, 0.47, -broad);
                water *= 1 + tone * 0.12;
                half2 crests = Crest(flow, time) * lerp(0.42, 1, smoothstep(-0.32, 0.46, broad));
                half crestTint = dot(crests, half2(0.40, 0.60)) * _CrestStrength;
                water = lerp(water, _CrestColor.rgb, crestTint + bank * 0.12);

                // Broken foam ribbons stay close to the visible bed and drift slower than the current.
                float foamShape = Noise(slowFlow * float2(0.17, 0.095) + float2(7.4, 19.2));
                float foamDepth = 2.15 + foamShape * 1.1;
                float edgeWidth = clamp(fwidth(depth) * 0.52, 0.08, 0.60);
                half foamBand = 1 - smoothstep(foamDepth - edgeWidth, foamDepth + edgeWidth, depth);
                half foamPatches = smoothstep(0.02, 0.32, foamShape + broad * 0.22);
                // The raised lip can hide the shallow bed on the camera-facing bank.
                // Look across the current within one world unit for the nearby bank rim.
                float2 crossRiver = float2(ddx(input.river.x), ddy(input.river.x));
                float2 bankOffset = crossRiver / max(dot(crossRiver, crossRiver), 0.0001) / _ScaledScreenParams.xy;
                if (depth < 24 && foamPatches > 0 && foamBand < 0.5)
                {
                    half rim = max(BankRim(screenUV - bankOffset, input.positionWS.y),
                                   BankRim(screenUV + bankOffset, input.positionWS.y));
                    foamBand = max(foamBand, rim * 0.52 * (1 - smoothstep(18, 24, depth)));
                }
                water = lerp(water, _FoamColor.rgb, foamBand * foamPatches * _FoamStrength);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(input.positionWS));
                return half4(water * lerp(0.46, 1, shadow), 1);
            }
            ENDHLSL
        }
    }
}
