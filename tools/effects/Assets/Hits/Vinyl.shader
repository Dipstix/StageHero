// Every hit jumps on the meter: bars of light shoot up from the fret, their tops hang in the air for a moment, and pieces of the record fly.
Shader "StageHero/Hits/Vinyl" {
  SubShader { Tags { "Queue" = "Transparent+10" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Thrown
      #pragma fragment Burst
      #pragma target 4.5
      #include "../Shared/Hit.hlsl"

      #define LASTS 0.6

      OnHit Thrown(HitPoint i)
      {
          OnHit o = Begin(i, LASTS); if (!IsThere(i, LASTS)) return o;
          float3 at;
          if (i.extra.x < 0.5) at = Standing(i, 0.46, 0.78, 0.74);
          else if (i.extra.x < 1.5) at = AroundFret(i, o);
          else at = Splinter(i, o, LASTS, 0.055, 0.05);
          o.at = mul(UNITY_MATRIX_VP, float4(at, 1));
          return o;
      }

      float4 Burst(OnHit i) : SV_Target
      {
          float age = i.hit.y, left = saturate(1 - age / LASTS);
          float3 own = FretColor(i.hit.z), c;
          if (i.part.x > 1.5) c = (own * 0.7 + pow(abs(sin(i.p.x * 0.7)), 8) * 0.7) * left; // grooves shine when they turn
          else if (i.part.x > 0.5) c = FretLight(i.p, own, age, left);
          else
          {
              const float Bars = 7;
              float x = i.p.x * 0.5 + 0.5, y = (i.p.y + 0.94) / 1.94; // from the fret up
              int bar = (int)floor(x * Bars); float2 r = Random2(int2(bar + (int)i.part.y * 11, (int)(i.hit.x * 5) + 40));
              float shape = 1 - 0.75 * pow(abs((bar + 0.5) / Bars * 2 - 1), 1.7); // the middle is the loudest
              float loud = shape * (0.55 + 0.45 * r.x);
              float shake = 0.75 + 0.25 * sin(age * (38 + 20 * r.y) + r.x * 6) * (1 - _Calm);
              float high = loud * (1 - exp(-age * 34)) * exp(-age * 7) * shake;
              float fall = max(age - 0.2, 0), top = loud * (1 - fall * fall * 9); // its highest point hangs in the air and then falls
              float inBar = smoothstep(0.46, 0.38, abs(frac(x * Bars) - 0.5));
              float steps = smoothstep(0.10, 0.22, frac(y * 14)) ; // made of small lamps
              float lit = step(y, high) * steps * inBar;
              float cap = smoothstep(0.018, 0.010, abs(y - max(top, 0))) * inBar * smoothstep(0.02, 0.08, age);
              c = lerp(own, 1, saturate(y * 1.1) * 0.6) * lit * 0.85 * saturate(left * 1.8) + lerp(own, 1, 0.5) * cap * left * 0.9;
              c += own * exp(-abs(i.p.x) * 3.2) * exp(-y * 4.5) * exp(-age * 9) * 0.5;
              c *= step(0, y);
          }

          return float4(c, saturate(max(c.r, max(c.g, c.b))));
      }
      ENDHLSL }
  }
}
