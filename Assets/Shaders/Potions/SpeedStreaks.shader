Shader "Potions/SpeedStreaks"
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

        // Speed: fast thin horizontal streaks racing sideways around the bottle, like motion lines.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x) / 6.2832;
            float lane = floor(p.y * 16.0);
            float id = Hash31(float3(lane, 2.0, 5.0));
            float run = frac(angle + t * (0.35 + id * 0.9) + id);
            float streak = smoothstep(0.35, 1.0, run) * smoothstep(0.5, 0.15, abs(frac(p.y * 16.0) - 0.5)) * step(0.35, id);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.0, 1.0, run * id));
            return float4(lerp(colour, _ColorC.rgb, streak), streak * 0.9);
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
