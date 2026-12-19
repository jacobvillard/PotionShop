Shader "Potions/WardHex"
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

        // Magic Ward: a honeycomb-like shield of cells whose edges light up in a wave moving upward.
        float4 PotionPattern(float3 p, float t)
        {
            float2 uv = float2(atan2(p.z, p.x) * 1.9, p.y * 3.6);
            float2 size = float2(1.0, 1.7320508);
            float2 a = frac(uv / size) * size - size * 0.5;
            float2 b = frac(uv / size + 0.5) * size - size * 0.5;
            float2 hex = dot(a, a) < dot(b, b) ? a : b;
            float dist = max(abs(hex.x), dot(abs(hex), float2(0.5, 0.8660254)));
            float edge = smoothstep(0.4, 0.48, dist);
            float wave = smoothstep(0.3, 1.0, sin(p.y * 3.0 - t * 1.6));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, wave * 0.6 + edge * 0.4);
            return float4(lerp(colour, _ColorC.rgb, edge * (0.35 + 0.65 * wave)), edge * wave + 0.05);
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
