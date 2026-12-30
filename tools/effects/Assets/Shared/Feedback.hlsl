// What all parts of the feedback share: the colour of the howl, and the sound that rolls down the lane.
#include "BlueFire.hlsl"
#include "FarEnd.hlsl"

#define HOWL float3(0.10, 1.0, 0.30)

// How loud the howl is: it begins with a bang, and then it grows for as long as Stage Power is on.
float Howl() { return 0.45 + 0.40 * saturate(_Since / 6) + 0.15 * _Pulse; }

// Where a wave of sound is on its way from the amplifiers to the player, and how bright. One for every second beat, and two on the way.
float2 Boom(int n)
{
    float age = frac(_Pulses * 0.5 + n * 0.5);
    return float2(FAR_END - age * 25, _Power * saturate(_Since - 1.1) * smoothstep(0, 0.06, age) * smoothstep(1, 0.75, age) * (1 - _Calm));
}
