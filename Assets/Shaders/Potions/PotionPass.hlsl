#ifndef POTION_PASS_INCLUDED
#define POTION_PASS_INCLUDED

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 pattern : TEXCOORD2;
    float surface : TEXCOORD3; // below zero is liquid, above zero is air
    float fog : TEXCOORD4;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings PotionVert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    // The bottle mesh stands along its local Z axis.
    output.pattern = ((input.positionOS.xyz - _BoundsCenter.xyz) / max(_BoundsExtents.xyz, 1e-5)).xzy;

    // The surface stays level in the world however the bottle is tilted.
    float3 center = TransformObjectToWorld(_BoundsCenter.xyz);
    float3x3 m = (float3x3)UNITY_MATRIX_M;
    float halfHeight = dot(abs(m[1]), _BoundsExtents.xyz);
    float3 offset = output.positionWS - center;
    float height = offset.y + offset.x * _WobbleX * 6.0 + offset.z * _WobbleZ * 6.0;
    output.surface = height / max(halfHeight, 1e-5) - (_Fill * 2.0 - 1.0);
    output.fog = ComputeFogFactor(output.positionCS.z);
    return output;
}

half4 PotionFrag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
{
    clip(-input.surface);
    float t = _Time.y * _Speed;
    float3 normal = normalize(input.normalWS) * (frontFace ? 1.0 : -1.0);
    float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
    float4 pattern = saturate(PotionPattern(input.pattern, t));

    // Seen through the open surface, back faces read as the top of the liquid.
    float3 colour = frontFace ? pattern.rgb : lerp(pattern.rgb, _ColorB.rgb, 0.6) * 1.15;
    float rim = pow(1.0 - saturate(dot(normal, view)), 2.5);
    float foam = smoothstep(-0.07, 0.0, input.surface);
    float shade = 0.72 + 0.28 * saturate(normal.y * 0.5 + 0.5);
    colour = colour * shade + _ColorC.rgb * rim * 0.35 * frontFace;
    colour = lerp(colour, lerp(colour, float3(1, 1, 1), 0.45), foam);
    colour += pattern.rgb * pattern.a * _Glow;
    return half4(MixFog(colour, input.fog), 1.0 - _Ghost);
}

half4 PotionDepthFrag(Varyings input) : SV_Target
{
    clip(-input.surface);
    return 0;
}

#endif
