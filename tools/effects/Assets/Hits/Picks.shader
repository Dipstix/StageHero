// The string of that fret is plucked: it swings, the swing runs away up the lane, and dust from the old pick falls.
Shader "StageHero/Hits/Picks" {
  SubShader { Tags { "Queue" = "Transparent+10" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Thrown
      #pragma fragment Burst
      #pragma target 4.5
      #include "../Shared/Hit.hlsl"

      #define LASTS 0.9
      #define LONG 9.0

      OnHit Thrown(HitPoint i)
      {
          OnHit o = Begin(i, LASTS); if (!IsThere(i, LASTS)) return o;
          float3 at;
          if (i.extra.x < 0.5) at = FretPlace(i) + float3(i.at.x * 0.46, 0.05, (i.at.y * 0.5 + 0.5) * LONG); // it lies along the lane
          else if (i.extra.x < 1.5) at = AroundFret(i, o);
          else at = Splinter(i, o, LASTS, 0.028, 0.03);
          o.at = mul(UNITY_MATRIX_VP, float4(at, 1));
          return o;
      }

      float4 Burst(OnHit i) : SV_Target
      {
          float age = i.hit.y, left = saturate(1 - age / LASTS);
          float3 own = FretColor(i.hit.z), c;
          if (i.part.x > 1.5) c = lerp(own, 1, 0.35) * left * left * 0.8;
          else if (i.part.x > 0.5) c = FretLight(i.p, own, age, left);
          else
          {
              float x = i.p.x * 0.46, z = (i.p.y * 0.5 + 0.5) * LONG;
              float front = age * 24, there = smoothstep(front, front - 1.5, z);
              float swing = 0.39 * exp(-age * 3.4) * exp(-z * 0.16) * sin(saturate(z / 1.2) * PI * 0.5);
              // two pictures of it, as the eye sees a string that is too quick
              float2 off = abs(float2(x - swing * sin(z * 1.9 - age * 46), x + swing * sin(z * 1.9 - age * 46 + 0.9)));
              float thin = 40 / (1 + swing * 3);
              float ends = smoothstep(1, 0.86, abs(i.p.x)) * smoothstep(LONG, LONG * 0.5, z);
              c = (lerp(own, 1, 0.55) * (exp(-off.x * thin) + exp(-off.y * thin) * 0.6) + own * exp(-min(off.x, off.y) * 13) * 0.35) * there * ends * left * 1.05 * exp(-age * 1.2);
              c += own * exp(-z * 1.8) * exp(-x * x * 30) * exp(-age * 10) * 0.6;
          }

          return float4(c, saturate(max(c.r, max(c.g, c.b))));
      }
      ENDHLSL }
  }
}
