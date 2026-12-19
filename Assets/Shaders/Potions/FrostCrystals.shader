Shader "Potions/FrostCrystals"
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

        // Frost: sharp angular ice crystals from cells, with bright white edges and slow sparkle.
        float4 PotionPattern(float3 p, float t)
        {
            float2 cell = Cell3(p * float3(3.2, 2.2, 3.2));
            float facet = frac(cell.y * 9.0 + dot(p, float3(0.7, 1.1, 0.4)) * (1.0 + cell.y));
            float edge = smoothstep(0.5, 0.75, cell.x);
            float twinkle = smoothstep(0.97, 1.0, sin(t * 1.3 + cell.y * 50.0)) * (1.0 - edge);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, facet);
            return float4(lerp(colour, _ColorC.rgb, saturate(edge + twinkle)), edge * 0.35 + twinkle);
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
