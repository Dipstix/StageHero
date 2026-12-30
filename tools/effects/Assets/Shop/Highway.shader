// The highway in the window of the shop: rails, strings, lines for the beats and the five frets. In a song all of that is the game's own, and
// that is not ours to show, so this one is drawn by us. Without a lane of ours it has a plain dark one.
Shader "StageHero/Shop/Highway" {
  Properties { _Plain ("Draws a lane too", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+792" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Highway
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"

      #define BEAT 7.5 // from one line to the next
      float _Plain;

      float Fret(float2 p, float size) // how far outside of the round shape of a fret
      {
          float2 q = abs(p) - float2(0.45, 0.36) * size + 0.2;
          return length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.2;
      }

      float4 Over(float4 under, float3 color, float part) { return float4(lerp(under.rgb * under.a, color, part) / max(lerp(under.a, 1, part), 1e-4), lerp(under.a, 1, part)); }

      float4 Highway(OnLane i) : SV_Target
      {
          float2 p = i.place.xz; float side = abs(p.x), soft = fwidth(p.x), deep = fwidth(p.y);
          float4 all = 0;
          if (_Plain > 0) all = float4(float3(0.011, 0.0115, 0.013) * (0.8 + 0.5 * Noise(float2(p.x * 3, (p.y + _Scroll) * 0.8))), step(side, HALF_LANE));

          // strings, and a line for each beat
          float toString = abs(p.x - clamp(round(p.x), -2, 2));
          all = Over(all, 0.11, 0.5 * smoothstep(0.014 + soft, 0.014 - soft, toString) * step(side, HALF_LANE));
          float toBeat = abs(frac((p.y + _Scroll) / BEAT + 0.5) - 0.5) * BEAT;
          all = Over(all, 0.005, smoothstep(0.055 + deep, 0.055 - deep, toBeat) * step(side, HALF_LANE));

          // the rails, with a light edge
          float rail = smoothstep(HALF_LANE - soft, HALF_LANE + soft, side) * smoothstep(2.98 + soft, 2.98 - soft, side);
          float round0 = saturate((side - HALF_LANE) / 0.47);
          float3 metal = 0.010 + 0.022 * pow(1 - abs(round0 * 2 - 1), 2) + 0.09 * smoothstep(0.10, 0.04, abs(round0 - 0.16)) + 0.03 * smoothstep(0.08, 0.02, abs(round0 - 0.85));
          all = Over(all, metal, rail);

          // the frets. The one of a note that was just hit lights up
          for (int f = 0; f < 5; f++)
          {
              float2 q = p - float2(f - 2, 0);
              if (abs(q.x) > 0.5 || abs(q.y) > 0.5) continue;
              float3 own = FretColor(f); float lit = 0;
              for (int k = 0; k < 8; k++) if (_Hits[k].w > 0 && round(_Hits[k].x) == f - 2) lit = max(lit, exp(-_Hits[k].y * 9));
              float far = Fret(q, 1);
              all = Over(all, 0.10 + 0.05 * q.y, smoothstep(soft, -soft, far));
              all = Over(all, own * (0.42 + 0.9 * lit), smoothstep(soft, -soft, far + 0.045));
              all = Over(all, 0.006 + own * lit * 0.35, smoothstep(soft, -soft, far + 0.115));
          }

          all.a *= smoothstep(30, 24, p.y);
          return all;
      }
      ENDHLSL }
  }
}
