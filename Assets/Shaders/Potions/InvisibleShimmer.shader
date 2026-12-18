Shader "Potions/InvisibleShimmer"
{
    Properties
    {
        _ColorA ("Main", Color) = (0.5, 0.5, 0.5, 1)
        _ColorB ("Second", Color) = (1, 1, 1, 1)
        _ColorC ("Highlight", Color) = (1, 1, 1, 1)
        _Fill ("Fill", Range(0, 1)) = 0.62
        _Glow ("Glow", Range(0, 4)) = 1
        _Speed ("Speed", Range(0, 4)) = 1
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

        // Invisibility: almost flat colour with faint moving heat-haze ripples and rare bright glints.
        float4 PotionPattern(float3 p, float t)
        {
            float haze = sin(p.y * 12.0 + Noise3(p * 3.0 + t * 0.4) * 6.0 + t);
            float glint = smoothstep(0.08, 0.01, Cell3(p * 3.5 + float3(t * 0.1, 0.0, 0.0)).x) * step(0.6, sin(t * 2.0 + p.x * 8.0));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, 0.5 + 0.12 * haze);
            return float4(lerp(colour, _ColorC.rgb, saturate(glint + smoothstep(0.9, 1.0, haze) * 0.3)), glint);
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
