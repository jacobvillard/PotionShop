#ifndef POTION_CORE_INCLUDED
#define POTION_CORE_INCLUDED

// Shared bottle maths for every potion. A potion shader defines
//   float4 PotionPattern(float3 p, float t)   rgb = colour, a = glow 0..1
// and then includes PotionPass.hlsl. p spans about -1..1 with p.y pointing up the neck.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _ColorA;
    float4 _ColorB;
    float4 _ColorC;
    float4 _BoundsCenter;
    float4 _BoundsExtents;
    float _Fill;
    float _WobbleX;
    float _WobbleZ;
    float _Glow;
    float _Speed;
    float _Ghost; // 0 is solid. Only the transparent liquids use it.
CBUFFER_END

float Hash31(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float Noise3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x);
    float b = lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x);
    float c = lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x);
    float d = lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x);
    return lerp(lerp(a, b, f.y), lerp(c, d, f.y), f.z);
}

float Fbm3(float3 p)
{
    return Noise3(p) * 0.55 + Noise3(p * 2.03 + 7.1) * 0.3 + Noise3(p * 4.01 + 3.7) * 0.15;
}

// x = distance to the nearest random point (0 at the point), y = random id of that point.
float2 Cell3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float best = 8.0;
    float id = 0.0;
    for (int x = -1; x <= 1; x++)
    for (int y = -1; y <= 1; y++)
    for (int z = -1; z <= 1; z++)
    {
        float3 cell = float3(x, y, z);
        float3 seed = i + cell;
        float3 offset = float3(Hash31(seed), Hash31(seed + 17.3), Hash31(seed + 41.9));
        float3 delta = cell + offset - f;
        float dist = dot(delta, delta);
        if (dist < best) { best = dist; id = offset.x; }
    }
    return float2(sqrt(best), id);
}

float2 Rotate2(float2 v, float angle)
{
    float s = sin(angle);
    float c = cos(angle);
    return float2(c * v.x - s * v.y, s * v.x + c * v.y);
}

// A soft line that is 1 where x is 0 and fades to 0 at the given width.
float Line(float x, float width)
{
    return 1.0 - smoothstep(0.0, width, abs(x));
}

#endif
