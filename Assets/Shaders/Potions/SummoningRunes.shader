Shader "Potions/SummoningRunes"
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

        // Summoning: a rotating ring of short rune-like dashes around the vertical axis at two heights.
        float4 PotionPattern(float3 p, float t)
        {
            float row = p.y * 3.2 + 1.6;
            float turn = t * (fmod(abs(floor(row)), 2.0) > 0.5 ? 0.25 : -0.25);
            float2 slot = float2((atan2(p.z, p.x) / 6.2832 + turn) * 10.0, row);
            float3 glyph = float3(floor(slot), 0.0);
            float2 local = frac(slot);
            float2 bits = floor(local * float2(3.0, 5.0));
            float ink = step(0.5, Hash31(glyph + float3(bits, 3.0))) * step(0.12, local.x) * step(local.x, 0.88) * step(0.15, local.y) * step(local.y, 0.85);
            float lit = 0.45 + 0.55 * sin(t * 1.5 + glyph.x * 2.0);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, Fbm3(p * 3.0 + t * 0.2) * 0.5);
            return float4(lerp(colour, _ColorC.rgb, ink * saturate(lit + 0.3)), ink * saturate(lit));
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
