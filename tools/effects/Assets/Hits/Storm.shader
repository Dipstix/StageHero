// The bottle breaks: lightning jumps up from the fret, splinters of glass fly, and light spreads around that fret.
Shader "StageHero/Hits/Storm" {
  SubShader { Tags { "Queue" = "Transparent+10" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Thrown
      #pragma fragment Burst
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"

      #define LASTS 0.55

      struct Point { float4 at : POSITION; float4 extra : TANGENT; };
      struct OnHit { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float4 hit : TEXCOORD1; nointerpolation float2 part : TEXCOORD2; };

      OnHit Thrown(Point i)
      {
          OnHit o; int n = (int)i.extra.y;
          float4 hit = _Hits[n];
          o.hit = hit; o.part = float2(i.extra.x, n); o.p = i.extra.zw; o.at = float4(0, 0, -10, 1);
          if (hit.w == 0 || hit.y > LASTS || (i.extra.x < 1.5 && Newest(n) == 0)) return o;
          float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
          float3 from = mul(unity_ObjectToWorld, float4(hit.x, 0.06, 0, 1)).xyz, at;
          if (i.extra.x < 0.5) at = from + right * i.at.x * 1.25 + up * (i.at.y * 0.95 + 0.80);
          else if (i.extra.x < 1.5) { o.p = i.at.xy * 0.9; at = from + float3(o.p.x, 0, o.p.y); }
          else
          {
              // a splinter: it flies up and out, turns, and falls
              int which = (int)i.extra.w; int2 id = int2(which * 7 + n * 131, (int)(hit.x * 3) + 9);
              float2 r = Random2(id), s = Random2(id + 77);
              float turn = r.x * 2 * PI, fast = 1.4 + 2.6 * s.x, age = hit.y;
              float3 way = float3(cos(turn) * fast * 0.75, 2.6 + 2.8 * r.y, sin(turn) * fast * 0.5);
              at = from + way * age + float3(0, -5.5, 0) * age * age;
              float spin = age * (14 + 20 * s.y) + r.x * 9, corner = i.extra.z * 2.1 + spin;
              float size = (0.05 + 0.07 * s.y) * saturate(1.3 - age / LASTS);
              at += (right * cos(corner) + up * sin(corner) * (0.35 + 0.65 * abs(cos(spin * 0.7)))) * size;
              o.p = float2(spin, i.extra.z);
          }

          o.at = mul(UNITY_MATRIX_VP, float4(at, 1));
          return o;
      }

      float4 Burst(OnHit i) : SV_Target
      {
          float age = i.hit.y, left = saturate(1 - age / LASTS);
          float3 own = FretColor(i.hit.z), c;
          if (i.part.x > 1.5)
          {
              float shine = pow(abs(sin(i.p.x * 0.7)), 6);
              c = (own * 0.9 + shine * 0.9) * left;
          }
          else if (i.part.x > 0.5)
          {
              // a soft line around the fret, that grows a little and never reaches the next one
              float2 q = abs(i.p) - float2(0.25, 0.16);
              float far = length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.2, off = far - 0.02 - 0.12 * (1 - exp(-age * 8));
              c = own * (exp(-abs(off) * 20) * 0.38 * left * left + smoothstep(0.02, -0.1, far) * exp(-age * 10) * 0.35);
              c *= smoothstep(0.60, 0.46, abs(i.p.x)) * smoothstep(0.88, 0.6, abs(i.p.y));
          }
          else
          {
              float2 p = float2(i.p.x * 1.25, (i.p.y + 0.84) * 0.95); // from the middle of the fret
              float far = length(p), turn = atan2(p.x, max(p.y, 0.001));
              float bolts = 0, halo = 0, grow = 1 - exp(-(age + 0.012) * 26);
              for (int n = 0; n < 5; n++)
              {
                  float2 r = Random2(int2(n + (int)i.part.y * 9, (int)Jump(24) + n * 3));
                  float at = (n - 2) * 0.42 + (r.x - 0.5) * 0.4, reach = (0.65 + 0.75 * r.y) * grow;
                  float bend = (Noise(float2(far * 6 + n * 13, Jump(24) + n)) - 0.5) * 0.40 + (Noise(float2(far * 17 + n * 5, Jump(24) * 3)) - 0.5) * 0.14;
                  float off = abs((turn - at) * far - bend * saturate(far * 2.5));
                  float there = smoothstep(reach, reach * 0.55, far) * step(0.05, p.y);
                  bolts += exp(-off * 95) * there; halo += exp(-off * 17) * there;
              }

              float strong = left * left;
              c = (lerp(own, 1, 0.65) * bolts * 1.5 + own * halo * 0.55) * strong * smoothstep(0.35, 0.12, age);
              c += (own * 0.9 + 0.35) * exp(-dot(p, p) * 33) * saturate(1 - age / 0.08) * (1 - _Calm); // the glass bursts, and it is over before the next note is there
              c *= smoothstep(1, 0.75, max(abs(i.p.x), i.p.y));
          }

          return float4(c, saturate(max(c.r, max(c.g, c.b))));
      }
      ENDHLSL }
  }
}
