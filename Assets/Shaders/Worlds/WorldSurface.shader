// Vertex coloured, flat shaded surfaces for the worlds. Alpha is how far the wind moves a vertex, uv.x is its glow.
Shader "Worlds/Surface"
{
    Properties
    {
        _Wind ("Wind", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Wind;
        CBUFFER_END

        float3 _LightDirection;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 colour : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float4 colour : TEXCOORD2; // a = glow
            float fog : TEXCOORD3;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            float3 world = TransformObjectToWorld(input.positionOS.xyz);
            float gust = sin(world.x * 0.55 + world.z * 0.4 + _Time.y * 1.7) + 0.4 * sin(world.x * 2.3 + _Time.y * 4.1);
            world.xz += float2(1.0, 0.6) * gust * _Wind * input.colour.a;
            output.positionWS = world;
            output.positionCS = TransformWorldToHClip(world);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.colour = float4(input.colour.rgb, input.uv.x);
            output.fog = ComputeFogFactor(output.positionCS.z);
            return output;
        }

        Varyings ShadowVert(Attributes input)
        {
            Varyings output = Vert(input);
            output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, _LightDirection)));
            return output;
        }

        half4 DepthFrag(Varyings input) : SV_Target { return 0; }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float wrap = saturate(dot(normal, sun.direction) * 0.75 + 0.25);
                float3 light = SampleSH(normal) + sun.color * wrap * lerp(0.35, 1.0, sun.shadowAttenuation);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    light += extra.color * extra.distanceAttenuation * saturate(dot(normal, extra.direction) * 0.8 + 0.2);
                LIGHT_LOOP_END
                #endif

                float3 colour = input.colour.rgb * (light + input.colour.a);
                return half4(MixFog(colour, input.fog), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals

            half4 Normals(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                return half4(normalize(input.normalWS) * (front ? 1.0 : -1.0), 0);
            }
            ENDHLSL
        }
    }
}
