// What the effects for burning fingers share. A fire is a swarm of some hundred small pieces, each with a short life of its own: where it
// begins, how it rises, and what it looks like follow from its number and the time, so nothing has to be remembered. It burns in two
// places: at the frets of the highway, and with ON_STAGE on the fingers of the performer, where every piece begins somewhere on a finger,
// close to where that finger was at that moment. So the fire leans back when a hand moves, but never leaves it.
#ifndef STAGE_HERO_FIRE
#define STAGE_HERO_FIRE
#include "Stage.hlsl"

#define _Heat _StageHeroHeat
#define _Fingers _StageHeroFingers
#define _Hands _StageHeroHands
#define _Trail _StageHeroTrail
#define _TrailAt _StageHeroTrailAt
#define STEPS 32
float _Heat;         // 0 without a streak, from 1 on the first colour, from 2 on the second, and from 3 on the third. It grows between them
float4 _Fingers[5];  // for each fret: how much it burns, from 0 to 1, how much it flares up because of a hit, and a number that is another one after each press
float4 _Hands[10];   // the same for the fingers of the performer, from the thumb of the left hand to the little finger of the right one
float4 _Trail[640];  // where those fingers are and were, in the world: 32 times, each with the middle and the tip of ten fingers
float4 _TrailAt;     // which of the 32 is now, for how many seconds it has been, and how many seconds each of them is
float _SaysWhere;    // 1 for a fire that only tells the camera where it is

#define RIGHT UNITY_MATRIX_V[0].xyz

#ifdef ON_STAGE
  #define UP float3(0, 1, 0)
  float4 FingerOf(int n) { return _Hands[n]; }
  float3 Slot(int n, int end, int back) { return _Trail[((int)_TrailAt.x - back + STEPS * 2) % STEPS * 20 + n * 2 + end].xyz; }

  // Where the middle (0) or the tip (1) of a finger was, so many seconds ago.
  float3 Was(int n, int end, float ago)
  {
      if (ago < _TrailAt.y) return lerp(Slot(n, end, 0), Slot(n, end, 1), ago / _TrailAt.y);
      float k = min((ago - _TrailAt.y) / _TrailAt.z, STEPS - 3); int i = (int)k;
      return lerp(Slot(n, end, i + 1), Slot(n, end, i + 2), k - i);
  }

  #define HIGH 1
  #define LEAPS 0
  #define FLARES 0.35 // how much larger a fire gets because of a hit

  // It is larger from far away, or nobody would see it.
  float Measure() { return pow(clamp(distance(_WorldSpaceCameraPos, Slot(2, 1, 0)) / 3, 1, 4), 0.6); }
#else
  #define UP UNITY_MATRIX_V[1].xyz
  #define FLARES 0.2
  #define HIGH 0.56 // a fire at the frets stays low, or it would be in the way of the notes that come
  #define LEAPS 0.35 // but it goes up a bit with every note that is hit
  float4 FingerOf(int n) { return _Fingers[n]; }
  float Measure() { return 3.5; }
#endif

// The kinds of pieces.
#define LICK 0
#define SPARK 1

struct Piece { float4 at : POSITION; float4 extra : TANGENT; }; // the extra is the kind, the number of the finger, the number of the piece, and which corner it is
struct OnPiece
{
    float4 at : SV_POSITION;
    float2 q : TEXCOORD0;                      // from -1 to 1 across and along
    nointerpolation float4 dice : TEXCOORD1;   // four random numbers, other ones in each of its lives
    nointerpolation float4 life : TEXCOORD2;   // how much of its life is over, how much there is of it, how much it flares up, and its kind
};

float Second() { return smoothstep(1.55, 1.95, _Heat); }
float Third() { return smoothstep(2.55, 2.95, _Heat); }

// One look for each of the three colours of a streak.
float3 Step3(float3 first, float3 second, float3 third) { return lerp(lerp(first, second, Second()), third, Third()); }

// What is known of a piece before anything is drawn.
struct Born { int finger, id, kind; float age, over, size, strength; float4 dice; float3 from, out_; float2 corner; bool is; };

