Shader "Potions/StrengthEmber"
{
    Properties
    {
        _ColorA ("Main", Color) = (0.5, 0.5, 0.5, 1)
        _ColorB ("Second", Color) = (1, 1, 1, 1)
        _ColorC ("Highlight", Color) = (1, 1, 1, 1)
        _Fill ("Fill", Range(0, 1)) = 0.62
        _Glow ("Glow", Range(0, 4)) = 1
        _Speed ("Speed", Range(0, 4)) = 1
        _Ghost ("Ghost", Range(0, 1)) = 0
        _WobbleX ("Wobble X", Float) = 0
        _WobbleZ ("Wobble Z", Float) = 0
        _BoundsCenter ("Mesh Bounds Center", Vector) = (0, 0, 0.0427, 0)
        _BoundsExtents ("Mesh Bounds Extents", Vector) = (0.0581, 0.0587, 0.0926, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "PotionCore.hlsl"

        // Strength: thick horizontal muscle-like bands that bulge and flex slowly, with hot glowing seams between them.
        float4 PotionPattern(float3 p, float t)
        {
            float flex = 0.35 * sin(t * 1.4) + 0.2 * sin(atan2(p.z, p.x) * 2.0);
            float band = sin(p.y * 7.0 + flex * 2.0);
            float muscle = smoothstep(-0.6, 0.9, band) * (0.75 + 0.25 * Noise3(p * float3(14.0, 3.0, 14.0)));
            float seam = smoothstep(-0.65, -0.98, band);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, muscle);
            return float4(lerp(colour, _ColorC.rgb, seam), seam * (0.6 + 0.4 * sin(t * 1.4)));
        }

        #include "PotionPass.hlsl"
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex PotionVert
            #pragma fragment PotionFrag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex PotionVert
            #pragma fragment PotionDepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
