#ifndef FOOTHILL_MEADOW_SHADE_INCLUDED
#define FOOTHILL_MEADOW_SHADE_INCLUDED

#include "../Daylight/Daylight.hlsl"

half3 ShadeMeadow(half3 diffuse, float2 world)
{
    half local = SunPatches(world);
    half light = local * (0.76 + 0.12 * local) * _FoothillSun.a;
    half3 warmth = _FoothillSun.rgb * half3(1.0, 0.97, 0.95);
    half3 response = _FoothillAmbient.rgb + warmth * light;
    return diffuse * response + warmth * light * 0.021;
}
#endif
