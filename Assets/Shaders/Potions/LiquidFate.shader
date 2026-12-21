Shader "Potions/LiquidFate"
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

        // Liquid Fate: three golden threads braid around the bottle and cross, over a dark sky full of slow stars.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x);
            float threads = 0.0;
            for (int i = 0; i < 3; i++)
            {
                float phase = angle + p.y * 4.0 + t * 0.7 + i * 2.0944;
                threads = max(threads, smoothstep(0.94, 0.995, 0.5 + 0.5 * sin(phase)));
            }
            float stars = step(0.985, Hash31(floor(p * 40.0 + float3(0.0, t * 0.6, 0.0))));
            float swirl = Noise3(p * 3.0 + float3(t * 0.2, -t * 0.3, 0.0));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, swirl * 0.6);
            colour = lerp(colour, _ColorC.rgb, saturate(threads + stars));
            return float4(colour, saturate(threads * 0.9 + stars));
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
