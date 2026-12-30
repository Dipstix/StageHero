// The main street of the band's own town in the rain. Its houses stand upside down in the puddles, and every note that is hit wakes somebody up.
// In Stage Power there are fireworks over the roofs.
Shader "StageHero/Lanes/Street" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex Corners
      #pragma fragment Road
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"

      #define APART 9.0 // from one house to the next. They stand on the left and on the right in turns, and their fronts look at the player

      // Softer than a step, by how blurred the road is there.
      float Within(float x, float from, float to, float soft) { return smoothstep(from - soft, from + soft, x) * smoothstep(to + soft, to - soft, x); }

      struct OnStreet { float4 at : SV_POSITION; float3 place : TEXCOORD0; float3 eye : TEXCOORD1; nointerpolation float4 woken[8] : TEXCOORD2; };

      // The window that each of the last notes wakes: number of the house, window in its row, its light, and how far somebody has come to it.
      // It is the nearest one in front of the fret that the player can still see for a while, and it stays the same while the street comes closer.
      OnStreet Corners(Corner corner)
      {
          OnLane lane = LaneCorner(corner); OnStreet o; o.at = lane.at; o.place = lane.place; o.eye = lane.eye;
          for (int k = 0; k < 8; k++)
          {
              float x = _Hits[k].x, age = _Hits[k].y; int number = (int)ceil((_HitScrolls[k].x + 11) / APART);
              if (abs(x) > 0.5 && ((number & 1) == 0) != (x < 0)) number++;
              int newer = 0; for (int n = 0; n < 8; n++) newer += _Hits[n].w > 0 && _Hits[n].y < age ? 1 : 0;
              float light = _Hits[k].w * smoothstep(0, _Calm > 0 ? 0.35 : 0.10, age) * smoothstep(1.30, 0.95, age) * saturate((8 - newer) / 3.0); // the oldest go out softly in a fast part
              o.woken[k] = float4(number, abs(x) > 1.5 ? 1 : 0, light, smoothstep(0.02, 0.40, age));
          }
          return o;
      }

      // How much of a wave of light from the last notes is at a place of the street.
      float3 Waves(float z)
      {
          float3 all = 0;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.2 || age < 0) continue;
              float off = z - 1 - age * 26;
              all += float3(1, 0.55, 0.18) * exp(-off * off * 0.05) * exp(-age * 1.8);
          }
          return all;
      }

      // The front of a house. "p" is a place on it: across from its middle, and up from the street. The last number says if anything is there.
      float4 House(float2 p, int number, float here, float soft, float4 woken[8])
      {
          float wide = 1.55 + 0.35 * Random(number + 3), wall = 2.7 + 0.95 * floor(Random(number + 5) * 2.99);
          int kind = (int)((uint)number % 3u); // of its roof
          float across = abs(p.x), top = kind == 0 ? wall + (wide - across) * 0.95 : kind == 1 ? wall + 0.35 * floor((wide - across) / 0.42) * step(across, wide) * 0.9 : wall + 0.28;
          float solid = smoothstep(wide + 0.10 + soft, wide + 0.10 - soft, across) * smoothstep(top + soft, top - soft, p.y);
          float chimney = Within(p.x, wide * 0.42, wide * 0.42 + 0.34, soft) * step(p.y, wall + wide * 0.95 + 0.25);
          solid = max(solid, chimney);
          if (solid <= 0.001) return 0;

          // four colours of paint, all of them old
          int paint = (int)(((uint)number * 5u + (uint)number / 7u) % 4u);
          float3 c = paint == 0 ? float3(0.110, 0.026, 0.016) : paint == 1 ? float3(0.100, 0.064, 0.020) : paint == 2 ? float3(0.016, 0.050, 0.066) : float3(0.062, 0.030, 0.070);
          float lamp = exp(-abs(p.y - 1.9) * 0.55);
          c *= 0.16 + 0.42 * lamp;
          c *= 1 - 0.30 * Within(frac(p.y * 4.5), 0.42, 0.58, 0.08 + soft * 2) * saturate(1 - soft * 6); // boards
          float roofed = smoothstep(wall - soft, wall + soft, p.y);
          c = lerp(c, float3(0.012, 0.012, 0.018), roofed * 0.85);
          float line0 = exp(-abs(p.y - top) / (0.05 + soft)) + exp(-abs(p.y - wall) / (0.05 + soft)) * 0.8;
          c += float3(0.16, 0.13, 0.11) * line0 * 0.42 * step(across, wide + 0.1); // light on its edges, so that it can be told from the next one

          // tall windows with a cross in them, three in a row
          float2 w = float2(p.x / (wide * 0.64) + 1.5, (p.y - 1.62) / 0.95); int2 id = (int2)floor(w); float2 at = frac(w);
          float in0 = step(0, w.x) * step(w.x, 3) * step(0, w.y) * step(p.y, wall - 0.12);
          if (kind == 0 && p.y > wall) { at = float2(p.x / 0.62 + 0.5, (p.y - wall - 0.18) / 0.78); id = int2(1, 9); in0 = step(0, at.x) * step(at.x, 1) * step(0, at.y) * step(at.y, 1); } // one under the roof
          float s = soft * 0.8 + 0.02, pane = Within(at.x, 0.20, 0.80, s) * Within(at.y, 0.12, 0.84, s) * in0;
          float bars = 1 - 0.75 * max(Within(at.x, 0.475, 0.525, s * 0.6), Within(at.y, 0.50, 0.55, s * 0.6)) * saturate(1 - soft * 5);
          float frame = Within(at.x, 0.12, 0.88, s) * Within(at.y, 0.04, 0.92, s) * in0;
          float mood = Random(int3(id, number)), awake = 0.12 + 0.68 * _Streak + 0.35 * _Power, lit = smoothstep(awake + 0.02, awake - 0.02, mood);
          float3 warm = lerp(float3(1, 0.27, 0.03), float3(1, 0.44, 0.09), Random(int3(id, number + 9)));
          float2 wake = 0; // light, and somebody on the way to the window
          for (int k = 0; k < 8; k++) if (woken[k].x == number && woken[k].y == id.x && id.y == 0) wake = max(wake, woken[k].zw);
          // somebody looks out: a head and shoulders, dark against the light
          float2 man = float2((at.x - 0.5) * wide * 0.64 - 0.05 * sin(_Clock * 1.3 + mood * 40), (at.y - 0.12) * 0.95 - 0.30 * (wake.y - 1) * step(0.001, wake.x) * (1 - lit));
          // their edges lie a bit outside, because the light of a window eats into what is thin
          float rim = s * 2, body = smoothstep(rim, 0, (length((man - float2(0, 0.44)) / float2(0.125, 0.150)) - 1) * 0.13);
          body = max(body, smoothstep(rim, 0, length(max(abs(man - float2(0, 0.05)) - float2(0.10, 0.09), 0)) - 0.13));
          float2 hand = float2(0.27 + 0.04 * sin(_Clock * (_Calm > 0 ? 3 : 7) + mood * 9), 0.56) - float2(0.19, 0.16), arm = man - float2(0.19, 0.16); // who was woken waves
          body = max(body, smoothstep(rim, 0, length(arm - hand * saturate(dot(arm, hand) / dot(hand, hand))) - 0.035) * step(0.001, wake.x));
          float who = 1 - 0.99 * body * max(step(0.5, Random(int3(id, number + 21))), step(0.001, wake.x));
          bars = lerp(bars, 1, saturate(wake.x * 2)); // it is open then
          c = lerp(c, float3(0.045, 0.040, 0.040) * (0.4 + 0.5 * lamp), frame * 0.8);
          c = lerp(c, float3(0.006, 0.009, 0.016), pane);
          c += pane * bars * who * (max(lit * 0.62 * (0.92 + 0.08 * _Pulse), wake.x * 1.0) * warm + Waves(here) * mood * 0.03);
          c += warm * wake.x * (frame - pane) * 0.10;

          // the shop on the ground floor: a wide window, a striped roof of cloth over it, and a door
          float shop = Within(p.x, -wide * 0.84, wide * 0.28, s) * Within(p.y, 0.30, 1.05, s), door = Within(p.x, wide * 0.46, wide * 0.82, s) * Within(p.y, 0.0, 1.12, s);
          float open = step(0.30, Random(number + 31));
          c = lerp(c, 0.008, max(shop, door) * 0.9);
          // goods in the window, dark against the light at the back, and thin bars between the panes
          float2 u = float2(p.x * 3.1 + number * 1.7, p.y - 0.30); float goods = smoothstep(s, -s, u.y - 0.12 - 0.34 * Random(int2((int)floor(u.x), number + 50))) * Within(frac(u.x), 0.16, 0.84, s * 2);
          float glass = (0.35 + 0.65 * smoothstep(0.35, 1.0, p.y)) * (1 - 0.72 * goods) * (1 - 0.7 * Within(frac((p.x + wide * 0.84) / (wide * 1.12) * 3), 0.0, 0.05, s) * step(-wide * 0.8, p.x));
          c += shop * lerp(float3(1, 0.26, 0.03), float3(1, 0.40, 0.08), saturate(p.y)) * (0.02 + 0.20 * open) * glass + door * float3(1, 0.40, 0.12) * 0.10;
          float cloth = Within(p.x, -wide * 0.90, wide * 0.34, s) * Within(p.y, 1.05, 1.36, s);
          float stripe = lerp(0.5, step(0.5, frac(p.x * 2.6)), saturate(1 - soft * 6));
          c = lerp(c, lerp(float3(0.115, 0.105, 0.095), float3(0.060, 0.012, 0.010), stripe) * (0.6 + 0.8 * (1.36 - p.y)), cloth);
          return float4(c, 1) * solid;
      }

      // One of the fireworks: sparks of gold and white on a ball that opens and sinks. "at" is a place in the sky.
      float3 Rocket(float2 at, int number, float time)
      {
          float2 r = Random2(int2(number, 71));
          float2 q = at - float2((r.x - 0.5) * 0.10, 0.27 + 0.13 * r.y);
          float blown = 1 - exp(-time * 4.2), size = (0.150 + 0.060 * r.y) * blown, fine = 0.25 + 0.75 * blown * blown, far = length(q);
          if (far > 0.34) return 0;
          float3 sparks = 0; float3 tone = r.x > 0.45 ? float3(1.0, 0.52, 0.12) : float3(1.0, 0.76, 0.46);
          for (int shell = 0; shell < (_Simple > 0 ? 1 : 3); shell++)
          {
              float2 p = q; p.y += 0.030 * time * time;
              p /= 1 - 0.30 * shell;
              float many = 26 - 6 * shell, a = atan2(p.y, p.x) / (2 * PI) + 0.5 + shell * 0.027, ray = floor(a * many), length0 = length(p);
              float own = size * (0.86 + 0.14 * Random(int2((int)ray, number)));
              float2 off = float2((frac(a * many) - 0.5) * length0 * 2 * PI / many, length0 - own);
              float head = exp(-dot(off, off) / (0.0000240 * fine)), tail = exp(-off.x * off.x / (0.0000060 * fine)) * exp(min(off.y, 0) * 22) * step(off.y, 0) * smoothstep(0.25 * own, own, length0);
              sparks += (shell == 1 ? float3(1, 0.80, 0.52) : tone) * (head * 4.5 + tail * 1.1) * (_Calm > 0 ? 0.8 : 0.72 + 0.28 * sin(time * 22 + ray * 9));
          }
          return sparks * exp(-time * 1.5) * smoothstep(0.08, 0.36, time) * smoothstep(1.9, 1.1, time) + tone * exp(-far * far * 60) * exp(-time * 3.2) * 0.02;
      }

      float4 Road(OnStreet i) : SV_Target
      {
          float3 o = float3(i.place.x, 0, i.place.z), d = normalize(i.place - i.eye);
          float2 g = float2(o.x, o.z + _Scroll); // a place on the road
          float away = length(i.place - i.eye), seen = saturate(1.7 - away * 0.05);

          // the road: rough asphalt, and a few big puddles with a clean edge
          int fine = _Simple > 0 ? 2 : 3;
          float low = 0.80 * Noise(g * float2(0.36, 0.15) + 3.7) + 0.20 * Noise(g * float2(0.9, 0.5) + 31);
          low = max(low, 0.10 + 0.55 * Noise(g * float2(0.62, 0.34) + 77)); // small ones, so that no part of the road is dry for long
          float puddle = smoothstep(0.425, 0.455, low), shore = exp(-pow((low - 0.430) * 110, 2));
          float stones = lerp(0.5, Noise(g * 19), seen) * 0.65 + 0.35 * Noise(g * 6.5);

          // rings of the drops. In a long streak there is less rain
          float2 slope = (float2(Noise(g * 3 + _Clock * 0.7), Noise(g * 3 + 50 - _Clock * 0.7)) - 0.5) * 0.010;
          float rain = (1 - 0.55 * _Streak) * (0.35 + 0.65 * seen), drops = 0;
          for (int a = 0; a < (_Simple > 0 ? 1 : 3); a++)
          {
              float2 cell = g * (1.05 + a * 0.45) + a * 9.7; int2 id = (int2)floor(cell);
              float time = _Clock * (_Calm > 0 ? 1.0 : 1.25) + Random(id + a * 50) * 9;
              float2 q = frac(cell) - 0.30 - 0.40 * Random2(id + (int)floor(time) * 13);
              float far = length(q), age = frac(time), ring = (far - age * 0.42) * 30;
              float bump = exp(-ring * ring * 0.75) * (1 - age) * (1 - age) * smoothstep(0.02, 0.10, age) * smoothstep(0.32, 0.22, far);
              slope += q / max(far, 0.02) * sin(ring) * bump * rain * 0.10;
              drops += bump * rain * step(a / 3.0, 1);
          }

          float3 splash = 0;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 0.8 || age < 0) continue;
              float2 q = o.xz - float2(_Hits[k].x, 0); float far = length(q), front = far - age * 5;
              slope += q / max(far, 0.05) * cos(front * 8) * exp(-front * front * 5) * exp(-age * 4) * 0.08;
              splash += FretColor(_Hits[k].z) * exp(-far * far * 1.6) * exp(-age * 7) * 0.12 * (0.35 + 0.65 * puddle);
          }

          // the town in the road. A puddle is a mirror, and on the asphalt there is only a dim blur of it
          float3 up = normalize(float3(d.x + slope.x * 0.22, -d.y + slope.y * 0.75, d.z));
          float soft = lerp(0.34, 0.018 + away * 0.0011, puddle), open = 1; float3 mirror = 0;
          int first = (int)floor((o.z + _Scroll) / APART) + 1;
          for (int n = 0; n < (_Simple > 0 ? 3 : 5); n++)
          {
              int number = first + n; float side = (number & 1) == 0 ? -1 : 1;
              float t = (number * APART - _Scroll - o.z) / up.z; float3 q = o + up * t;
              if (q.y > 7.5) break;
              float middle = side * (2.35 + 0.35 * Random(number + 77));
              float4 house = House(float2((q.x - middle) * side, q.y), number, q.z, soft + t * 0.0012, i.woken);
              float mist = exp(-max(t - 6, 0) * 0.024);
              mirror += open * house.rgb * mist + open * house.a * float3(0.020, 0.018, 0.030) * (1 - mist); open *= 1 - house.a;

              // a street lamp in front of it, on the side of the gap
              float2 l = float2(q.x - side * 0.62, q.y - 2.45);
              float glow = exp(-dot(l, l) / (0.020 + soft * soft * 0.5)) * 0.9 + exp(-length(l) * 2.4) * 0.16, post = exp(-abs(l.x) / (0.022 + soft * 0.3)) * step(l.y, 0) * step(0, q.y);
              mirror = lerp(mirror, 0.004, post * 0.6 * puddle);
              mirror += float3(1, 0.48, 0.13) * glow * mist * open * (0.75 + 0.15 * _Pulse);
              open *= 1 - post * 0.6;
          }

          // the sky over the roofs, with clouds that have the light of the town
          float2 sky = up.xy / max(up.z, 0.1);
          float cloud = Clouds(float2(sky.x * 3 + _Clock * 0.02, sky.y * 5), fine);
          mirror += open * (lerp(float3(0.050, 0.036, 0.052), float3(0.010, 0.016, 0.034), saturate(sky.y * 2.6)) * (0.25 + 1.5 * cloud * cloud));

          // fireworks behind the roofs, one for every second beat
          float show = max(_Power, saturate(_Streak * 4 - 3) * 0.45); float3 fire = 0;
          if (show > 0)
          {
              float shots = _Calm > 0 ? _Clock * 0.35 : _Pulses * 0.5;
              for (int f = 0; f < 2; f++)
              {
                  float time = frac(shots * 0.5 + f * 0.5); int which = (int)floor(shots * 0.5 + f * 0.5) * 2 + f;
                  fire += Rocket(sky, which + 5, time * 2.0) * show * (0.40 + 0.60 * open);
              }
          }

          float shine = 0.95 + 0.6 * pow(1 - saturate(-d.y), 3);
          float3 tar = float3(0.0105, 0.0105, 0.0125) * (0.30 + 1.5 * stones * stones) + float3(0.030, 0.028, 0.032) * pow(stones, 6) * seen;
          // a dashed line, worn and pale, so that it is no yellow note
          float dash = step(frac(g.y / 7.5), 0.50) * Within(o.x, -0.055, 0.055, 0.012 + away * 0.0006) * smoothstep(0.30, 0.55, Noise(g * float2(9, 3)));
          tar += float3(0.017, 0.017, 0.017) * dash;
          float3 color = lerp(tar + mirror * 0.22 * shine, mirror * 1.25 * shine, puddle);
          color += float3(0.022, 0.025, 0.032) * shore * seen + float3(0.20, 0.24, 0.30) * drops * 0.30 * puddle + float3(0.05, 0.06, 0.07) * drops * 0.5 * (1 - puddle);

          float surge = _Power * exp(-abs(o.z + 3 - _Since * 24) * 0.30);
          color = (color + mirror * 0.5 * surge) * (1 - 0.45 * _Power); // darker, for the fireworks
          color = UnderNotes(color * 1.15, o.x) + splash;
          fire *= lerp(0.45, 1, puddle);
          color += fire * 0.24 / (0.60 + max(fire.r, 0.0)); // bright, but never as bright as a note, and it keeps its colour
          float edge = smoothstep(2.36, 2.51, abs(o.x));
          color = lerp(color, float3(0.020, 0.020, 0.022), edge * 0.85); // the curb
          return float4(color, 1);
      }
      ENDHLSL }
  }
}
