Shader "Shop/Ghost"
{
    // A ghost at the round table: see-through in the middle, bright at the edges, thinning into wisps at the hem.
    // _Reveal fades the whole ghost in and out, and the body never becomes solid.
    Properties
    {
        _Color ("Colour", Color) = (0.6, 0.9, 1, 1)
        _Rim ("Rim colour", Color) = (0.9, 1, 1, 1)
        _Reveal ("Reveal", Range(0, 1)) = 1
        _Height ("Height", Float) = 1.2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Rim;
                half _Reveal;
                float _Height;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 p = input.positionOS.xyz;
                // The hem sways; the head stays still.
                float sway = saturate(1.0 - p.y / (_Height * 0.6));
                p.xz += sin(_Time.y * 1.7 + p.y * 6.0 + p.x * 3.0) * 0.025 * sway;
                VertexPositionInputs positions = GetVertexPositionInputs(p);
                output.positionCS = positions.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positions.positionWS);
                output.positionOS = p;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS), v = normalize(input.viewWS);
                float rim = pow(1.0 - saturate(dot(n, v)), 2.2);
                float height = input.positionOS.y / _Height;
                float drift = Noise(input.positionOS * 7.0 + float3(0.0, -_Time.y * 0.6, 0.0));
                // Wisps eat away at the hem.
                float hem = smoothstep(0.02, 0.35, height + (drift - 0.5) * 0.25);
                // A slow breath, so the ghost never settles into a solid shape.
                float breath = 0.75 + 0.25 * sin(_Time.y * 1.3 + input.positionOS.x * 4.0);
                half3 colour = lerp(_Color.rgb, _Rim.rgb, rim);
                half alpha = saturate((0.16 + rim * 0.85) * hem * breath * (0.7 + drift * 0.5)) * _Reveal;
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}
