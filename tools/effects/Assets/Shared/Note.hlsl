// A note of our own. The game draws all notes of one shape at once, and has a list with their places. This is how it wants to be drawn.
#ifndef STAGE_HERO_NOTE
#define STAGE_HERO_NOTE
#include "Stage.hlsl"

#ifndef ONE_BY_ONE // the test pictures have no such list
StructuredBuffer<float4x4> _InstanceTransforms;
cbuffer UnityDrawCallInfo { int unity_BaseInstanceID; int unity_InstanceCount; }
#endif
float4x4 _ModelTransform;
float _Color; // number of the fret, and 5 for all of them in Stage Power
float _Kind;  // 0 to strum, 1 without a strum, 2 to tap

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
    o.part = corner.extra.x; o.around = corner.extra.yz;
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
    return index < 1 ? float3(0.0, 0.66, 0.07) : c;
}
#endif
