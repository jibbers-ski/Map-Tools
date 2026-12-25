#ifndef ATMOSPHERIC_FOG_INCLUDED
#define ATMOSPHERIC_FOG_INCLUDED

float4 _AtmosphericFogDensity;
float4 _AtmosphericFogLook;
float4 _AtmosphericFogHorizon[3];

static const float AtmosphericFogSkyDistance = 100000.0;
static const float AtmosphericFogGlowAnisotropy = 0.8;

float AtmosphericFogTransmittance(float3 viewDirectionWS, float viewDistance)
{
    float heightFalloff = _AtmosphericFogDensity.y;
    float startDistance = _AtmosphericFogDensity.w;
    float rayLength = max(viewDistance - startDistance, 0.0);
    float rayStartHeight = _WorldSpaceCameraPos.y + viewDirectionWS.y * startDistance;
    float densityAtRayStart = _AtmosphericFogDensity.x * exp(min(-heightFalloff * (rayStartHeight - _AtmosphericFogDensity.z), 40.0));
    float falloffAlongRay = max(heightFalloff * viewDirectionWS.y * rayLength, -40.0);
    float falloffIntegral = abs(falloffAlongRay) > 0.001 ? (1.0 - exp(-falloffAlongRay)) / falloffAlongRay : 1.0 - 0.5 * falloffAlongRay;
    return max(exp(-densityAtRayStart * rayLength * falloffIntegral), _AtmosphericFogLook.x);
}

float3 AtmosphericFogColor(float3 viewDirectionWS)
{
    float2 flatViewDirection = viewDirectionWS.xz * rsqrt(max(dot(viewDirectionWS.xz, viewDirectionWS.xz), 1e-8));
    float sunFacing = saturate(dot(flatViewDirection, _AtmosphericFogLook.zw) * 0.5 + 0.5);
    float3 horizon = sunFacing < 0.5
        ? lerp(_AtmosphericFogHorizon[0].rgb, _AtmosphericFogHorizon[1].rgb, sunFacing * 2.0)
        : lerp(_AtmosphericFogHorizon[1].rgb, _AtmosphericFogHorizon[2].rgb, sunFacing * 2.0 - 1.0);
    float glow = (1.0 - AtmosphericFogGlowAnisotropy) / (1.0 - AtmosphericFogGlowAnisotropy * dot(viewDirectionWS, _MainLightPosition.xyz));
    return horizon + _MainLightColor.rgb * (glow * glow * _AtmosphericFogLook.y);
}

float3 AtmosphericFogInscatter(float3 positionWS, out float transmittance)
{
    float3 cameraToPosition = positionWS - _WorldSpaceCameraPos;
    float viewDistance = length(cameraToPosition);
    float3 viewDirectionWS = cameraToPosition / max(viewDistance, 0.0001);
    transmittance = AtmosphericFogTransmittance(viewDirectionWS, viewDistance);
    return AtmosphericFogColor(viewDirectionWS) * (1.0 - transmittance);
}

float3 ApplyAtmosphericFog(float3 color, float3 positionWS)
{
    float transmittance;
    float3 inscatter = AtmosphericFogInscatter(positionWS, transmittance);
    return color * transmittance + inscatter;
}

#endif
