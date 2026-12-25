#ifndef JIBBERS_FLEX_INCLUDED
#define JIBBERS_FLEX_INCLUDED

TEXTURE2D(_FlexMotion);
TEXTURE2D(_FlexContact);
TEXTURE2D(_FlexActive);
float4 _FlexFieldA;
float4 _FlexFieldB;
float4 _FlexPokeMotion;
float _FlexPokeAge;

static const float FlexHeightSoftnessMeters = 0.3;
static const float FlexFadeOutSeconds = 2.0;
static const float FlexWindowEdgeFade = 0.1;
static const float FlexMinimumLeverMeters = 0.2;
static const float FlexPokeLeverMeters = 1.0;
static const float FlexMaximumHingeDegrees = 85.0;
static const float FlexBranchHeightSlackPerMeter = 0.3;
static const float FlexBranchMaximumHeightSlackMeters = 0.4;
static const float FlexBranchMaximumLever = 2.0;
static const int FlexBranchSamples = 8;
static const int FlexActiveShift = 3;

struct FlexBend
{
    float3 axis;
    float sine;
    float cosine;
};

float3 FlexRotate(float3 direction, FlexBend bend)
{
    return direction * bend.cosine + cross(bend.axis, direction) * bend.sine + bend.axis * (dot(bend.axis, direction) * (1.0 - bend.cosine));
}

float FlexRamp(float value, float start, float end)
{
    return end > start ? saturate((value - start) / (end - start)) : 1.0;
}

float2 FlexSwing(float2 push, float2 velocity, float age, float limit)
{
    float angular = 6.28318530718 * max(_FlexFrequency, 0.01);
    float damping = clamp(_FlexDamping, 0.0, 0.95);
    float dampedAngular = angular * sqrt(1.0 - damping * damping);
    float2 quadrature = (velocity + push * (damping * angular)) / dampedAngular;
    float amplitude = max(sqrt(dot(push, push) + dot(quadrature, quadrature)), 1e-5);
    float bound = max(limit, 1e-5);
    float sine, cosine;
    sincos(dampedAngular * age, sine, cosine);
    return (push * cosine + quadrature * sine) * (exp(-damping * angular * age) * bound * tanh(amplitude * _FlexStrength / bound) / amplitude);
}

float2 FlexTap(float2 texel, float lowest, float highest, float leverBase, float useLever, float delay, float limit)
{
    float resolution = _FlexFieldA.x;
    float2 wrap = floor(texel / resolution);
    int2 cell = (int2)(texel - wrap * resolution);
    float4 contact = LOAD_TEXTURE2D_LOD(_FlexContact, cell, 0);
    float age = _FlexFieldA.z - contact.x;
    float2 key = wrap + 2048.0;
    float live = (contact.w == key.x * 4096.0 + key.y && age >= 0.0 && age <= _FlexFieldA.w) ? 1.0 : 0.0;
    float gate = live * (1.0 - saturate(max(lowest - contact.z, contact.y - highest) / FlexHeightSoftnessMeters));
    float2 swing = float2(0.0, 0.0);
    UNITY_BRANCH
    if (gate > 0.0)
    {
        float4 motion = LOAD_TEXTURE2D_LOD(_FlexMotion, cell, 0);
        float lever = lerp(1.0, max(contact.y - leverBase, FlexMinimumLeverMeters), useLever);
        swing = FlexSwing(motion.xy, motion.zw, max(age - delay, 0.0), limit * lever) * (gate * saturate((_FlexFieldA.w - age) / FlexFadeOutSeconds) / lever);
    }
    return swing;
}

float2 FlexPoke(float useLever, float delay, float limit)
{
    float2 response = float2(0.0, 0.0);
    UNITY_BRANCH
    if (dot(_FlexPokeMotion, _FlexPokeMotion) > 0.0)
    {
        float pokeLever = lerp(1.0, FlexPokeLeverMeters, useLever);
        response = FlexSwing(_FlexPokeMotion.xy, _FlexPokeMotion.zw, max(_FlexPokeAge - delay, 0.0), limit * pokeLever) / pokeLever;
    }
    return response;
}

