Shader "Potions/LightningArcs"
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

        // Lightning: jagged thin lightning bolts that flicker on and off at random moments.
        float4 PotionPattern(float3 p, float t)
        {
            float strike = floor(t * 6.0);
            float angle = atan2(p.z, p.x);
            float jag = (Noise3(float3(p.y * 6.0, strike, 1.0)) - 0.5) * 1.8 + (Noise3(float3(p.y * 18.0, strike, 5.0)) - 0.5) * 0.6;
            float bolt = Line(sin(angle + jag + Hash31(float3(strike, 1.0, 2.0)) * 6.0), 0.07);
            float halo = Line(sin(angle + jag + Hash31(float3(strike, 1.0, 2.0)) * 6.0), 0.45);
            float on = step(0.35, Hash31(float3(strike, 7.0, 3.0)));
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, Fbm3(p * 2.5 + t * 0.2) * 0.6 + halo * on * 0.4);
            return float4(lerp(colour, _ColorC.rgb, bolt * on), bolt * on + halo * on * 0.3);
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
