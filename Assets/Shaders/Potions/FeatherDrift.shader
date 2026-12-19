Shader "Potions/FeatherDrift"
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

        // Feather Fall: soft wide curved feather barbs that sway from side to side as they sink slowly.
        float4 PotionPattern(float3 p, float t)
        {
            float sway = sin(t * 0.8 + p.y * 2.0) * 0.5;
            float angle = atan2(p.z, p.x) + sway;
            float quill = Line(sin(angle * 2.0), 0.08);
            float barb = 0.5 + 0.5 * sin(abs(sin(angle * 2.0)) * 5.0 + p.y * 18.0 + t * 1.2);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, barb);
            return float4(lerp(colour, _ColorC.rgb, quill), quill * 0.4 + barb * 0.1);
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
