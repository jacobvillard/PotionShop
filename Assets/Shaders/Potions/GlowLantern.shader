Shader "Potions/GlowLantern"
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

        // Glow: a bright warm core at the centre with fireflies drifting around it.
        float4 PotionPattern(float3 p, float t)
        {
            float core = smoothstep(1.1, 0.0, length(float3(p.x * 0.6, p.y + 0.35, p.z * 0.6)));
            float2 cell = Cell3(p * 4.0 + float3(sin(t * 0.5), cos(t * 0.4), sin(t * 0.3)) * 0.6);
            float fly = smoothstep(0.16, 0.02, cell.x) * (0.5 + 0.5 * sin(t * 2.5 + cell.y * 30.0));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, core * (0.85 + 0.15 * sin(t * 2.0)));
            return float4(lerp(colour, _ColorC.rgb, fly), 0.3 + core * 0.5 + fly);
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
