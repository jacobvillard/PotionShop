// The inside of a large sphere: a gradient, a soft sun or moon, stars and drifting cloud bands.
Shader "Worlds/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.2, 0.5, 0.9, 1)
        _Horizon ("Horizon", Color) = (0.9, 0.95, 1, 1)
        _Below ("Below", Color) = (0.6, 0.8, 0.9, 1)
        [HDR] _Orb ("Sun or moon", Color) = (1, 0.95, 0.8, 1)
        _OrbDirection ("Sun or moon direction", Vector) = (0.3, 0.5, 0.8, 0)
        _OrbSize ("Sun or moon size", Range(0.9, 1)) = 0.995
        _Stars ("Stars", Range(0, 1)) = 0
        _Clouds ("Clouds", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+400" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Top, _Horizon, _Below, _Orb, _OrbDirection;
                float _OrbSize, _Stars, _Clouds;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.direction = world - _WorldSpaceCameraPos;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(float3(i, 1)), Hash(float3(i + float2(1, 0), 1)), f.x),
                    lerp(Hash(float3(i + float2(0, 1), 1)), Hash(float3(i + 1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float3 colour = d.y > 0.0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(d.y), 0.55)) : lerp(_Horizon.rgb, _Below.rgb, pow(saturate(-d.y), 0.4));

                float3 cell = floor(d * 90.0);
                float3 inside = frac(d * 90.0) - 0.5;
                float star = step(0.985, Hash(cell)) * smoothstep(0.3, 0.0, length(inside));
                star *= 0.6 + 0.4 * sin(_Time.y * 2.0 + Hash(cell + 5.0) * 40.0);
                colour += star * _Stars * saturate(d.y * 4.0 + 0.4);

                float orb = dot(d, normalize(_OrbDirection.xyz));
                colour += _Orb.rgb * (smoothstep(_OrbSize, _OrbSize + 0.0015, orb) + pow(saturate(orb), 60.0) * 0.25);

                float2 overhead = d.xz / max(d.y + 0.12, 0.05);
                float cloud = Noise(overhead * 1.3 + _Time.y * 0.02) * 0.6 + Noise(overhead * 3.1 - _Time.y * 0.03) * 0.4;
                cloud = smoothstep(0.5, 0.78, cloud) * smoothstep(0.02, 0.25, d.y);
                colour = lerp(colour, _Horizon.rgb * 1.08, cloud * _Clouds);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}
