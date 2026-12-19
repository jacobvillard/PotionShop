Shader "Potions/ResurrectionFeather"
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

        // Resurrection: flame tongues rising from the bottom that fade to bright gold sparks near the top.
        float4 PotionPattern(float3 p, float t)
        {
            float flame = Fbm3(p * float3(4.0, 1.6, 4.0) + float3(0.0, -t * 1.1, 0.0));
            float tongue = smoothstep(p.y * 0.45 + 0.35, p.y * 0.45 + 0.6, flame + 0.2);
            float spark = smoothstep(0.13, 0.02, Cell3(p * 6.0 + float3(0.0, -t * 1.4, 0.0)).x) * smoothstep(-0.4, 0.3, p.y);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, tongue);
            colour = lerp(colour, _ColorC.rgb, saturate(spark + tongue * tongue * smoothstep(0.2, -0.9, p.y)));
            return float4(colour, tongue * 0.5 + spark);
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
