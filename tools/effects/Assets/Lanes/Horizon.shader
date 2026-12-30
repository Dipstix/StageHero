// A black hole under the lane. Light bends around it, so the stars behind it become rings, and everything that comes too near falls in.
Shader "StageHero/Lanes/Horizon" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Space
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"
      #include "../Shared/Hole.hlsl"

      #define INNER 2.4  // of the disc, where 1 is the size of the hole
      #define OUTER lerp(6.4, 9.0, _Streak) // the streak feeds it

      float3 Hot(float heat)
      {
          // from embers over gold to white and blue
          float3 c = lerp(float3(0.42, 0.05, 0.10), float3(1.0, 0.36, 0.12), saturate(heat * 2.2));
          c = lerp(c, float3(1.0, 0.78, 0.55), saturate(heat * 2 - 0.7));
          return lerp(c, float3(0.35, 0.62, 1.5), saturate(heat * 1.6 - 1.25));
      }

      // One layer of stars on the sky around us.
      float3 Stars(float3 d, float many)
      {
          float2 at = float2(atan2(d.x, d.z), asin(clamp(d.y, -1, 1))) * many;
          float fine = max(fwidth(at.y), 0.01);
          int2 cell = (int2)floor(at);
          float2 r = Random2(cell);
          float far = length(frac(at) - 0.2 - 0.6 * r);
          float big = Random(cell + 31);
          float star = exp(-far * far / (0.0016 + 0.4 * fine * fine)) * step(0.55, big) * (0.2 + 1.6 * pow(saturate(big * 2.2 - 1.2), 6)) / (1 + 120 * fine * fine);
          return star * lerp(float3(1, 0.7, 0.45), float3(0.6, 0.8, 1), Random(cell + 77));
      }

      float3 Sky(float3 d)
      {
          float3 q = d * 3.1;
          int fine = _Simple > 0 ? 2 : 4;
          float a = Clouds(q.xz + q.y * 1.3, fine), b = Clouds(q.zx * 1.7 - q.y + 9, fine - 1);
          float band = exp(-pow((d.y + 0.42 + 0.35 * d.x) * 4, 2));
          float3 c = float3(0.10, 0.015, 0.16) * pow(a, 3) * 2.2 + float3(0.0, 0.05, 0.14) * pow(b, 3) * 2.5;
          c += band * (float3(0.16, 0.07, 0.20) * a * a + float3(0.10, 0.05, 0.03) * pow(b, 4) * 3);
          return c * 0.3 + Stars(d, 34) * 1.1 + (_Simple > 0 ? 0 : Stars(d.zxy, 61) * 0.6);
      }

      // The glowing matter around the hole. "p" is on its plane, and "d" is where the light goes.
      float4 Disc(float2 p, float3 d, float falling)
      {
          float r = length(p), part = saturate((r - INNER) / (OUTER - INNER));
          float turn = atan2(p.y, p.x), speed = 2.6 * pow(r, -1.5) * 3;
          float drift = _Clock * (0.55 + 0.45 * _Power);
          // It winds itself up more and more, so there are two of them that come and go in turns.
          float all = 0;
          for (int i = 0; i < 2; i++)
          {
              float time = frac(drift * 0.12 + i * 0.5), share = 1 - abs(2 * time - 1);
              float a = turn + speed * (time * 8 + 3);
              float2 w = float2(cos(a), sin(a)) * r;
              float2 round = float2(cos(a), sin(a)); float n;
              if (_Simple > 0) n = 0.55 * Noise(w * 1.4 + i * 31) + 0.40 * Noise(float3(round * 0.8 + i * 9, r * 7.5)); // the same, but cheaper
              else n = Clouds(w * 1.1 + i * 31, 3) * 0.6 + 0.65 * Noise(float3(round * 0.8 + i * 9, r * 7.5)) * Noise(float3(round * 1.7 + 5, r * 2.3));
              all += share * n;
          }

          float strength = (1 + 0.5 * _Streak) * 2.6 + 1.2 * _Power;
          float dense = pow(saturate(all * 1.75 - 0.4), 1.8) * smoothstep(0, 0.04, part) * pow(1 - part, 1.1);
          // What comes towards us is brighter and bluer than what goes away.
          float2 way = float2(-p.y, p.x) / r;
          float near = 1 + 0.5 * dot(way, normalize(-d.xz)) * pow(INNER / r, 0.35);
          float heat = pow(1 - part, 2.2) * near * (0.42 + 0.28 * _Streak + 0.12 * _Power + 0.1 * _Pulse); // it stays gold in Stage Power, which has blue enough
          float3 c = Hot(heat) * dense * pow(near, 2.1) * strength * (0.75 + 0.25 * _Pulse) * (0.55 + 1.5 * pow(1 - part, 5));
          // the notes that were hit go round and fall in
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.6) continue;
              float ring = OUTER - (OUTER - INNER) * pow(max(age, 0) / 1.6, 0.8), off = r - ring;
              float a = frac((turn + 1.57 - _Hits[k].x * 0.35 - age * 5) / (2 * PI) + 0.5) - 0.5;
              c += FretColor(_Hits[k].z) * exp(-off * off * 45) * exp(-max(a, 0) * 60) * exp(min(a, 0) * 8) * 0.8 * falling * (1 - age / 1.6);
          }

          return float4(c, saturate(dense * 1.6));
      }

      float4 Space(OnLane i) : SV_Target
      {
          float3 o = float3(i.place.x, 0, i.place.z), d = normalize(i.place - i.eye);
          float size = HoleSize(); float3 hole = HolePlace();

          float3 p = (o - hole) / size, v = d;
          // its disc leans a little to the side
          float lean = 0.17 + 0.05 * sin(_Clock * 0.11), dip = 0.1;
          p.xy = Turned(p.xy, lean); v.xy = Turned(v.xy, lean);
          p.yz = Turned(p.yz, dip); v.yz = Turned(v.yz, dip);

          // go straight to where it begins to matter
          float reach = 14, b = dot(p, v), c = dot(p, p) - reach * reach, inside = b * b - c;
          float3 color = 0, bright = 0; float veil = 1; bool fell = false; float glow = 0;
          if (inside > 0 && -b + sqrt(inside) > 0)
          {
              p += v * max(-b - sqrt(inside), 0);
              float3 turning = cross(p, v); float h = dot(turning, turning);
              int steps = _Simple > 0 ? 30 : 64;
              for (int n = 0; n < steps; n++)
              {
                  float rr = dot(p, p), r = sqrt(rr);
                  if (r < 1) { fell = true; break; }
                  if (rr > reach * reach * 1.02 && dot(p, v) > 0) break;
                  float go = clamp((r - 0.75) * 0.28, 0.05, 1.3) * (_Simple > 0 ? 1.7 : 1);
                  // light falls too: this is how much it bends in one step
                  float3 pull = -1.5 * h * p / (rr * rr * r);
                  float3 next = p + v * go + pull * 0.5 * go * go;
                  v += pull * go;
                  glow += go * exp(-abs(r - 1.55) * 3.2) * 0.05;
                  if (next.y * p.y < 0)
                  {
                      float2 at = lerp(p.xz, next.xz, p.y / (p.y - next.y));
                      float r2 = dot(at, at);
                      if (r2 > INNER * INNER && r2 < OUTER * OUTER)
                      {
                          float4 disc = Disc(at, v, smoothstep(0.4, 3, o.z)); // what falls in is not seen over the frets
                          color += veil * disc.rgb; veil *= 1 - disc.a;
                          bright += disc.rgb * pow(disc.a, 3);
                      }
                  }

                  p = next;
              }
          }

          if (!fell)
          {
              float3 far = normalize(v);
              far.xz = Turned(far.xz, _Clock * 0.012);
              color += veil * Sky(far);
          }

          if (!fell) color += float3(1, 0.62, 0.4) * glow * glow * (1.8 + 1.4 * _Streak + 1.2 * _Power);

          // dust that is pulled along the lane, as fast as the notes
          float dust = 0;
          for (int m = 0; m < 2; m++)
          {
              float down = 0.5 + m * 1.3;
              float2 q = (o + d * (down / -d.y)).xz;
              float lane = q.x * (5 - m) + 0.5; int row = (int)floor(lane);
              float z = (q.y + _Scroll * 0.75) * 0.16 + Random(row + 40 * m) * 17;
              float on = step(0.72, Random(int2(row + 90 * m, (int)floor(z))));
              dust += on * smoothstep(0.5, 0.42, abs(frac(z) - 0.5)) * pow(frac(z), 1.5) * exp(-pow((frac(lane) - 0.5) * 9, 2)) * (0.5 - 0.2 * m);
          }

          dust *= fell ? 0.15 : 1;
          color += float3(0.35, 0.45, 0.9) * dust * (0.08 + 0.16 * _Streak + 0.4 * _Power) * (0.35 + 0.65 * smoothstep(0.8, 2, abs(o.x)));

          float surge = _Power * exp(-abs(o.z + 3 - _Since * 22) * 0.4) * (fell ? 0 : 1);
          color += float3(0.5, 0.35, 1.0) * surge * 0.12;
          color = UnderNotes(color, o.x) + bright * 0.13; // thin threads may be brighter
          float edge = smoothstep(2.3, 2.51, abs(o.x));
          color = lerp(color, float3(0.01, 0.006, 0.016), edge * 0.7) + lerp(float3(0.55, 0.3, 1), float3(1, 0.5, 0.15), _Streak) * smoothstep(2.4, 2.47, abs(o.x)) * smoothstep(2.51, 2.48, abs(o.x)) * (0.12 + 0.3 * _Pulse * (0.4 + _Streak) + 0.7 * _Power);
          return float4(color, 1);
      }
      ENDHLSL }
  }
}
