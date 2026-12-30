// What all parts of the signal share: its colours, how loud it is along the lane, and when the tower answers.
#include "BlueFire.hlsl"
#include "FarEnd.hlsl"

// from blue to orange, as in the sign of the mod
float3 SignalColor(float far) { return lerp(float3(0.03, 0.42, 1.25), float3(1.1, 0.42, 0.10), smoothstep(0.35, 1, far)); }

// How high the bar with this number is, from 0 to 1.
float Loud(int bar)
{
    float slow = Noise(float2(bar * 0.37 - _Clock * 2.2, 3)), quick = Noise(float2(bar * 1.9, _Clock * 5));
    return 0.12 + 0.88 * slow * slow * (0.55 + 0.45 * quick) + 0.10 * _Pulse;
}

// Where an answer of the tower is on its way to the player, and how bright. There are two on the way, one for every second beat.
float2 Answer(int n)
{
    float age = frac(_Pulses * 0.5 + n * 0.5);
    return float2(FAR_END - age * 25, _Power * saturate(_Since - 1.6) * smoothstep(0, 0.15, age) * smoothstep(1, 0.8, age) * (1 - _Calm));
}
