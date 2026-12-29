#ifndef AHOY_LAMPS_INCLUDED
#define AHOY_LAMPS_INCLUDED
// How much of an extra light reaches a point past the ship's own walls. Include after URP's Lighting.hlsl; use inside LIGHT_LOOP_BEGIN.
float AhoyLampReach(uint lightIndex, float3 posShip)
{
    #if USE_CLUSTER_LIGHT_LOOP
    int i = lightIndex;
    #else
    int i = GetPerObjectLightIndex(lightIndex);
    #endif
    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
    float4 lamp = _AdditionalLightsBuffer[i].position;
    #else
    float4 lamp = _AdditionalLightsPosition[i];
    #endif
    return lamp.w > 0.5 ? AhoyLampPath(lamp.xyz, posShip) : 1.0;
}
#endif
