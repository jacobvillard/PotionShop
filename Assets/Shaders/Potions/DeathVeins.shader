Shader "Potions/DeathVeins"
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

        // Death: near black liquid with thin sickly veins that pulse slowly and creep downward.
        float4 PotionPattern(float3 p, float t)
        {
            float n = Fbm3(p * float3(3.0, 2.0, 3.0) + float3(0.0, t * 0.12, 0.0));
            float vein = Line(n - 0.48, 0.035);
            float thin = Line(Fbm3(p * 5.0 + float3(4.0, t * 0.1, 0.0)) - 0.5, 0.02);
            float pulse = 0.35 + 0.65 * pow(abs(sin(t * 0.8 + p.y)), 3.0);
            float3 colour = _ColorA.rgb * (0.5 + n);
            colour = lerp(colour, _ColorB.rgb, saturate(vein + thin * 0.5) * pulse);
            return float4(lerp(colour, _ColorC.rgb, vein * vein * pulse * 0.5), vein * pulse * 0.6);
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
