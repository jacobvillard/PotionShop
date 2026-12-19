Shader "Potions/SleepTide"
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

        // Sleep: slow dark waves that breathe in and out, with a few dim stars.
        float4 PotionPattern(float3 p, float t)
        {
            float breath = sin(t * 0.6) * 0.25;
            float wave = sin(p.y * 5.0 + breath * 6.0 + sin(atan2(p.z, p.x) * 2.0 + t * 0.2) * 0.8);
            float2 cell = Cell3(p * 5.5);
            float star = smoothstep(0.09, 0.01, cell.x) * (0.4 + 0.4 * sin(t + cell.y * 40.0));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, 0.5 + 0.5 * wave);
            return float4(lerp(colour, _ColorC.rgb, saturate(star)), saturate(star) * 0.7);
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
