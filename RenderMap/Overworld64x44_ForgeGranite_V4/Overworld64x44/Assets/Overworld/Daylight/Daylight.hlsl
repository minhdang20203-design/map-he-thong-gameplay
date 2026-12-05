#ifndef FOOTHILL_DAYLIGHT_INCLUDED
#define FOOTHILL_DAYLIGHT_INCLUDED

float4 _FoothillAmbient;
float4 _FoothillSun;
float4 _FoothillLightClock;

float DaylightHash(float2 cell)
{
    float3 hash = frac(float3(cell.xyx) * 0.1031);
    hash += dot(hash, hash.yzx + 33.33);
    return frac((hash.x + hash.y) * hash.z);
}

float DaylightNoise(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3.0 - 2.0 * t);
    return lerp(lerp(DaylightHash(cell), DaylightHash(cell + float2(1,0)), t.x),
        lerp(DaylightHash(cell + float2(0,1)), DaylightHash(cell + 1.0), t.x), t.y);
}

float SunGleam(float2 world, float2 center, float2 radius, float2 axis, float breakup)
{
    float2 delta = world - center;
    float2 q = float2(dot(delta, axis), dot(delta, float2(-axis.y, axis.x))) / radius;
    return 1.0 - smoothstep(0.13, 1.13, dot(q, q) + breakup);
}

float SunPatches(float2 world)
{
    float phase = _FoothillLightClock.x;
    float2 axis = normalize(float2(0.94, 0.26 + 0.48 * phase));
    float2 crossAxis = float2(-axis.y, axis.x);
    float2 drift = float2((phase - 0.35) * 5.2, (0.5 - phase) * 2.1);
    float2 p = world - drift;
    float2 grain = float2(dot(p, axis), dot(p, crossAxis));
    float field = 0.68 * DaylightNoise(grain * float2(0.21, 0.43) + 7.1)
        + 0.24 * DaylightNoise(grain * float2(0.51, 0.96) + 22.4)
        + 0.08 * DaylightNoise(p * 1.8);
    float breakup = (field - 0.52) * 0.75;
    float patch = smoothstep(0.44, 0.75, field) * 0.72;
    patch = max(patch, SunGleam(p, float2(18.5, 22.4), float2(3.7, 1.05), axis, breakup));
    patch = max(patch, SunGleam(p, float2(26.5, 20.1), float2(4.2, 1.85), axis, breakup));
    patch = max(patch, SunGleam(p, float2(19.6, 15.9), float2(3.2, 1.02), axis, breakup));
    patch = max(patch, 0.78 * SunGleam(p, float2(31.8, 16.8), float2(3.0, 1.4), axis, breakup));
    return patch * (0.82 + 0.18 * DaylightNoise(p * 2.7 - axis * _FoothillLightClock.y * 0.23));
}

half3 ApplyDaylight(half3 color, float2 world, half response, half isGrass)
{
    half patch = SunPatches(world);
    half beam = patch * _FoothillSun.a * response;
    half3 warmth = _FoothillSun.rgb;
    half3 lit = color * (_FoothillAmbient.rgb + warmth * beam);
    lit += warmth * beam * (0.022 + 0.040 * patch);
    if (isGrass > 0.5)
    {
        float2 pixel = floor(world * 32);
        float row = floor(pixel.y / 7.0);
        float2 uv = (pixel + float2(3.0 * DaylightHash(float2(row, 4.7)), 0)) / float2(5.4, 7);
        float2 cell = floor(uv);
        float2 part = frac(uv);
        float seed = DaylightHash(cell + 3.7);
        float height = 0.34 + 0.56 * seed;
        float wind = sin(world.x * 1.12 + world.y * 0.69 - _FoothillLightClock.y * 1.64);
        float stalk = 0.10 + 0.45 * DaylightHash(cell + 17.8) + part.y * (0.26 + 0.18 * wind);
        float blade = (1.0 - smoothstep(0.045, 0.145, abs(part.x - stalk)))
            * step(part.y, height) * smoothstep(0.05, 0.22, part.y);
        float density = smoothstep(0.30, 0.68, DaylightNoise(world * 0.79 + 13.4));
        float tip = blade * smoothstep(height - 0.26, height, part.y);
        float glint = step(0.83, seed) * smoothstep(0.29, 0.82, beam)
            * (0.37 + 0.63 * smoothstep(0.10, 0.97, sin(_FoothillLightClock.y * 1.35 + seed * 39.0)));
        lit += density * (blade * (0.018 * _FoothillAmbient.rgb + 0.093 * warmth * beam)
            + tip * glint * warmth * 0.28);
    }
    return lit;
}

#endif
