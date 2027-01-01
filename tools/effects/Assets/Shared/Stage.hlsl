// What all effects share: what the mod tells them about the song, noise, and simple shapes.
// All places are in the measure of the highway: a fret is 1 wide, y = 0 is the lane, z = 0 is the line of the frets, and z grows away from the player.
#ifndef STAGE_HERO_STAGE
#define STAGE_HERO_STAGE
#include "UnityCG.cginc"

// They are the same for all effects, so the mod sets them once a frame for the whole game. That is why they have such long names.
#define _Scroll _StageHeroScroll
#define _Clock _StageHeroClock
#define _Pulse _StageHeroPulse
#define _Pulses _StageHeroPulses
#define _Streak _StageHeroStreak
#define _Power _StageHeroPower
#define _Since _StageHeroSince
#define _Calm _StageHeroCalm
#define _Simple _StageHeroSimple
#define _Dark _StageHeroDark
#define _Hits _StageHeroHits
#define _HitScrolls _StageHeroHitScrolls
float _Scroll;    // how far the notes have come
float _Clock;     // seconds, for what moves by itself. Slower if the player wants it calm
float _Pulse;     // 1 on a beat and then down to 0, at most two a second. Always 0 if the player wants it calm
float _Pulses;    // how many of them there were, also parts of one
float _Streak;    // from 0 to 1 for a long streak
float _Power;     // from 0 to 1 while Stage Power is on
float _Since;     // for how many seconds it has been on. Always more than a minute if the player wants it calm
float _Calm;      // 1 if the player wants it calm
float _Simple;    // 1 for a computer that needs less work
float _Dark;      // from 0 to 1: how much darker the player wants the lanes
float4 _Hits[8];  // the last notes that were hit: place across, seconds since then, number of the colour, and 1 if there was one
float4 _HitScrolls[8]; // for each of them in x: what _Scroll was when it was hit

#define HALF_LANE 2.51
#define PI 3.14159265

// The colours of the frets, and the last one is that of Stage Power.
float3 FretColor(float index)
{
    float3 c = float3(1.0, 0.33, 0.01);
    c = index < 5 ? float3(1.0, 0.2, 0.01) : c;
    c = index < 4 ? float3(0.01, 0.32, 1.0) : c;
    c = index < 3 ? float3(1.0, 0.72, 0.02) : c;
    c = index < 2 ? float3(1.0, 0.02, 0.05) : c;
    return index < 1 ? float3(0.02, 0.8, 0.1) : c;
}

float Light(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

// Random numbers from 0 to 1. They are made from whole numbers, so they are the same on every graphics card.
uint Mix(uint n) { n = (n ^ 61u) ^ (n >> 16); n *= 9u; n ^= n >> 4; n *= 0x27d4eb2du; return n ^ (n >> 15); }
float Random(int a) { return Mix((uint)a) * (1.0 / 4294967295.0); }
float Random(int2 a) { return Mix((uint)a.x + Mix((uint)a.y)) * (1.0 / 4294967295.0); }
float Random(int3 a) { return Mix((uint)a.x + Mix((uint)a.y + Mix((uint)a.z))) * (1.0 / 4294967295.0); }
float2 Random2(int2 a) { uint n = Mix((uint)a.x + Mix((uint)a.y)); return float2(n & 0xffffu, n >> 16) * (1.0 / 65535.0); }

float Noise(float2 p)
{
    int2 i = (int2)floor(p); float2 f = p - i; f = f * f * (3 - 2 * f);
    return lerp(lerp(Random(i), Random(i + int2(1, 0)), f.x), lerp(Random(i + int2(0, 1)), Random(i + int2(1, 1)), f.x), f.y);
}

float Noise(float3 p)
{
    int3 i = (int3)floor(p); float3 f = p - i; f = f * f * (3 - 2 * f);
    float2 a = float2(lerp(Random(i), Random(i + int3(1, 0, 0)), f.x), lerp(Random(i + int3(0, 1, 0)), Random(i + int3(1, 1, 0)), f.x));
    float2 b = float2(lerp(Random(i + int3(0, 0, 1)), Random(i + int3(1, 0, 1)), f.x), lerp(Random(i + int3(0, 1, 1)), Random(i + int3(1, 1, 1)), f.x));
    a = lerp(a, b, f.z);
    return lerp(a.x, a.y, f.y);
}

float Clouds(float2 p, int detail)
{
    float all = 0, part = 0.5;
    for (int i = 0; i < detail; i++) { all += part * Noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 17.3; part *= 0.5; }
    return all;
}

// For lightning, which jumps to a new place many times a second. It is slow for a player who wants it calm.
float Jump(float often) { return floor(_Clock * (_Calm > 0 ? 1.5 : often)); }

// A fret shows only its last hit, or fast parts would be all rings.
float Newest(int n)
{
    for (int k = 0; k < 8; k++) if (_Hits[k].w > 0 && _Hits[k].x == _Hits[n].x && _Hits[k].y < _Hits[n].y) return 0;
    return 1;
}

float2 Turned(float2 p, float by) { float s = sin(by), c = cos(by); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

// Joins two shapes with a soft seam.
float Join(float a, float b, float soft) { float h = saturate(0.5 + 0.5 * (b - a) / soft); return lerp(b, a, h) - soft * h * (1 - h); }

// Notes travel here, so nothing broad may be bright. What is brighter gets pressed down, more in the middle than at the edges.
float3 UnderNotes(float3 c, float across)
{
    float most = lerp(0.17, 0.55, smoothstep(2.0, 2.5, abs(across))) * (1 - 0.4 * _Power); // Stage Power brings light of its own
    float light = max(max(c.r, max(c.g, c.b)) * 0.7, Light(c));
    return c * (most * (1 - exp(-light / most)) / max(light, 1e-4));
}

// The last step of every lane.
float4 Lane(float3 c) { return float4(c * (1 - _Dark), 1); }

struct Corner { float4 at : POSITION; };
struct OnLane { float4 at : SV_POSITION; float3 place : TEXCOORD0; float3 eye : TEXCOORD1; };

OnLane LaneCorner(Corner corner)
{
    OnLane o;
    o.at = UnityObjectToClipPos(corner.at);
    o.place = corner.at.xyz;
    o.eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
    return o;
}
#endif
