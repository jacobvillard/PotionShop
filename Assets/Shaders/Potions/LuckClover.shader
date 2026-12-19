Shader "Potions/LuckClover"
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

        // Luck: gold coins: round spots that flash in turn as if spinning, over a green base.
        float4 PotionPattern(float3 p, float t)
        {
            float2 cell = Cell3(p * 3.0 + float3(0.0, t * 0.12, 0.0));
            float spin = abs(sin(t * 1.6 + cell.y * 30.0));
            float coin = smoothstep(0.34, 0.3, cell.x);
            float rim = Line(cell.x - 0.28, 0.05);
            float3 colour = _ColorA.rgb * (0.7 + 0.6 * Fbm3(p * 3.0));
            colour = lerp(colour, _ColorB.rgb * (0.5 + 0.6 * spin), coin);
            return float4(lerp(colour, _ColorC.rgb, saturate(rim * spin + coin * pow(spin, 12.0))), coin * pow(spin, 12.0) * 0.8);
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