Born BeginPiece(Piece i, float shortest, float longest)
{
    Born b; b.kind = (int)i.extra.x; b.finger = (int)i.extra.y; b.id = (int)i.extra.z; int corner = (int)i.extra.w;
    b.corner = float2(corner % 2 * 2 - 1, corner / 2 * 2 - 1);
    float4 finger = FingerOf(b.finger); b.strength = finger.x * saturate(_Heat);
    float2 always = Random2(int2(b.id * 13 + 5 + b.kind * 977, b.finger * 29 + 3));
    float lasts = lerp(shortest, longest, always.x), turns = _Clock / lasts + always.y * 9;
    b.over = frac(turns); b.age = b.over * lasts;
    int life = (int)floor(turns);
    b.dice = float4(Random2(int2(b.id * 7 + b.finger * 101 + b.kind * 577, life)), Random2(int2(b.id * 11 + b.finger * 211 + 7 + b.kind * 311, life + 17)));
    b.is = b.strength > 0.01 && Random(int2(b.id, b.finger * 3 + 1)) < b.strength * 1.05 && (_Simple < 0.5 || b.id % 2 == 0);
    b.size = Measure() * (0.82 + 0.10 * min(_Heat, 3.4)) * (1 + FLARES * finger.y) * (0.5 + 0.5 * b.strength);
#ifdef ON_STAGE
    float ago = b.age * 0.2; // a flame that stayed where it began would soon hang in the air, far from the hand
    float3 a = Was(b.finger, 0, ago), t = Was(b.finger, 1, ago), along = normalize(t - a + 1e-5);
    float3 any = normalize(float3(b.dice.y - 0.5, b.dice.z - 0.5, b.dice.w - 0.5) + 1e-4);
    b.out_ = normalize(any - along * dot(any, along) + 1e-5);
    b.from = lerp(a, t, sqrt(b.dice.x)) + b.out_ * 0.008; // on the skin, and more of them near the tip
    b.size *= smoothstep(0.11, 0.03, distance(t, Slot(b.finger, 1, 0)) / Measure()); // the hand was too quick for this one
#else
    float turn = b.dice.x * 2 * PI; float2 round_ = float2(cos(turn), sin(turn)); round_ = sign(round_) * pow(abs(round_), 0.6);
    b.out_ = float3(round_.x, 0, round_.y);
    b.from = mul(unity_ObjectToWorld, float4(b.finger - 2 + round_.x * 0.34, 0.03, round_.y * 0.20, 1)).xyz;
#endif
    return b;
}

// Where a piece is some time after it was born. Hot air goes up quicker and quicker, and never straight.
float3 Rises(Born b, float age, float quick, float wild)
{
    float s = b.size;
    float3 p = b.from + b.out_ * age * 0.035 * s + UP * (quick * age + 0.55 * age * age) * HIGH * (1 + LEAPS * FingerOf(b.finger).y) * s * lerp(0.7, 1.2, b.dice.z);
    float high = (quick * age + 0.55 * age * age);
    float3 sway = RIGHT * (sin(high * 21 + b.dice.w * 6 - _Clock * 7) + 0.6 * sin(high * 47 + b.dice.y * 6 - _Clock * 11)) + cross(RIGHT, UP) * sin(high * 25 + b.dice.x * 9 - _Clock * 8);
    return p + sway * wild * smoothstep(0, 0.16, high) * high * s;
}

OnPiece Nothing() { OnPiece o; o.at = float4(0, 0, -10, 1); o.q = 0; o.dice = 0; o.life = 0; return o; }

// A card that looks at the camera and points where the piece is going.
OnPiece Card(Born b, float3 at, float3 to, float wide, float tall)
{
    OnPiece o; float3 along = to - at, look = normalize(_WorldSpaceCameraPos - at);
    along -= look * dot(along, look); along = normalize(along + UP * 1e-4);
    at += cross(along, look) * b.corner.x * wide + along * b.corner.y * tall;
#ifdef ON_STAGE
    at -= look * 0.25 * _SaysWhere; // a bit further away, or one flame would hide the next
#endif
    o.at = mul(UNITY_MATRIX_VP, float4(at, 1));
    o.q = b.corner; o.dice = b.dice; o.life = float4(b.over, b.strength, FingerOf(b.finger).y, b.kind);
    return o;
}

// For the pass in which the camera asks how far away everything is. Stage Tour's blurs what is far away, and without this a flame would be as
// far away as the wall behind it. Where a flame gets thin, fewer and fewer pixels say that they are there, so it has no hard edge.
float4 IsHere(OnPiece i, float seen)
{
    clip(seen - 0.10 - 0.45 * frac(52.98 * frac(dot(floor(i.at.xy), float2(0.0671, 0.00584)))));
    return float4(UNITY_MATRIX_V[2].xyz, 0);
}

// The shape of one small flame: 0 is outside, and 1 is its heart. It is torn into threads, more of them the older it is.
float Lick(float2 q, float4 dice, float over)
{
    float y = q.y * 0.5 + 0.5, seed = dice.y * 40;
    float bend = (Noise(float2(seed, y * 2.2 - _Clock * 3.1)) - 0.5) * 1.1 * y + (Noise(float2(seed + 9, y * 5.5 - _Clock * 5.3)) - 0.5) * 0.45 * y;
    float wide = sqrt(saturate(y * 5)) * pow(saturate(1 - y), 0.8) * 0.85;
    float v = 1 - abs(q.x + bend) / max(wide, 0.02);
    float torn = Noise(float2(q.x * 3.4 + seed, y * 4.2 - _Clock * 4.5 + seed)) * 0.65 + Noise(float2(q.x * 8 + seed, y * 9 - _Clock * 7)) * 0.35;
    return saturate(v * 1.25 - torn * lerp(0.35, 1.5, over)) * smoothstep(0, 0.12, y);
}
#endif
