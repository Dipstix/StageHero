// What the living parts of the bosses' guitars share. Places on a guitar are in metres: the first is from the bridge towards the head, the
// second is up, as someone sees it who stands in front of the player.
#include "Stage.hlsl"

float _Boss; // the number of the guitar, see EffectShape in the mod
#define KEITH 0
#define KICKFLIP 1
#define LORRAINE 2
#define FOREMAN 3
#define CHOIRMASTER 4
#define GOLDIE 5
#define HEADLINER 6
#define PROTELLO 7
#define CHOPULA 8
#define FYRE 9

#define WHEELS 0.007 // how far up the middle of the wheels is, below the deck

float Box(float2 p, float2 size) { float2 q = abs(p) - size; return length(max(q, 0)) + min(max(q.x, q.y), 0); }
float Inside(float far, float soft) { return smoothstep(soft, -soft, far); }

// How lively the player is: from 0.35 to 1.
float Lively() { return saturate(0.35 + 0.45 * _Streak + 0.35 * _Power); }

// All that was hit in the last moments, as one number that falls quickly.
float Struck() { float all = 0; for (int k = 0; k < 8; k++) all += _Hits[k].w * exp(-_Hits[k].y * 5); return min(all, 1.4); }

// Each note that is hit runs along its own string, from the bridge to the head.
float3 Strings(float2 p)
{
    float3 c = 0;
    if (p.x < 0.02 || p.x > 0.95 || abs(p.y) > 0.045) return c;
    float wide = lerp(0.040, 0.030, p.x);
    for (int k = 0; k < 8; k++)
    {
        float age = max(_Hits[k].y, 0); if (_Hits[k].w == 0 || age > 0.8) continue;
        float at = ((_Hits[k].x + 2) / 2.5 - 0.8) * wide, off = abs(p.y - at), run = p.x - age * 3.2;
        c += FretColor(_Hits[k].z) * exp(-off * 420) * (2.4 * exp(-age * 5) + 5 * exp(-run * run * 90)) + FretColor(_Hits[k].z) * exp(-off * 90) * 0.5 * exp(-age * 6);
    }

    return c;
}
