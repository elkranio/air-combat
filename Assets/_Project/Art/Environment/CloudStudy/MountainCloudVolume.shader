Shader "TridentElite/MountainCloudVolume"
{
    Properties
    {
        _LightColor("Lit facets", Color) = (0.94,0.96,0.98,1)
        _ShadeColor("Shaded facets", Color) = (0.60,0.72,0.83,1)
        _Contrast("Directional contrast", Range(0,1)) = 0.72
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "CloudVolumeForward"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _LightColor, _ShadeColor;
                float _Contrast;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                // Broad blue-grey shade, white crown; no noise, texture or transparency.
                float directional = saturate(dot(n, sun.direction) * 0.5 + 0.5);
                float crown = saturate(n.y * 0.5 + 0.5);
                float shade = saturate(0.10 + _Contrast * (0.66 * directional + 0.34 * crown)
                                      + i.color.r * 0.13);
                return half4(lerp(_ShadeColor.rgb, _LightColor.rgb, shade), 1.0);
            }
            ENDHLSL
        }
        // Static opaque art: participate in a depth prepass if the renderer requests it.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V DepthVert(A a) { V o; o.positionCS = TransformObjectToHClip(a.positionOS.xyz); return o; }
            half4 DepthFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
