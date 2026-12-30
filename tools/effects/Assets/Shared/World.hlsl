// For lanes that have a whole world below them: ways to look into it, simple solid shapes, and signs.
#ifndef STAGE_HERO_WORLD
#define STAGE_HERO_WORLD
#include "Stage.hlsl"

struct Look { float3 from, to; float start, fine; }; // from the eye, which is 0. "start" is how far away the lane is, and "fine" how much a pixel sees at 1 away

// The world is tilted: something as high as the eye is seen at the place of the lane that is "down" (an angle) below the player's own horizon.
Look LookInto(OnLane i, float down)
{
    Look l; float3 d = i.place - i.eye;
    l.start = length(d); d /= l.start;
    d.yz = Turned(d.yz, -down);
    l.from = 0; l.to = d; l.fine = max(length(ddx(d)), 1e-5);
    return l;
}

float Box(float2 p, float2 half0) { float2 q = abs(p) - half0; return length(max(q, 0)) + min(max(q.x, q.y), 0); }
float Box(float3 p, float3 half0) { float3 q = abs(p) - half0; return length(max(q, 0)) + min(max(q.x, max(q.y, q.z)), 0); }
float Line(float2 p, float2 a, float2 b) { float2 q = p - a, l = b - a; return length(q - l * saturate(dot(q, l) / dot(l, l))); }
float Line(float3 p, float3 a, float3 b) { float3 q = p - a, l = b - a; return length(q - l * saturate(dot(q, l) / dot(l, l))); }

// 1 inside of a shape and 0 outside, with an edge as soft as a pixel.
float Cover(float d, float fine) { return saturate(0.5 - d / max(fine, 1e-5)); }

// How far a place is from the tubes of a letter. It is 1 wide and 2 high, and has a bit for each of its tubes.
static const float4 Tubes[21] =
{
    float4(0, 2, 1, 2), float4(1, 2, 1, 1), float4(1, 1, 1, 0), float4(0, 0, 1, 0), float4(0, 0, 0, 1), float4(0, 1, 0, 2), float4(0, 1, 0.5, 1),
    float4(0.5, 1, 1, 1), float4(0, 2, 0.5, 1), float4(0.5, 2, 0.5, 1), float4(1, 2, 0.5, 1), float4(0, 0, 0.5, 1), float4(0.5, 0, 0.5, 1), float4(1, 0, 0.5, 1),
    float4(0, 2, 0.6, 2), float4(0.6, 2, 1, 1.5), float4(1, 1.5, 1, 0.5), float4(1, 0.5, 0.6, 0), float4(0.6, 0, 0, 0), float4(1, 1.5, 0.55, 1), float4(0.55, 1, 1, 0.5),
};
float Letter(float2 p, uint tubes)
{
    float near = 9;
    for (int i = 0; i < 21; i++) if ((tubes >> i) & 1u) near = min(near, Line(p, Tubes[i].xy, Tubes[i].zw));
    return near;
}
#endif