float2 FlexResponse(float2 positionXZ, float lowest, float highest, float leverBase, float useLever, float delay, float limit)
{
    float2 response = float2(0.0, 0.0);
    float resolution = _FlexFieldA.x;
    UNITY_BRANCH
    if (resolution >= 1.0)
    {
        float2 texelPosition = positionXZ * _FlexFieldA.y - 0.5;
        float2 corner = floor(texelPosition);
        float2 fromOrigin = corner - _FlexFieldB.xy;
        float edge = min(min(fromOrigin.x, fromOrigin.y), resolution - 2.0 - max(fromOrigin.x, fromOrigin.y));
        UNITY_BRANCH
        if (edge >= 0.0)
        {
            int2 cornerCell = (int2)(corner - floor(corner / resolution) * resolution);
            float lastTouch = LOAD_TEXTURE2D_LOD(_FlexActive, cornerCell >> FlexActiveShift, 0).r;
            UNITY_BRANCH
            if (_FlexFieldA.z - lastTouch <= _FlexFieldA.w)
            {
                float2 blend = texelPosition - corner;
                float2 lower = lerp(FlexTap(corner, lowest, highest, leverBase, useLever, delay, limit), FlexTap(corner + float2(1.0, 0.0), lowest, highest, leverBase, useLever, delay, limit), blend.x);
                float2 upper = lerp(FlexTap(corner + float2(0.0, 1.0), lowest, highest, leverBase, useLever, delay, limit), FlexTap(corner + float2(1.0, 1.0), lowest, highest, leverBase, useLever, delay, limit), blend.x);
                response += lerp(lower, upper, blend.y) * saturate(edge / (resolution * FlexWindowEdgeFade));
            }
        }
    }
    return response;
}

FlexBend ApplyFlex(inout float3 positionWS, float heightAbovePivot)
{
    FlexBend bend;
    bend.axis = float3(1.0, 0.0, 0.0);
    bend.sine = 0.0;
    bend.cosine = 1.0;

    UNITY_BRANCH
    if (_FlexFieldA.x >= 1.0 || dot(_FlexPokeMotion, _FlexPokeMotion) > 0.0)
    {
        float3 pivotWS = GetObjectToWorldMatrix()._m03_m13_m23;
        UNITY_BRANCH
        if (_FlexShape < 0.5)
        {
            float hingeY = pivotWS.y + _FlexHingeHeight;
            float above = positionWS.y - hingeY;
            UNITY_BRANCH
            if (above > 0.0)
            {
                float along = saturate(above / max(_FlexLength, 0.01));
                float slopeLimit = tan(radians(clamp(_FlexMaxAngle, 0.0, FlexMaximumHingeDegrees)));
                float2 slope = FlexPoke(1.0, _FlexWhip * along, slopeLimit) + FlexResponse(pivotWS.xz, hingeY, hingeY + _FlexLength, hingeY, 1.0, _FlexWhip * along, slopeLimit);
                float tangent = length(slope);
                if (tangent > 1e-5)
                    bend.axis = float3(slope.y, 0.0, -slope.x) / tangent;
                sincos(atan(tangent) * lerp(1.0, along, _FlexCurve), bend.sine, bend.cosine);
                float3 hingeWS = float3(pivotWS.x, hingeY, pivotWS.z);
                positionWS = hingeWS + FlexRotate(positionWS - hingeWS, bend);
            }
        }
        else
        {
            float mask = FlexRamp(heightAbovePivot, _FlexHeightStart, _FlexHeightEnd) * FlexRamp(length(positionWS.xz - pivotWS.xz), _FlexRadialStart, _FlexRadialEnd);
            UNITY_BRANCH
            if (mask > 0.0 && (_FlexBranchLength <= 0.0 || _FlexFieldB.z < 0.5))
            {
                float2 touched = FlexResponse(positionWS.xz, positionWS.y, positionWS.y, 0.0, 0.0, 0.0, _FlexMaxDistance);
                UNITY_BRANCH
                if (_FlexBranchLength > 0.0)
                {
                    float2 outward = positionWS.xz - pivotWS.xz;
                    float radial = max(length(outward), 0.01);
                    outward /= radial;
                    UNITY_UNROLL
                    for (int branchSample = 1; branchSample <= FlexBranchSamples; branchSample++)
                    {
                        float sampleRadial = _FlexBranchLength * branchSample / FlexBranchSamples;
                        float lever = min(radial / sampleRadial, FlexBranchMaximumLever);
                        float heightSlack = min(FlexBranchHeightSlackPerMeter * abs(sampleRadial - radial), FlexBranchMaximumHeightSlackMeters);
                        float2 response = FlexResponse(pivotWS.xz + outward * sampleRadial, positionWS.y - heightSlack, positionWS.y + heightSlack, 0.0, 0.0, 0.0, _FlexMaxDistance / lever) * lever;
                        if (dot(response, response) > dot(touched, touched))
                            touched = response;
                    }
                }
                float2 push = (FlexPoke(0.0, 0.0, _FlexMaxDistance) + touched) * mask;
                positionWS.xz += push;
                positionWS.y -= length(push) * _FlexDroop;
            }
        }
    }
    return bend;
}

FlexBend ApplyFlex(inout float3 positionWS)
{
    return ApplyFlex(positionWS, positionWS.y - GetObjectToWorldMatrix()._m13);
}

#endif
