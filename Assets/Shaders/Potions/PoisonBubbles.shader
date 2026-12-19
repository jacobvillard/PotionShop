Shader "Potions/PoisonBubbles"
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

        // Poison: sickly cells of different sizes that rise and pop, with dark gaps between them.
        float4 PotionPattern(float3 p, float t)
        {
            float2 cell = Cell3(p * 3.0 + float3(0.0, -t * 0.35, 0.0));
            float life = frac(cell.y * 7.0 + t * 0.4);
            float radius = life * 0.5;
            float bubble = smoothstep(radius, radius - 0.06, cell.x) * step(life, 0.92);
            float ring = Line(cell.x - radius, 0.06) * (1.0 - life);
            float slime = Fbm3(p * 2.0 + float3(0.0, t * 0.1, 0.0));
            float3 colour = lerp(_ColorA.rgb * (0.4 + slime), _ColorB.rgb, bubble * 0.7);
            return float4(lerp(colour, _ColorC.rgb, ring), ring * 0.7 + bubble * 0.15);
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
