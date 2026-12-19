Shader "Potions/HealthPulse"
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

        // Health: soft round red cells that swell and shrink together in a heartbeat rhythm, with pale sparkles.
        float4 PotionPattern(float3 p, float t)
        {
            float beat = pow(abs(sin(t * 1.6)), 6.0) + 0.6 * pow(abs(sin(t * 1.6 + 0.5)), 6.0);
            float2 cell = Cell3(p * 2.6 + float3(0.0, -t * 0.15, 0.0));
            float blood = smoothstep(0.55 + beat * 0.15, 0.25, cell.x);
            float spark = smoothstep(0.12, 0.02, Cell3(p * 6.0 + float3(0.0, -t * 0.5, 0.0)).x);
            float3 colour = lerp(_ColorA.rgb, _ColorB.rgb, blood);
            return float4(lerp(colour, _ColorC.rgb, spark), blood * beat * 0.6 + spark);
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
