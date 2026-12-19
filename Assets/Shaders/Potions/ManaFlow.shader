Shader "Potions/ManaFlow"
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

        // Mana Restoration: glowing liquid streams flowing upward like a lava lamp, with tiny bright motes.
        float4 PotionPattern(float3 p, float t)
        {
            float3 q = p * float3(2.0, 1.1, 2.0) + float3(0.0, -t * 0.35, 0.0);
            float blob = smoothstep(0.5, 0.58, Noise3(q) * 0.7 + Noise3(q * 1.7 + 3.0) * 0.4);
            float halo = smoothstep(0.35, 0.58, Noise3(q) * 0.7 + Noise3(q * 1.7 + 3.0) * 0.4);
            float mote = smoothstep(0.09, 0.02, Cell3(p * 6.0 + float3(0.0, -t * 0.9, 0.0)).x);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, halo * 0.5 + blob * 0.5);
            return float4(lerp(colour, _ColorC.rgb, saturate(mote + blob * 0.3)), blob * 0.6 + mote);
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
