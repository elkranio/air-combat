Shader "AirCombat/ImpactMeshParticles"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 10
        [Toggle] _ZWrite ("Depth write", Float) = 0
        _FacetStrength ("Facet strength", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _FacetStrength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                // Only DAMAGE01 supplies normals and opts in; original impact materials retain exact color.
                if (_FacetStrength > 0.0)
                {
                    float3 n = TransformObjectToWorldNormal(v.normalOS);
                    float light = 0.72 + 0.28 * saturate(dot(n, float3(0.35,0.87,0.35)));
                    o.color.rgb *= lerp(1.0, light, _FacetStrength);
                }
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
