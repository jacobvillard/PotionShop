Shader "Potions/NightIris"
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

        // Night Vision: a glowing cat eye: a vertical slit pupil with bright radial iris fibres that narrows and widens.
        float4 PotionPattern(float3 p, float t)
        {
            float2 side = float2(sin(atan2(p.z, p.x) * 2.0) * 0.8, p.y + 0.35);
            float radius = length(side);
            float fibres = 0.5 + 0.5 * sin(atan2(side.y, side.x) * 26.0 + Noise3(p * 5.0) * 5.0);
            float iris = smoothstep(0.62, 0.5, radius);
            float slit = smoothstep(0.02, -0.02, abs(side.x) - (0.1 + 0.07 * sin(t * 0.9)) * saturate(1.0 - side.y * side.y * 4.0));
            float3 colour = lerp(_ColorA.rgb, lerp(_ColorB.rgb, _ColorC.rgb, fibres * (1.0 - radius)), iris);
            colour = lerp(colour, _ColorA.rgb * 0.15, slit * iris);
            return float4(colour, iris * (1.0 - slit) * (0.4 + fibres * 0.4));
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
