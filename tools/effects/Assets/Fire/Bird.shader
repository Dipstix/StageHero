// The wings of a phoenix, made of a hundred burning feathers, which grow out of the hand and beat at every hit. Loose feathers and fine flames rise around them.
Shader "StageHero/Fire/Bird"
{
  Properties { _SaysWhere ("Only says where it is", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+794" }
    HLSLINCLUDE
    #include "../Shared/Fire.hlsl"

    #define WINGED 30 // how many of the pieces of each finger are feathers of a wing

    OnPiece Place(Piece i)
    {
        bool isSpark = i.extra.x == SPARK, isWing = !isSpark && i.extra.z < WINGED;
        Born b = BeginPiece(i, isSpark ? 1.1 : 0.25, isSpark ? 1.9 : 0.62);
        if (isWing)
        {
        #ifdef ON_STAGE
            if (b.finger > 4) return Nothing(); // only on the neck
            float number = b.id + b.finger * WINGED, count = WINGED * 5; float4 finger = FingerOf(2);
        #else
            float number = b.id, count = WINGED; float4 finger = FingerOf(b.finger);
        #endif
            if (finger.x * saturate(_Heat) < 0.02) return Nothing();
            // each side has rows of feathers that lie over each other: short ones near the arm, and long ones at its end
            float side = (int)number % 2 * 2 - 1, k = floor(number / 2), many = count / 2, first = floor(many * 0.24), next = floor(many * 0.58);
            float row = k < first ? 0 : k < next ? 0.5 : 1, w = k < first ? k / (first - 1) : k < next ? (k - first) / (next - first - 1) : (k - next) / (many - next - 1);
            b.dice = float4(w, Random((int)number), row, Random((int)number + 999));
            float since = -log(max(finger.y, 1e-4)) / 6, beat = since < 0.5 ? sin(saturate(since / 0.42) * PI) : 0, t = _Clock;
            float lift = 0.35 + 0.16 * sin(t * 2.3) - 0.70 * beat, grown = finger.x * lerp(0.62, 1, smoothstep(1, 2.1, _Heat)) * (0.75 + 0.10 * min(_Heat, 3.4));
        #ifdef ON_STAGE
            float s = Measure() * 0.34 * grown; float lag = w * 0.10 + row * 0.03;
            float3 root = (Was(1, 0, lag) + Was(3, 0, lag)) * 0.5 + UP * 0.02;
        #else
            float s = 0.66 * grown; lift += 0.95; float3 root = mul(unity_ObjectToWorld, float4(b.finger - 2, 0.22, 0, 1)).xyz;
        #endif
            // the arm of the wing: up and out, and then a bit down to its end
            float2 arm = float2(0.06 + 0.52 * w, 0.10 + lift * (0.9 * w - 0.25 * w * w) + 0.16 * sin(w * PI));
            float angle = lerp(-1.35, 0.45 + lift * 0.55, pow(w, 1.15)) + (b.dice.w - 0.5) * 0.05 + 0.03 * sin(t * 7 + w * 5);
            float tall = lerp(0.22, 0.50, w) * (row == 0 ? 1 : row == 1 ? 0.30 : 0.58) * (0.92 + 0.16 * b.dice.y);
            float2 to = float2(cos(angle), sin(angle)), mid = arm + to * tall * 0.5;
            float3 at = root + (RIGHT * mid.x * side + UP * mid.y) * s, on = RIGHT * to.x * side + UP * to.y;
            #ifdef ON_STAGE
            float wide = 1;
        #else
            float wide = 2.6; // there are fewer of them
        #endif
            OnPiece o = Card(b, at, at + on, (row == 0 ? 0.040 : row == 1 ? 0.020 : 0.027) * s * wide, tall * 0.5 * s);
            o.life = float4(row, 1, finger.y, 2); return o;
        }

        if (!b.is) return Nothing();
        if (isSpark) // a feather that came loose, and rocks as it goes
        {
            bool isFeather = b.dice.x < 0.45; float rock = sin(b.age * 5 + b.dice.w * 6);
            float3 at = Rises(b, b.age * 0.55, 0.22, 0.12) + RIGHT * rock * 0.02 * b.size;
            float wide = (isFeather ? 0.0062 : 0.0012) * b.size * smoothstep(0, 0.15, b.over);
            return Card(b, at, at + RIGHT * rock * 1.1 + UP, wide, wide * (isFeather ? 3.6 : 2));
        }

        float3 from = Rises(b, b.age, 0.18, 0.08), next = Rises(b, b.age + 0.02, 0.18, 0.08);
        float thick = lerp(0.008, 0.018, b.dice.w * b.dice.w) * b.size * smoothstep(0, 0.14, b.over) * (1 - 0.55 * b.over);
        return Card(b, from, next, thick, thick * lerp(2.0, 3.4, b.dice.z));
    }

    float3 Ramp(float h)
    {
        float3 first = lerp(lerp(float3(0.42, 0.03, 0.00), float3(1.10, 0.34, 0.01), smoothstep(0.0, 0.4, h)), float3(1.9, 1.30, 0.45), smoothstep(0.4, 0.95, h));
        float3 second = lerp(lerp(float3(0.30, 0.00, 0.03), float3(1.10, 0.05, 0.02), smoothstep(0.0, 0.4, h)), float3(1.9, 0.90, 0.15), smoothstep(0.45, 0.95, h));
        float3 third = lerp(lerp(float3(0.14, 0.01, 0.55), float3(0.85, 0.10, 0.95), smoothstep(0.0, 0.35, h)), float3(1.9, 1.35, 0.85), smoothstep(0.40, 0.90, h));
        return Step3(first, second, third);
    }

    // A feather: a shaft, and fine barbs that go up from it at an angle, with a gap here and there.
    float2 Feather(float2 q, float seed)
    {
        float y = q.y * 0.5 + 0.5, x = q.x + 0.25 * (y - 0.4) * (y - 0.4) * sign(seed - 0.5);
        float wide = pow(saturate(y * 2.6), 0.6) * sqrt(saturate((1 - y) * 3.2)) * 0.82, v = 1 - abs(x) / max(wide, 0.02);
        if (v <= 0) return 0;
        float barb = (y * 2.4 - abs(x) * 0.55) * 22, lines_ = 0.55 + 0.45 * sin(barb * 2 * PI * 0.5), gap = smoothstep(0.16, 0.24, Noise(float2(barb * 0.22, seed * 40 + sign(x) * 5)) + 0.5 * v);
        float shaft = exp(-abs(x) * 26) * smoothstep(1, 0.8, y);
        return float2(smoothstep(0, 0.12, v) * lerp(lines_, 1, 0.35) * gap + shaft, shaft);
    }

    bool IsSoft(OnPiece i) { return false; }

    float4 Seen(OnPiece i) : SV_Target
    {
        float over = i.life.x;
        if (i.life.w == 2) // on a wing. Its end burns
        {
            float y = i.q.y * 0.5 + 0.5; float2 f = Feather(i.q, i.dice.y); if (f.x <= 0.01) discard;
            float burns = Noise(float2(i.q.x * 3 + i.dice.y * 30, y * 4 - _Clock * 3.5));
            float ends = smoothstep(1.25, 0.45, y + burns * 0.45); if (ends <= 0) discard;
            float middle = smoothstep(0.95, 0.15, abs(i.q.x)); // its edges are dark, so that each feather stands out from the next
            float h = saturate((0.72 - 0.55 * y + 0.30 * burns) * (0.25 + 0.75 * middle) + 0.55 * f.y);
            return float4(Ramp(h) * (0.35 + 0.65 * middle) * saturate(f.x) * ends * 0.9, saturate(f.x * 1.3) * ends * 0.92);
        }

        if (i.life.w == SPARK && i.dice.x < 0.45) { float2 f = Feather(i.q, i.dice.y); return float4(Ramp(0.85 - 0.5 * over) * f.x, f.x * 0.6) * smoothstep(1, 0.6, over); }
        if (i.life.w == SPARK) return float4(Ramp(1 - 0.5 * over) * saturate(1.2 - dot(i.q, i.q)) * smoothstep(1, 0.7, over) * 1.3, 0);
        float h = Lick(i.q, i.dice, over); if (h <= 0) discard;
        float seen = smoothstep(0, 0.40, h) * smoothstep(1, 0.45, over);
        return float4(Ramp(h * (1.1 - 0.75 * over)) * seen * 0.80, seen * 0.40);
    }
    ENDHLSL

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite Off ZTest LEqual Cull Off Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #pragma multi_compile_local _ ON_STAGE
      ENDHLSL }

    Pass { Tags { "LightMode" = "DepthNormalsOnly" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Here
      #pragma target 4.5
      #pragma multi_compile_local _ ON_STAGE
      float4 Here(OnPiece i) : SV_Target { float4 c = Seen(i); return IsHere(i, IsSoft(i) ? 0 : max(c.r, max(c.g, c.b))); }
      ENDHLSL }
  }
}
