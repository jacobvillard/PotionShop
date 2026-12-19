Shader "Potions/DisguiseCheck"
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

        // Disguise: a harlequin diamond checker whose colours swap over in a slow travelling wave.
        float4 PotionPattern(float3 p, float t)
        {
            float angle = atan2(p.z, p.x) / 3.1416 * 4.0;
            float2 diamond = float2(angle + p.y * 4.0, angle - p.y * 4.0);
            float check = abs(fmod(abs(floor(diamond.x) + floor(diamond.y)), 2.0));
            float swap = smoothstep(-0.2, 0.2, sin(p.y * 2.0 + t * 0.9));
            float seam = max(Line(abs(frac(diamond.x) - 0.5) - 0.5, 0.06), Line(abs(frac(diamond.y) - 0.5) - 0.5, 0.06));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, abs(check - swap));
            return float4(lerp(colour, _ColorC.rgb, seam), seam * 0.4);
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
