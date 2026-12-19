Shader "Potions/LoveHearts"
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

        // Love: small heart shapes or round pink beats that rise slowly and pulse in size.
        float4 PotionPattern(float3 p, float t)
        {
            float2 uv = float2(atan2(p.z, p.x) / 6.2832 * 6.0, p.y * 2.2 - t * 0.3);
            uv.y += 0.5 * fmod(abs(floor(uv.x)), 2.0);
            float2 h = (frac(uv) - 0.5) * (2.9 - 0.5 * pow(abs(sin(t * 2.2 + floor(uv.x))), 4.0));
            h.y -= 0.15;
            float curve = h.y - sqrt(abs(h.x)) * 0.62;
            float heart = smoothstep(0.62, 0.54, h.x * h.x + curve * curve);
            float3 colour = lerp(_ColorA.rgb, _ColorA.rgb * 0.75 + _ColorB.rgb * 0.25, Fbm3(p * 2.0 + t * 0.1));
            return float4(lerp(colour, lerp(_ColorB.rgb, _ColorC.rgb, saturate(h.y + 0.4)), heart), heart * 0.45);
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
