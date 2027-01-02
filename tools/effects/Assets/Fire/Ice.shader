// Frost: thin needles of ice that grow out of the fingers, flakes that drift down, and cold mist.
Shader "StageHero/Fire/Ice"
{
  Properties { _SaysWhere ("Only says where it is", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+794" }
    HLSLINCLUDE
    #include "../Shared/Fire.hlsl"

    bool IsMist(float4 dice) { return frac(dice.z * 7.3) < 0.14; }

    OnPiece Place(Piece i)
    {
        bool isSpark = i.extra.x == SPARK;
        Born b = BeginPiece(i, isSpark ? 1.0 : 1.4, isSpark ? 1.0 : 3.0); if (!b.is) return Nothing();
        float s = b.size;
        if (isSpark) // a flake
        {
            float3 at = b.from + b.out_ * 0.03 * s + (b.out_ * 0.07 - UP * 0.10) * b.age * s + RIGHT * sin(b.age * 5 + b.dice.w * 6) * 0.018 * s;
            float turn = b.age * (b.dice.y - 0.5) * 5;
            return Card(b, at, at + RIGHT * sin(turn) + UP * cos(turn), 0.0062 * s * (0.45 + b.dice.w), 0.0062 * s * (0.45 + b.dice.w));
        }

        if (IsMist(b.dice))
        {
            float3 at = b.from + b.out_ * (0.006 + 0.022 * b.age) * s - UP * 0.045 * b.age * b.age * s;
            return Card(b, at, at + RIGHT + UP * b.dice.w, 0.045 * s * (0.4 + b.over), 0.030 * s * (0.4 + b.over));
        }

        if (b.id % 20 < 3) return Nothing();
        // a needle, which stays on its finger, grows and breaks off
    #ifdef ON_STAGE
        float3 a = Slot(b.finger, 0, 0), t = Slot(b.finger, 1, 0), root = lerp(a, t, sqrt(b.dice.x)) + b.out_ * 0.005, to = normalize(b.out_ + normalize(t - a) * (0.3 + 1.2 * b.dice.x) + UP * 0.45);
    #else
        float3 root = b.from, to = normalize(b.out_ * 0.45 + UP * (0.8 + b.dice.y));
    #endif
        float grown = smoothstep(0, 0.16, b.over) * (1 + 0.25 * FingerOf(b.finger).y), tall = lerp(0.008, 0.056, b.dice.w * b.dice.w * b.dice.w) * grown * s;
        root -= UP * smoothstep(0.86, 1, b.over) * 0.05 * s;
        return Card(b, root + to * tall, root + to * tall * 2, lerp(0.0024, 0.0060, b.dice.z) * s * smoothstep(0, 0.1, b.over), tall);
    }

    float3 Deep() { return Step3(float3(0.04, 0.20, 0.46), float3(0.00, 0.26, 0.36), float3(0.16, 0.04, 0.55)); }
    float3 Clear() { return Step3(float3(0.50, 0.90, 1.25), float3(0.12, 1.05, 0.95), float3(0.75, 0.45, 1.45)); }

    bool IsSoft(OnPiece i) { return i.life.w == LICK && IsMist(i.dice); }

    float4 Seen(OnPiece i) : SV_Target
    {
        float over = i.life.x;
        if (i.life.w == SPARK) // six arms with small branches
        {
            float far = length(i.q), turn = atan2(i.q.y, i.q.x) / (PI / 3); turn = abs(frac(turn) - 0.5) * 2; // 1 on an arm
            float across = (1 - turn) * far * 0.52, arm = smoothstep(0.075, 0.03, across);
            float branch = smoothstep(0.06, 0.02, abs(frac(far * 3.2 - across * 2.6) - 0.5) * 0.3) * smoothstep(0.30, 0.10, across) * step(0.2, far);
            float c = max(arm, branch * 0.8) * smoothstep(1, 0.9, far) * smoothstep(0, 0.1, over) * smoothstep(1, 0.7, over);
            return float4((Clear() * 0.5 + 0.6) * c, c * 0.5);
        }

        if (IsSoft(i))
        {
            float soft = saturate(1 - dot(i.q, i.q)); soft *= soft * Noise(float2(i.q.x * 2.2 + i.dice.y * 30 - _Clock * 0.4, i.q.y * 2.2));
            return float4(Clear() * soft * 0.12 * smoothstep(0, 0.2, over) * smoothstep(1, 0.4, over), 0);
        }

        float y = i.q.y * 0.5 + 0.5, wide = lerp(1, 0.72, y) * saturate((1 - y) * 5), u = i.q.x / max(wide, 0.01);
        float aa = fwidth(u) + 1e-3, inside = smoothstep(1, 1 - aa * 1.5, abs(u)); if (inside <= 0) discard;
        float ridge = 0.25 * sin(i.dice.y * 20), face = u < ridge ? 0.9 : 0.25; // two of its sides
        float3 c = lerp(Deep() * lerp(0.35, 1, smoothstep(0, 0.5, y)), Clear(), face * (0.15 + 0.75 * y));
        float glint = exp(-abs(y - frac(_Clock * 0.5 + i.dice.x * 5) * 4) * 14);
        c += (Clear() * 0.5 + 0.5) * ((exp(-abs(u - ridge) * 9) * 0.45 + smoothstep(0.65, 1, abs(u)) * 0.6) * (0.3 + 0.7 * y) + glint) + 1.1 * smoothstep(0.62, 1, y);
        return float4(c, 0.80) * inside * smoothstep(1, 0.9, over);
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
