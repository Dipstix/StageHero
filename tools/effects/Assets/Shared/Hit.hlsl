// What the effects for hits share: where their parts are. The shape has three for each of the last hits: a card, a card around the fret, and splinters.
#ifndef STAGE_HERO_HIT
#define STAGE_HERO_HIT
#include "Stage.hlsl"

struct HitPoint { float4 at : POSITION; float4 extra : TANGENT; }; // the extra is the part, the number of the hit, and the place in it
struct OnHit { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float4 hit : TEXCOORD1; nointerpolation float2 part : TEXCOORD2; };

// Nothing to see yet. "p" is the place in the part, from -1 to 1.
OnHit Begin(HitPoint i, float lasts)
{
    OnHit o; int n = (int)i.extra.y;
    o.hit = _Hits[n]; o.part = float2(i.extra.x, n); o.p = i.extra.zw; o.at = float4(0, 0, -10, 1);
    return o;
}

// A fret shows only its last hit, but splinters fly on.
bool IsThere(HitPoint i, float lasts)
{
    int n = (int)i.extra.y;
    return _Hits[n].w > 0 && _Hits[n].y <= lasts && (i.extra.x > 1.5 || Newest(n) > 0);
}

float3 FretPlace(HitPoint i) { return mul(unity_ObjectToWorld, float4(_Hits[(int)i.extra.y].x, 0.06, 0, 1)).xyz; }

// A card that looks at the player and stands on the fret.
float3 Standing(HitPoint i, float wide, float high, float middle) { return FretPlace(i) + UNITY_MATRIX_V[0].xyz * i.at.x * wide + UNITY_MATRIX_V[1].xyz * (i.at.y * high + middle); }

// A card that lies around the fret. The place in it is then in the measure of the highway.
float3 AroundFret(HitPoint i, inout OnHit o) { o.p = i.at.xy * 0.9; return FretPlace(i) + float3(o.p.x, 0, o.p.y); }

// A soft line around the fret, that grows a little and never reaches the next one, for the card above.
float3 FretLight(float2 p, float3 own, float age, float left)
{
    float2 q = abs(p) - float2(0.25, 0.16);
    float far = length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.2, off = far - 0.02 - 0.12 * (1 - exp(-age * 8));
    float3 c = own * (exp(-abs(off) * 20) * 0.38 * left * left + smoothstep(0.02, -0.1, far) * exp(-age * 10) * 0.35);
    return c * smoothstep(0.60, 0.46, abs(p.x)) * smoothstep(0.88, 0.6, abs(p.y));
}

// A splinter: it flies up and out, turns, and falls. The place in it is then how far it has turned.
float3 Splinter(HitPoint i, inout OnHit o, float lasts, float small, float more)
{
    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
    int n = (int)i.extra.y; int2 id = int2((int)i.extra.w * 7 + n * 131, (int)(_Hits[n].x * 3) + 9);
    float2 r = Random2(id), s = Random2(id + 77);
    float turn = r.x * 2 * PI, fast = 1.4 + 2.6 * s.x, age = _Hits[n].y;
    float3 at = FretPlace(i) + float3(cos(turn) * fast * 0.55, 2.2 + 2.6 * r.y, sin(turn) * fast * 0.5) * age + float3(0, -5.5, 0) * age * age;
    float spin = age * (14 + 20 * s.y) + r.x * 9, corner = i.extra.z * 2.1 + spin;
    float size = (small + more * s.y) * saturate(1.3 - age / lasts);
    o.p = float2(spin, i.extra.z);
    return at + (right * cos(corner) + up * sin(corner) * (0.35 + 0.65 * abs(cos(spin * 0.7)))) * size;
}
#endif
