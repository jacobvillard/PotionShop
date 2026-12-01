Shader "PotionShop/Mortar Dust Ribbon"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half across = 2.0h * input.uv.x - 1.0h;
                half along = input.uv.y;
                half curl = sin(along * 47.0h - _Time.y * 8.0h + across * 4.0h);
                half edge = saturate(1.0h - abs(across + curl * 0.12h));
                half wisps = 0.65h + 0.35h * sin(along * 85.0h - _Time.y * 11.0h + across * 7.0h + curl);
                return half4(input.color.rgb, input.color.a * edge * edge * wisps);
            }
            ENDHLSL
        }
    }
}
