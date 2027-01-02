// Cold light: long wisps that curl away from the fingers, and small faces that come out of them.
Shader "StageHero/Fire/Ghost"
{
  Properties { _SaysWhere ("Only says where it is", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+794" }
    HLSLINCLUDE
    #include "../Shared/Fire.hlsl"

    bool IsHaze(float4 dice) { return frac(dice.z * 7.3) < 0.12; }
    bool IsFace(float4 dice) { return frac(dice.x * 9.1) < 0.10; }

    OnPiece Place(Piece i)
    {
        bool isSpark = i.extra.x == SPARK;
        Born b = BeginPiece(i, isSpark ? 1.3 : 0.45, isSpark ? 2.0 : 0.95); if (!b.is) return Nothing();
        if (isSpark)
        {
            bool isFace = IsFace(b.dice); float3 at = Rises(b, b.age * 0.62, 0.16, isFace ? 0.07 : 0.16);
            float wide = (isFace ? lerp(0.014, 0.030, b.dice.y) : 0.0012) * b.size * smoothstep(0, 0.35, b.over);
            return Card(b, at, at + UP + RIGHT * ((b.dice.z - 0.5) * 0.9 + 0.25 * sin(b.age * 4 + b.dice.w * 6)), wide, wide * (isFace ? 1.9 : 1.5));
        }

    #ifdef ON_STAGE
        float age = b.age * 0.8;
    #else
        float age = b.age * 0.6; // not over the notes that come
    #endif
        float3 at = Rises(b, age, 0.16, 0.13), to = Rises(b, age + 0.03, 0.16, 0.13);
        float grows = smoothstep(0, 0.2, b.over), wide = (IsHaze(b.dice) ? 0.040 : lerp(0.009, 0.017, b.dice.w)) * b.size * grows;
        return Card(b, at, to, wide, wide * (IsHaze(b.dice) ? 1.5 : lerp(3.0, 5.0, b.dice.z) * (0.35 + 0.65 * HIGH)));
    }

    float3 Ramp(float h)
    {
        float3 first = lerp(lerp(float3(0.00, 0.16, 0.05), float3(0.05, 0.72, 0.20), smoothstep(0.0, 0.45, h)), float3(0.75, 1.55, 0.75), smoothstep(0.45, 1.0, h));
        float3 second = lerp(lerp(float3(0.12, 0.00, 0.28), float3(0.46, 0.08, 1.10), smoothstep(0.0, 0.45, h)), float3(1.20, 0.80, 1.60), smoothstep(0.45, 1.0, h));
        float3 third = lerp(lerp(float3(0.00, 0.14, 0.24), float3(0.22, 0.75, 0.95), smoothstep(0.0, 0.40, h)), float3(0.95, 1.40, 1.50), smoothstep(0.45, 1.0, h));
        return Step3(first, second, third);
    }

    bool IsSoft(OnPiece i) { return i.life.w == LICK && IsHaze(i.dice); }

    float4 Seen(OnPiece i) : SV_Target
    {
        float over = i.life.x, comes = smoothstep(0, 0.2, over) * smoothstep(1, 0.6, over);
        if (i.life.w == SPARK && !IsFace(i.dice)) return float4(Ramp(0.9) * saturate(1 - dot(i.q, i.q)) * comes, 0);
        if (i.life.w == SPARK) // a skull of light, whose tail is torn
        {
            float2 q = i.q * float2(1, 1.9) + float2(0, 0.85); // the head is the lower half
            float y = q.y, t = _Clock + i.dice.y * 20;
            q.x += (Noise(float2(t * 2, y * 2)) - 0.5) * 0.9 * smoothstep(0.3, 1.6, y);
            float wide = y < 0.1 ? lerp(0.42, 0.72, smoothstep(-0.95, -0.15, y)) : 0.72 * pow(saturate(1 - (y - 0.1) / 2.5), 0.7);
            float v = (wide - abs(q.x)) / 0.72; if (v <= 0 || y < -0.95) discard;
            float torn = Noise(float2(q.x * 5 + i.dice.y * 30, y * 3 - t * 2)) * smoothstep(0.1, 1.2, y);
            float h = saturate(v * 1.4 - torn * 1.3) * smoothstep(-0.95, -0.8, y);
            float2 eye = Turned(float2(abs(q.x) - 0.30, y + 0.12), -0.35); float holes = length(eye / float2(0.19, 0.17)) - 1;
            holes = min(holes, length((q - float2(0, -0.42)) / float2(0.07, 0.10)) - 1);
            float open = 0.05 + lerp(0.05, 0.20, i.dice.w) * smoothstep(0.1, 0.5, over); // it opens its mouth on its way
            holes = min(holes, length((q - float2(0, -0.72)) / float2(0.20, open)) - 1);
            float dark = smoothstep(0.12, -0.10, holes), rim = exp(-abs(holes) * 5) * 0.35;
            float teeth = smoothstep(0.35, 0.15, abs(frac(q.x * 9) - 0.5)) * step(abs(y + 0.72), open * 0.9) * step(abs(q.x), 0.16) * 0.25;
            float3 c = Ramp(saturate(0.35 + h * 0.65 + rim)) * (1 - dark) + Ramp(0.8) * (teeth + exp(-dot(eye, eye) * 420) * 0.9);
            return float4(c, 0.55 + 0.4 * dark) * smoothstep(0, 0.15, h) * comes * 0.92;
        }

        if (IsSoft(i))
        {
            float soft = saturate(1 - dot(i.q, i.q)) * (0.4 + 0.8 * Noise(float2(i.q.x * 2.5 + i.dice.y * 30, i.q.y * 2.5 - _Clock * 2)));
            return float4(Ramp(soft * 0.6) * soft * soft * 0.11 * comes, 0);
        }

        // a wisp of three threads that wind around each other
        float y = i.q.y * 0.5 + 0.5, all = 0, fades = smoothstep(0, 0.15, y) * smoothstep(1, 0.45, y);
        for (int k = 0; k < 3; k++)
        {
            float at = sin(y * (5 + k) + i.dice.y * 20 + k * 2.1 - _Clock * 2.6) * 0.42 * (0.4 + y) + (Noise(float2(y * 4 - _Clock * 1.7, i.dice.x * 30 + k * 7)) - 0.5) * 0.6;
            all += exp(-abs(i.q.x - at) * 17) + 0.10 * exp(-abs(i.q.x - at) * 4);
        }

        float h = saturate(all) * fades * smoothstep(1, 0.8, abs(i.q.x));
        return float4(Ramp(h * (0.85 - 0.45 * over)) * h * 0.36 * comes, h * 0.16 * comes);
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
