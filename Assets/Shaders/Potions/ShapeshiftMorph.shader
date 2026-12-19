Shader "Potions/ShapeshiftMorph"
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

        // Shapeshift: large blobs whose noise is warped by more noise so they constantly melt into each other.
        float4 PotionPattern(float3 p, float t)
        {
            float3 warp = float3(Fbm3(p * 1.5 + t * 0.2), Fbm3(p * 1.5 + 5.0 - t * 0.17), Fbm3(p * 1.5 + 9.0));
            float blob = Fbm3(p * 1.4 + warp * 2.6);
            float first = smoothstep(0.42, 0.46, blob);
            float second = smoothstep(0.56, 0.6, blob);
            float rimLine = Line(blob - 0.44, 0.02);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, first);
            return float4(lerp(colour, _ColorC.rgb, second), rimLine * 0.7);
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
