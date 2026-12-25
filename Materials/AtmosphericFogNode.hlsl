#ifndef ATMOSPHERIC_FOG_NODE_INCLUDED
#define ATMOSPHERIC_FOG_NODE_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
#include "AtmosphericFog.hlsl"
#endif

void ApplyAtmosphericFogNode_float(float3 color, float3 positionWS, out float3 foggedColor)
{
#ifdef SHADERGRAPH_PREVIEW
    foggedColor = color;
#else
    foggedColor = ApplyAtmosphericFog(color, positionWS);
#endif
}

void ApplyAtmosphericFogNode_half(half3 color, float3 positionWS, out half3 foggedColor)
{
#ifdef SHADERGRAPH_PREVIEW
    foggedColor = color;
#else
    foggedColor = ApplyAtmosphericFog(color, positionWS);
#endif
}

#endif
