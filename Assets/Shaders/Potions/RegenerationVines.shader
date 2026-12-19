Shader "Potions/RegenerationVines"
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

        // Regeneration: thin bright green vine lines that grow upward and branch through a darker green liquid.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x);
            float sway = Noise3(float3(p.y * 2.5 - t * 0.3, 3.0, 0.0)) * 1.4;
            float vine = Line(sin(angle * 3.0 + sway * 3.0 + p.y * 2.0), 0.22);
            float branch = Line(sin(angle * 7.0 - p.y * 9.0 + t * 0.4), 0.3) * smoothstep(0.75, 0.2, abs(sin(angle * 1.5 + sway * 1.5)));
            float growth = 0.4 + 0.6 * smoothstep(0.2, 1.0, sin(p.y * 4.0 - t * 1.5));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, saturate(vine + branch * 0.6));
            return float4(lerp(colour, _ColorC.rgb, vine * growth * 0.7), vine * growth * 0.8 + branch * 0.2);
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
