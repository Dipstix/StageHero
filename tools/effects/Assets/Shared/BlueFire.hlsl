// What all parts of the blue static fire share: how far it has come up the lane, and its colours.
#include "Stage.hlsl"
#include "Hole.hlsl"

float Front() { return _Since * 34 - 4; }                         // where the wave is
float Lit(float z) { return _Power * smoothstep(0.5, -0.5, z - Front()); } // the fire is only where the wave has been

float3 Burning(float heat)
{
    float3 c = lerp(float3(0.02, 0.01, 0.16), float3(0.01, 0.13, 0.95), saturate(heat * 1.7));
    c = lerp(c, float3(0.10, 0.62, 1.25), saturate(heat * 2 - 0.75));
    return lerp(c, float3(0.85, 1.1, 1.3), saturate(heat * 2.2 - 1.55)) * saturate(heat * 2.4);
}

// A wave that runs up the lane. A line across it would look like a beat, so this one is a soft hill, and its middle is far ahead of its sides.
float Swell(float x, float behind)
{
    float at = behind - 0.75 * abs(x) - 0.10 * x * x;
    return smoothstep(0, 5, at) * exp(-max(at - 5, 0) * 0.32);
}

struct Point { float4 at : POSITION; float4 extra : TANGENT; };

// Light beside the lane that a bright stage does not wash out: it also hides a good part of what is behind it.
float4 Solid(float3 c) { return float4(c, saturate(1.6 * sqrt(saturate(max(c.r, max(c.g, c.b)))))); }

float4 Shine(float3 c) { return float4(c, saturate(max(c.r, max(c.g, c.b)))); }
