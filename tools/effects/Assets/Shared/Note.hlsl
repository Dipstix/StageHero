// A note of our own. The game draws all notes of one shape at once, and has a list with their places. This is how it wants to be drawn.
#ifndef STAGE_HERO_NOTE
#define STAGE_HERO_NOTE
#include "Stage.hlsl"

#ifndef ONE_BY_ONE // the test pictures have no such list
StructuredBuffer<float4x4> _InstanceTransforms;
cbuffer UnityDrawCallInfo { int unity_BaseInstanceID; int unity_InstanceCount; }
#endif
float4x4 _ModelTransform;
float _Color; // number of the fret, 5 for all of them in Stage Power, 6 for an open note, and 7 for one that fills Stage Power
float _Kind;  // 0 to strum, 1 without a strum, 2 to tap
float _Open;  // 1 for an open note

// How each kind looks in every set, as players know it from the game: full of its colour with a dark middle to strum, a white light with
// little colour around it without one, and black with a line and a cross in its colour to tap. Each has a shape of its own too (EffectShape).
#define STRUM (_Kind < 0.5)
#define HOPO (_Kind > 0.5 && _Kind < 1.5)
#define TAP (_Kind > 1.5)

struct NoteCorner { float4 at : POSITION; float3 normal : NORMAL; float4 extra : TANGENT; uint id : SV_InstanceID; };
struct OnNote
{
    float4 at : SV_POSITION;
    float3 place : TEXCOORD0;                 // in the note
    float3 normal : TEXCOORD1;
    float3 eye : TEXCOORD2;                   // from there to the player
    nointerpolation float part : TEXCOORD3;   // 0 the rim, 1 the glass, 2 the dome, 3 the light around it
    float2 around : TEXCOORD4;                // how far around from 0 to 1, and how far out
    nointerpolation float own : TEXCOORD5;    // a number of its own, from 0 to 1
    float up : TEXCOORD6;                     // how high, without the lean
};

OnNote Placed(NoteCorner corner, bool isLight)
{
    OnNote o;
    float3 local = corner.at.xyz;
#ifdef ONE_BY_ONE
    float4 world = mul(unity_ObjectToWorld, float4(local, 1));
    float3 normal = corner.normal;
    o.own = Random((int)round(unity_ObjectToWorld._m03 * 7 + 90));
#else
    float4x4 to = mul(_InstanceTransforms[corner.id + unity_BaseInstanceID], _ModelTransform);
    float4 world = mul(unity_ObjectToWorld, mul(to, float4(local, 1)));
    float3 normal = normalize(mul((float3x3)to, corner.normal));
    o.own = Random((int)round(to._m03 * 7 + 90));
#endif
    // each pass draws only its own part
    o.at = (corner.extra.x > 2.5) == isLight ? mul(UNITY_MATRIX_VP, world) : float4(0, 0, -10, 1);
    o.place = local; o.normal = normal;
    o.eye = _WorldSpaceCameraPos - world.xyz;
    o.part = corner.extra.x; o.around = corner.extra.yz; o.up = corner.extra.w;
    return o;
}

// The colours of the notes, as clear as the game has them.
float3 NoteColor(float index)
{
    float3 c = float3(1.0, 0.36, 0.0);
    c = index < 5 ? float3(0.95, 0.23, 0.0) : c;
    c = index < 4 ? float3(0.0, 0.33, 1.0) : c;
    c = index < 3 ? float3(1.0, 0.78, 0.0) : c;
    c = index < 2 ? float3(0.85, 0.01, 0.025) : c;
    c = index < 1 ? float3(0.0, 0.66, 0.07) : c;
    c = index > 5 ? float3(0.50, 0.51, 0.55) : c;
    return index > 6 ? float3(0.0, 0.62, 0.70) : c;
}

// Where we are in a note. An open note is a small one that was pulled apart, and this puts it together again. EffectShape has the same numbers.
float2 InNote(OnNote i)
{
    float2 p = i.place.xz;
    float reach = HOPO ? 1.25 : STRUM && i.part > 1.5 ? 0.45 : 1.76;
    return _Open > 0 ? float2(sign(p.x) * max(abs(p.x) - reach, 0), p.y) / 0.5 : p;
}

// How far off the middle of the lane light may be. Around an open note it is as long as the note.
float2 InLight(OnNote i)
{
    float2 p = i.place.xz;
    float reach = HOPO ? 1.25 : 1.76;
    return _Open > 0 ? float2(sign(p.x) * max(abs(p.x) - reach, 0) * 1.6, p.y * 1.6) : p;
}

// The light a note throws on the lane: a lot without a strum, less to strum, and none to tap.
float3 PoolLight() { return HOPO ? lerp(NoteColor(_Color), 1, 0.25) * 1.4 : STRUM ? NoteColor(_Color) * 0.6 : 0; }

// 0 near the player and 1 at the far end, where lines have to be wider to be seen.
float FarOff(OnNote i) { return saturate((length(i.eye) - 13) / 17); }

// The colour of the note itself. One to strum is brighter at the far end, where only little of it is seen. But a grey one stays dark, or it
// would look like one without a strum.
float3 OwnColor(OnNote i)
{
    bool isGrey = _Color > 5.5 && _Color < 6.5;
    return NoteColor(_Color) * (!STRUM ? 1 : isGrey ? 0.55 : 1 + 0.35 * FarOff(i));
}

// How much of the colour there is on the dark face of a note to tap: a line around it, and a cross.
// "size" is for a cross that needs less room. Its note is smaller too, so the line around it is thinner near the player and wider at the far end.
float TapLines(OnNote i, float2 p, float size)
{
    float far = FarOff(i), out0 = i.around.y, soft = max(fwidth(out0), 0.02);
    float edge = smoothstep(-soft, soft, out0 - lerp(0.88, 0.84, far) + lerp(-0.12, 0.25, far) * (1 - size));
    float2 u = p / float2(0.39, 0.36); if (_Open > 0) u.x = (frac(i.place.x / 0.88) - 0.5) * 0.88 / 0.195;
    float off = min(abs(u.x - u.y), abs(u.x + u.y)) * 0.707, wide = lerp(0.065, 0.080, far) * size, blur = max(fwidth(u.x) + fwidth(u.y), 0.02) * 0.6;
    if (_Open > 0) blur = 0.12;
    return saturate(edge + smoothstep(wide + blur, wide - blur, off) * step(max(abs(u.x), abs(u.y)), 0.52 * size));
}
#endif
