Shader "Potions/ForesightClock"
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

        // Foresight: clock-like tick marks around the vertical axis with one bright hand sweeping around.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x) / 6.2832 + 0.5;
            float ticks = smoothstep(0.1, 0.04, abs(frac(angle * 12.0) - 0.5)) * step(abs(p.y + 0.35), 0.16);
            float sweep = frac(angle - floor(t * 2.0) / 24.0);
            float hand = smoothstep(0.96, 0.985, sweep);
            float trail = pow(sweep, 5.0);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, trail * 0.8);
            return float4(lerp(colour, _ColorC.rgb, saturate(ticks + hand)), hand + ticks * 0.5);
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
