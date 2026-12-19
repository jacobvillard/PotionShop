Shader "Potions/DashBolt"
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

        // Dash: sharp chevron arrows moving sideways in quick pulses with a trailing fade.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x) / 6.2832;
            float pulse = t * 0.6 + 0.25 * sin(t * 3.0);
            float arrow = frac(angle * 5.0 + abs(p.y) * 1.8 + pulse * 2.0);
            float head = smoothstep(0.78, 0.86, arrow);
            float trail = smoothstep(0.0, 0.86, arrow) * (1.0 - head);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, trail);
            return float4(lerp(colour, _ColorC.rgb, head), head * 0.8 + trail * 0.15);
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
