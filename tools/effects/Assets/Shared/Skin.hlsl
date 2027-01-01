// What the effects on the skin of a burning hand share. They are drawn once more over the performer's own shape, and only near the fingers.
#ifndef STAGE_HERO_SKIN
#define STAGE_HERO_SKIN
#define ON_STAGE
#include "Fire.hlsl"

#define _Sides _StageHeroSides
float4 _Sides[10]; // for each finger: a way that is across it, and turns with it

struct Skin { float4 at : POSITION; float3 to : NORMAL; };
struct OnSkin { float4 at : SV_POSITION; float3 seen : TEXCOORD0; float3 to : TEXCOORD1; float2 near_ : TEXCOORD2; nointerpolation int finger : TEXCOORD3; }; // the near_ is how much it burns here, and how much of that is the tip of a finger

float FarFrom(float3 p, float3 a, float3 b, out float along) { float3 d = b - a; along = saturate(dot(p - a, d) / max(dot(d, d), 1e-6)); return length(p - a - d * along); }

OnSkin OnHand(Skin i, float thick)
{
    OnSkin o; float3 p = mul(unity_ObjectToWorld, float4(i.at.xyz, 1)).xyz; o.to = normalize(mul((float3x3)unity_ObjectToWorld, i.to)); o.near_ = 0; o.finger = 0;
    for (int n = 0; n < 10; n++)
    {
        float along, far = FarFrom(p, Slot(n, 0, 0), Slot(n, 1, 0), along);
        float burns = _Hands[n].x * saturate(_Heat) * smoothstep(0.075, 0.012, far);
        if (burns > o.near_.x) { o.near_ = float2(burns, burns * along); o.finger = n; }
    }

    o.seen = p; p += o.to * thick * o.near_.x;
    o.at = mul(UNITY_MATRIX_VP, float4(p, 1));
    return o;
}

// Where this is on its finger, in metres: across it, along it, and out of it. So what is drawn with this stays on the skin when the hand moves.
float3 OnFinger(OnSkin i)
{
    clip(i.near_.x - 0.003);
    float3 a = Slot(i.finger, 0, 0), along = normalize(Slot(i.finger, 1, 0) - a + 1e-6), side = _Sides[i.finger].xyz; side = normalize(side - along * dot(side, along) + 1e-6);
    float3 p = i.seen - a; return float3(dot(p, side), dot(p, along), dot(p, cross(along, side))) + i.finger * 0.37;
}

float Rim(OnSkin i) { return 1 - abs(dot(normalize(i.to), normalize(_WorldSpaceCameraPos - i.seen))); }

// How far it is to the nearest and to the next middle of a cell.
float2 Cells(float3 p)
{
    int3 at = (int3)floor(p); float2 f = 9;
    for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
    {
        int3 c = at + int3(x, y, z); float d = length(c + float3(Random(c), Random(c.yzx + 31), Random(c.zxy + 77)) - p);
        f = d < f.x ? float2(d, f.x) : float2(f.x, min(f.y, d));
    }
    return f;
}

// Noise that lies on the skin, from three sides, and moves over it.
float Over3(float3 p, float fine, float quick) { return Noise(float3(p.x, p.y - _Clock * quick, p.z) * fine); }
#endif
