// The Foreman's building site at night. The player builds a skyscraper: every ten notes in a row the crane sets down another floor, with the crew on
// top of it, and its windows light up. In Stage Power the light runs up the whole tower, the windows dance like a level meter and it rains sparks.
Shader "StageHero/Lanes/Site" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Site
      #pragma target 4.5
      #include "../Shared/World.hlsl"

      #define GROUND -40.0
      #define AWAY 59.0      // from the eye to the middle of the tower
      #define HALF 4.1       // of its width
      #define STORY 1.42
      #define FIRST 3        // floors that are there from the start
      #define BLOCK 19.0     // from one street of the town to the next
      static const float3 White = float3(0.72, 0.86, 1.0), Warm = float3(1, 0.62, 0.27), Sodium = float3(1, 0.46, 0.12), Arc = float3(0.45, 0.72, 1.0);

      // Seven floors for the first seventy notes in a row, and for eighty a helmet for the whole tower.
      float Built() { return FIRST + min(_Streak * 8.06, 8); }

      // Where a line goes into a box and out of it.
      float2 Through(float3 o, float3 d, float3 half0, out float3 into, out float3 outof)
      {
          float3 n = 1 / d, k = abs(n) * half0; into = -n * o - k; outof = -n * o + k;
          return float2(max(into.x, max(into.y, into.z)), min(outof.x, min(outof.y, outof.z)));
      }

      // Steel with braces between its two edges. "along" is along it, and "across" from -1 to 1.
      float Braces(float along, float across, float wide, float fine)
      {
          float zig = abs(frac(along / (wide * 2.4)) * 2 - 1) * 2 - 1;
          float d = min((1 - abs(across)) * wide - 0.03, min(abs(across - zig) * wide * 0.72, abs(across + zig) * wide * 0.72));
          return Cover(d - 0.07, fine) * saturate(0.16 / fine + 0.25);
      }

      // A beam of the crane, all of steel braces: what is seen of its near and far sides. It lies along y.
      float4 Beam(float3 o, float3 d, float wide, float from, float to, float fine, inout float nearest)
      {
          float3 into, outof; o.y -= 0.5 * (from + to);
          float2 t = Through(o, d, float3(wide, 0.5 * (to - from), wide), into, outof);
          if (t.x > t.y || t.y < 0) return 0;
          float4 all = 0;
          for (int side = 1; side >= 0; side--)
          {
              float s = side ? t.y : t.x; float3 p = o + d * s;
              bool isX = side ? outof.x <= outof.z && outof.x <= outof.y : into.x >= into.z && into.x >= into.y;
              float cover = Braces(p.y, (isX ? p.z : p.x) / wide, wide, s * fine * 1.4);
              float3 paint = float3(0.50, 0.30, 0.04) * (isX ? 0.35 : 0.65) * (side ? 0.45 : 1);
              all.rgb = lerp(all.rgb, paint, cover); all.a = max(all.a, cover);
              if (cover > 0.5) nearest = s;
          }

          return all;
      }

      // How near the line from the eye comes to a rope.
      float Rope(float3 d, float3 a, float3 b)
      {
          float3 l = b - a, n = cross(d, l); float s = saturate(dot(cross(a, d), n) / max(dot(n, n), 1e-5)); // of the way from a to b
          float3 p = a + l * s; return length(p - d * dot(p, d));
      }

      // The houses of the town. "p" is from the middle of the site, and 0 is the ground.
      float Town(float3 p, out int2 id, out float high, out float2 in0)
      {
          float2 q = p.xz / BLOCK + 0.5; int2 block = (int2)floor(q); float2 m = (frac(q) - 0.5) * BLOCK; // four houses between the streets
          int2 part = m > 0 ? int2(1, 1) : int2(0, 0); id = block * 2 + part; in0 = m - (part * 2.0 - 1) * 3.75;
          float r = Random(id * 3 + 7); high = all(block == 0) ? -1 : 1.6 + 7.5 * r * r;
          float house = Box(float3(in0.x, p.y - high * 0.5, in0.y), float3(3.2, max(high * 0.5, 0.01), 3.2));
          return min(house, min(BLOCK * 0.5 - max(abs(m.x), abs(m.y)) + 2.2, min(abs(m.x), abs(m.y)) + 0.5)); // not into a house next door
      }

      // Cars on a street, that go with the song.
      float3 Cars(float across, float along, int street, float soft)
      {
          float3 c = 0.05 * Cover(abs(across) - 0.06, soft) * step(0.5, frac(along * 0.4));
          for (int way = 0; way < 2; way++)
          {
              float2 q = float2(across - (way ? 0.85 : -0.85), along * 0.16 + (way ? 1 : -1) * (_Scroll * 0.045 + _Clock * 0.10));
              int car = (int)floor(q.y); float at = (frac(q.y) - 0.5) / 0.16 * (way ? 1 : -1) - 1.6 * (Random(car + way * 77 + street * 9) - 0.5), on = step(0.35, Random(car + way * 31 + street * 5));
              c += on * float3(1, 0.86, 0.62) * (0.9 * exp(-pow((abs(q.x) - 0.26) * 9, 2) - pow((at + 0.7) * 6, 2)) + 0.10 * exp(-q.x * q.x * 4) * exp(-abs(at + 1.3) * 1.2) * smoothstep(-0.6, -1.0, at));
              c += on * float3(1, 0.03, 0.015) * 0.7 * exp(-pow((abs(q.x) - 0.26) * 9, 2) - pow((at - 0.7) * 6, 2));
          }

          return c;
      }

      float3 Ground(float2 p, float soft)
      {
          float2 q = p / BLOCK; int2 block = (int2)floor(q + 0.5); float2 m = (q - block) * BLOCK, street = BLOCK * 0.5 - abs(m); // how far from the streets
          float3 c = float3(0.012, 0.016, 0.026) * (0.6 + 0.6 * Noise(p * 0.6));
          float2 corner = p / BLOCK; int2 no = (int2)floor(corner); float2 way = (frac(corner) - 0.5) * BLOCK; // from the middle of a crossing
          if (street.x < 2.0 && street.y > 2.0) c = float3(0.012, 0.014, 0.021) + Cars(way.x, p.y, no.x, soft);
          else if (street.y < 2.0 && street.x > 2.0) c = float3(0.012, 0.014, 0.021) + Cars(way.y, p.x, no.y + 40, soft);
          else if (min(street.x, street.y) > 2.0 && all(block == 0))
          {
              // the site: mud in the light of the lamps, a fence, and very few things
              float mud = Noise(p * 0.8) * 0.6 + 0.4 * Noise(p * 2.7);
              c = float3(0.075, 0.060, 0.050) * (0.25 + 0.5 * mud) * (0.35 + 2.0 * exp(-length(p - float2(-5.5, -5.5)) * 0.30) + 1.4 * exp(-length(p - float2(5.5, -6)) * 0.30));
              float pipes = Box(p - float2(-6.0, 0.8), float2(0.45, 1.7)); c = lerp(c, float3(0.09, 0.10, 0.12) * (0.4 + 0.6 * abs(sin(p.x * 10))), Cover(pipes, soft));
              float hut = Box(p - float2(6.0, 1.4), float2(0.7, 1.5)); c = lerp(c, float3(0.03, 0.06, 0.12) * (1 + step(p.y, 0)), Cover(hut, soft));
              c += float3(0.16, 0.13, 0.05) * Cover(abs(max(abs(m.x), abs(m.y)) - 7.2) - 0.06, soft);
          }

          float2 lamp = float2(min(abs(street.x - 2.3), 9), frac(m.y / 6.2 + 0.5) * 6.2 - 3.1), other = float2(min(abs(street.y - 2.3), 9), frac(m.x / 6.2 + 0.5) * 6.2 - 3.1);
          float r2 = min(dot(lamp, lamp), dot(other, other)); return c + Sodium * (0.12 * exp(-r2 * 0.9) + 1.1 * exp(-r2 * 22));
      }

      // Sparks that fall down the front of the tower. "p" is across and down from where they start.
      float Fall(float2 p, float age, int seed, float wide)
      {
          float all = 0;
          for (int layer = 0; layer < 2; layer++)
          {
              float2 q = float2((p.x + 0.12 * sin(p.y * 0.8 + seed)) * (3.2 + layer * 1.7), p.y * 0.14); int column = (int)floor(q.x);
              float speed = 1.2 + 1.1 * Random(column * 3 + seed), run = q.y - age * speed + Random(column + seed * 5) * 1.0;
              float head = frac(-run); int which = (int)floor(-run);
              all += step(0.48, Random(int3(column, which, seed + layer * 9))) * pow(1 - head, 8) * exp(-pow((frac(q.x) - 0.5) * 4.5, 2));
          }

          return all * exp(-p.x * p.x / (wide * wide * (1 + 0.12 * max(p.y, 0)))) * step(0, p.y);
      }

      // How far the front of the tower is from its middle, at a place "x" across from there. Both of its sides that we see are straight.
      float Front(float x, float turn) { float s = sin(turn), c = cos(turn); return max((-HALF - s * x) / max(c, 0.05), (-HALF + c * x) / max(s, 0.05)); }

      static const uint Name[20] = { 246, 247, 8435, 507952, 0, 246, 247, 4609, 237, 0,   2015344, 4617, 189, 0, 0, 8435, 4617, 113, 113, 237 };

      // One of the four sides, from outside. "u" is along it, "part" from the bottom to the top of this floor.
      float3 Side(float u, float part, int number, int face, float soft, float isNew, out float3 thin)
      {
          float w = (u / HALF * 0.5 + 0.5) * 6; int column = clamp((int)floor(w), 0, 5); float2 f = float2(frac(w), part);
          float r = Random(int3(column, number, face)), soft1 = soft / (2 * HALF / 6);
          float pane = Cover(abs(f.x - 0.5) - 0.34, soft1) * Cover(abs(f.y - 0.50) - 0.31, soft / STORY), bar = 1 - 0.75 * Cover(abs(f.x - 0.5) - 0.03, soft1);
          // who is at home: most of them, and with a new floor all its windows go on
          float lit = step(r, 0.62) * (0.45 + 0.55 * Random(int3(number, column, face + 9)));
          float up = _Since * 13; // Stage Power starts at the bottom
          float level = (FIRST + 8) * (0.30 + 0.75 * Random(int3(column, (int)floor(_Pulses), face + 3))) * (_Calm > 0 ? 1 : 0.55 + 0.45 * _Pulse);
          float dance = smoothstep(number - 0.5, number + 0.5, up) * lerp(0.10, 1.5, smoothstep(number, number + 1.2, level)) + 1.0 * exp(-pow((up - number) * 0.8, 2));
          lit = lerp(lit, dance, _Power) + 0.8 * isNew;
          float3 glass = lerp(Warm, r > 0.5 ? White * 0.9 : float3(1, 0.50, 0.16), 0.55 * Random(int3(column, face, number + 5)));
          float room = 0.45 + 0.75 * f.y; // the lamps are at the ceiling
          float3 wall = float3(0.044, 0.052, 0.074) * (face & 1 ? 1.0 : 0.50);
          float3 c = wall * (0.75 + 0.4 * Noise(float2(u * 2.0, number * 3))) * (part > 0.90 || part < 0.06 ? 1.7 : 1);
          c = lerp(c, glass * lit * room * bar * 0.44 + float3(0.006, 0.011, 0.022), pane);
          thin = glass * pane * bar * lit * lit * room * 0.10;
          return c;
      }

      static const float3 Dome = float3(2.55, 2.45, 2.85); // of the helmet

      float4 Site(OnLane i) : SV_Target
      {
          Look l = LookInto(i, -0.248); float3 d = l.to; float fine = l.fine, t;
          float turn = 0.785 + 0.36 * sin(_Clock * 0.13), built = Built(), floors = floor(built), rest = built - floors;
          bool isDone = floors >= FIRST + 8, isHat = floors >= FIRST + 7; floors = min(floors, FIRST + 7);
          float3 middle = float3(0, GROUND, AWAY); // we look at it from another side all the time, and go up with it a little
          middle.y -= 0.40 * STORY * (built - FIRST) + 0.8 * _Power * smoothstep(0, 1.5, _Since);
          float3 c = 0, thin = 0, mist = float3(0.010, 0.017, 0.036);
          // the same line, as the site sees it
          float3 o = -middle, to = d; o.xz = Turned(o.xz, turn); to.xz = Turned(to.xz, turn);

          float ground = -o.y / to.y, reach = ground; int2 id = 0; float high = 0; float2 in0 = 0; bool house = false;
          float3 into, outof; float top = floors * STORY;
          float2 hit = Through(o - float3(0, top * 0.5, 0), to, float3(HALF, top * 0.5, HALF), into, outof);
          bool tower = hit.x < hit.y;
          // the floor that comes next hangs over it
          float gap = isDone ? 0 : 0.25 + 4.6 * pow(1 - rest, 1.6) + 0.10 * sin(_Clock * 1.1) * (1 - rest); float3 into1, outof1; float base = top + gap;
          float2 next = Through(o - float3(0, base + STORY * 0.5, 0), to, float3(HALF, STORY * 0.5, HALF), into1, outof1);
          bool hangs = next.x < next.y && !isHat;
          float roof = isHat ? top : base + STORY;
          float helmet0 = -1; float3 hatNormal = 0, onHat = 0; // the helmet, with its front to us
          if (isHat)
          {
              float3 a0 = o - float3(0, base + 0.34, 0), to0 = to; a0.xz = Turned(a0.xz, -0.60); to0.xz = Turned(to0.xz, -0.60);
              float3 e = a0 / Dome, f = to0 / Dome; float a = dot(f, f), b = dot(e, f), under = b * b - a * (dot(e, e) - 1), s = (-b - sqrt(max(under, 0))) / a;
              if (under > 0 && e.y + f.y * s > 0) { helmet0 = s; onHat = a0 + to0 * s; hatNormal = normalize(onHat / (Dome * Dome)); }
              else for (int n = 0; n < 2 && helmet0 < 0; n++) // the brim, and how thick it is
              {
                  s = (-0.20 * n - a0.y) / to0.y; float3 p = a0 + to0 * s;
                  if (length(float2(p.x / 3.15, p.z / (p.z < 0 ? 4.6 : 3.1))) < 1) { helmet0 = s; onHat = p; hatNormal = normalize(float3(0.10 * p.x, 1, n ? -4 : 0.06 * p.z)); }
              }
          }


          if (!tower && !hangs)
          {
              t = (9.3 - o.y) / to.y; int steps = _Simple > 0 ? 14 : 24;
              for (int n = 0; n < steps && t < ground; n++)
              {
                  float near = Town(o + to * t, id, high, in0);
                  if (near < 0.04) { house = true; break; }
                  t += near;
              }

              if (house)
              {
                  float3 p = o + to * t; bool isX = abs(in0.x) > abs(in0.y); reach = t;
                  if (p.y > high - 0.10) c = float3(0.016, 0.021, 0.034) * (0.6 + 0.6 * Noise(p.xz * 1.4)) + 0.020 * Cover(abs(max(abs(in0.x), abs(in0.y)) - 3.0) - 0.07, t * fine);
                  else
                  {
                      float2 w = float2((isX ? in0.y : in0.x) * 1.4, p.y * 1.1); int2 no = (int2)floor(w) + id * 31; float2 f = frac(w);
                      c = float3(0.010, 0.013, 0.022) * (isX ? 1 : 1.6) + step(0.25, f.x) * step(f.x, 0.75) * step(0.3, f.y) * step(f.y, 0.8) * step(Random(no + (isX ? 0 : 500)), 0.16 + 0.10 * _Streak) * lerp(Sodium, White, 0.7 * Random(no + 7)) * 0.20;
                  }
              }
              else { float3 p = o + to * ground; c = Ground(p.xz, ground * fine); }

              float2 p1 = (o + to * reach).xz; // the light of the tower on what stands around it
              c += c * (Warm * 3 * _Streak + float3(1, 0.5, 0.2) * 1.5 * _Power) * exp(-max(length(p1) - HALF, 0) * 0.16);
              c = lerp(mist, c, exp(-max(reach - 62, 0) * 0.016));
          }

          float sheetAt = top - STORY * (2.0 + (floors > FIRST ? 1 - smoothstep(0.05, 0.40, rest) : 0)); // it is pulled up to each new floor
          float2 q = 0; float down = -1; // on the tower: how far across as we see it, and how far below the roof
          float landed = exp(-rest * 7) * step(FIRST + 0.5, floors) * (1 - _Power);
          if (hangs && (!tower || next.x < hit.x) || tower)
          {
              bool isNext = hangs && (!tower || next.x < hit.x); float3 a = isNext ? into1 : into; t = isNext ? next.x : hit.x; reach = t;
              float3 p = o + to * t, seen = d * t; bool isTop = a.y > a.x && a.y > a.z;
              if (isTop)
              {
                  float rim = HALF - max(abs(p.x), abs(p.z));
                  c = float3(0.030, 0.036, 0.047) * (0.75 + 0.4 * Noise(p.xz * 1.7)) * (0.7 + 0.8 * exp(-rim * 0.8));
                  float2 plate = min(frac(p.xz / 2.733 + 0.5), 1 - frac(p.xz / 2.733 + 0.5)) * 2.733; c *= 0.55 + 0.45 * smoothstep(0, 0.10, min(plate.x, plate.y));
                  c = lerp(c, step(0.5, frac((p.x + p.z) * 0.55)) * float3(0.24, 0.15, 0.012) + 0.008, Cover(rim - 0.24, t * fine));
                  if (!isNext && !isHat) c *= 0.35 + 0.65 * smoothstep(0, 4, gap); // in the shade of the next one
                  c += Warm * 0.05 * exp(-dot(p.xz, p.xz) * 0.12) * (0.4 + _Streak + _Power);
              }
              else
              {
                  bool isX = a.x > a.z; int face = isX ? 1 : 0; float u = isX ? p.z : p.x, y = isNext ? p.y - base : p.y; int number = isNext ? (int)floors : (int)floor(y / STORY); float part = isNext ? y / STORY : frac(y / STORY);
                  float isNew = !isNext && number == (int)floors - 1 ? landed : 0;
                  c = Side(u, part, number, face, t * fine, isNew, thin);
                  q = float2(seen.x, roof - p.y); down = q.y;
                  if (isNext)
                  {
                      // nobody lives there yet: steel, and a line of paint
                      float2 cell = float2((u / HALF * 0.5 + 0.5) * 6, part); float frame = min(min(frac(cell.x), 1 - frac(cell.x)) * 1.37, min(part, 1 - part) * STORY), zig = abs(abs(frac(cell.x * 0.5) * 2 - 1) - part) * 0.9;
                      c = float3(0.012, 0.016, 0.026) + float3(0.42, 0.13, 0.035) * (face ? 0.55 : 0.32) * max(Cover(frame - 0.11, t * fine), Cover(zig - 0.06, t * fine)); thin = 0;
                      c += Warm * 0.10 * rest * exp(-pow((part - 0.75) * 3, 2));
                  }
                  else if (abs(y - sheetAt) < STORY)
                  {
                      // the name of the firm, on two sheets that hang around the corner, under the newest windows
                      float2 b = float2(u, y - sheetAt); float cloth = Box(b, float2(HALF - 0.12, STORY * 0.98));
                      uint row = b.y > 0 ? 0 : 1; bool isLeft = !isX; float many = isLeft ? 4 : row == 0 ? 3 : 5, size = 1.02;
                      float2 at = float2(b.x / size + (many * 1.42 - 0.42) * 0.5, (b.y - (row == 0 ? 0.17 : -1.22)) / 0.53); int letter = (int)floor((at.x + 0.21) / 1.42);
                      float ink = letter < 0 || letter >= (int)many ? 9 : Letter(float2(at.x - letter * 1.42, at.y), Name[(isLeft ? 0 : 10) + row * 5 + (uint)letter]);
                      float3 sheet = lerp(float3(0.17, 0.105, 0.010) * (0.8 + 0.2 * sin(b.x * 2.4 + _Clock)), float3(0.004, 0.004, 0.006), Cover(ink - 0.19, t * fine * 1.2)) * (face ? 1 : 0.72);
                      c = lerp(c, sheet, Cover(cloth, t * fine)); thin *= step(0, cloth); down = lerp(down, -1, step(cloth, 0)); // no sparks on it
                  }

                  c *= 1 - 0.35 * exp(-(HALF - abs(u)) * 5); // corners
                  if (!isNext && !isHat) c *= 0.45 + 0.55 * smoothstep(0, 2.2, top - p.y + gap * 0.4);
              }

              c = lerp(mist, c, exp(-max(t - 62, 0) * 0.016));
          }

          if (helmet0 > 0)
          {
              bool isDome = onHat.y > 0.01; reach = helmet0; down = -1;
              // three ribs run over it from the front to the back: light on one side of each, and dark on the other
              float x = onHat.x, near = abs(x) < 0.62 ? x : abs(x) - 1.24, wide = abs(x) < 0.62 ? 0.30 : 0.19, side = abs(x) < 0.62 || x > 0 ? 1 : -1, rib = isDome ? smoothstep(0.25, 0.7, onHat.y) : 0;
              float slope = side * (exp(-pow((near - wide) * 13, 2)) - exp(-pow((near + wide) * 13, 2))) * rib, top0 = smoothstep(wide + 0.05, wide - 0.05, abs(near)) * rib;
              hatNormal = normalize(hatNormal + float3(1.3 * slope, 0, 0));
              float key = saturate(dot(hatNormal, normalize(float3(-0.62, 0.70, -0.45))));
              float shade = isDome ? 0.13 + 0.48 * key * key + 0.09 * top0 : 0.16 + 0.42 * key * key;
              shade *= isDome ? 0.72 + 0.28 * smoothstep(0, 0.5, onHat.y) : 0.35 + 0.65 * smoothstep(1.0, 1.22, length(onHat.xz / Dome.xz)); // where the two meet
              c = float3(0.66, 0.455, 0.010) * shade;
              float3 seen = to; seen.xz = Turned(seen.xz, -0.60);
              if (isDome) thin = float3(1, 0.97, 0.86) * 0.42 * pow(saturate(dot(reflect(seen, normalize(onHat / (Dome * Dome))), normalize(float3(-0.42, 0.85, 0.20)))), 90);
          }

          // sparks: a small one where the welder of this note is, and in Stage Power from the whole roof
          float3 hot = 0; float roofAt = middle.y + roof;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.2) continue;
              float x = _Hits[k].x * 2.1; float3 at = float3(x, roofAt - 0.1, AWAY + Front(x, turn)), off = at - d * dot(at, d); float r2 = dot(off, off);
              hot += Arc * (1.1 * exp(-r2 * 6) + 0.09 * exp(-r2 * 0.30)) * exp(-age * 6) * (_Calm > 0 ? 0.6 : 0.8 + 0.2 * Random(int2(k, (int)Jump(30))));
              if (down >= 0) hot += lerp(float3(1, 0.85, 0.6), float3(1, 0.35, 0.06), saturate(age * 1.2)) * Fall(float2(q.x - x, down), age, k * 13 + (int)_Hits[k].x, 0.45 + 0.9 * age) * exp(-age * 1.8) * smoothstep(0, 0.1, age) * step(down, age * 17) * 0.8;
          }

          if (_Power > 0)
          {
              float run = _Since - 0.75; // when the light is up there
              if (down >= 0)
              {
                  float pour = (Fall(float2(q.x, down), _Clock * 1.1, 3, 60) + Fall(float2(q.x * 1.6 + 3, down * 0.8), _Clock * 0.9 + 4, 8, 60)) * smoothstep(0, -2, down - run * 17);
                  hot += lerp(float3(1, 0.66, 0.24), float3(1, 0.24, 0.03), saturate(down / 13)) * pour * (1.0 + 0.6 * exp(-down * 0.25)) * _Power;
              }

              // and up into the air
              for (int n = 0; n < (_Simple > 0 ? 6 : 14); n++)
              {
                  float beat = _Clock * 0.75 + n / 14.0, age = frac(beat) * 1.33; if (run < age) continue;
                  float2 r = Random2(int2((int)floor(beat), n)); float3 way = float3((r.x - 0.5) * 9, 7 + 5 * r.y, -2.5 + 5 * frac(r.x * 7)), at = float3((r.x - 0.5) * 6, roofAt, AWAY) + way * age + float3(0, -9 * age * age, 0);
                  float3 speed = way - float3(0, 18 * age, 0); float far = Rope(d, at, at - speed * 0.07);
                  hot += float3(1, 0.62, 0.24) * _Power * (1.2 * smoothstep(0.13, 0.02, far) + 0.10 * exp(-far * far * 3)) * smoothstep(1.33, 0.7, age);
              }
          }

          // the crew stands on the newest floor and rides down with it
          float aside = isHat ? smoothstep(4, 1, gap) : 0; // they make room for the helmet, and the foreman rides on it
          for (int m = 0; m < 5; m++)
          {
              bool rides = isHat && m == 2; float x = rides ? 0 : (m - 2) * lerp(1.55, 1.15, aside) + (m < 2 ? -2.0 : 2.0) * aside * (m == 2 ? 0 : 1) + 0.5 * sin(_Clock * 0.4 + m * 2) * (1 - 0.6 * aside); float3 at = rides ? float3(0, middle.y + base + 0.25 + Dome.y, AWAY) : float3(x, roofAt, AWAY + Front(x, turn) + 0.75); float s = at.z / d.z; float2 b = (d * s).xy - at.xy;
              b.y -= _Power * (_Calm > 0 ? 0 : 0.55 * abs(sin((_Pulses + 0.13 * (m & 1)) * PI))); // they jump
              if (abs(b.x) > 0.9 || b.y > 2.4 || b.y < -0.1) continue;
              float wave = lerp(0.10 * sin(_Clock * 2 + m), 0.75 + 0.2 * sin(_Clock * 9 + m), _Power);
              float body = min(Line(b, float2(0, 0.55), float2(0, 0.95)) - 0.25, min(Line(float2(abs(b.x), b.y), float2(0.13, 0.05), float2(0.13, 0.5)) - 0.09, Line(float2(abs(b.x), b.y), float2(0.22, 1.05), float2(0.48, 0.65 + wave)) - 0.08));
              float2 h = b - float2(0, 1.42); float hat = max(length(h * float2(1, 1.1)) - 0.27, -h.y), brim = Box(h, float2(0.36, 0.045)), head = length(h + float2(0, 0.08)) - 0.19, soft = s * fine;
              c = lerp(c, b.y < 0.58 ? float3(0.020, 0.030, 0.060) : lerp(float3(0.22, 0.075, 0.010), float3(0.20, 0.20, 0.17), step(abs(b.y - 0.8), 0.07)), Cover(body, soft)); float solid = max(Cover(body, soft), Cover(head, soft));
              c = lerp(c, float3(0.09, 0.05, 0.035), Cover(head, soft)); float helmet = Cover(min(hat, brim), soft); c = lerp(c, (m == 2 ? float3(0.75, 0.80, 0.85) : float3(0.62, 0.40, 0.03)) * (0.26 + 0.20 * saturate(h.y * 4)), helmet);
              thin *= 1 - max(solid, helmet); hot *= 1 - 0.8 * max(solid, helmet);
          }

          // the crane behind it
          float3 mastAt = float3(-HALF - 2.0, 0, HALF + 1.2); float hook = base + STORY + 5.6, nearest = 1e9; // as the site sees it
          float4 steel = Beam(o - mastAt, to, 0.62, 0, hook + 1.2, fine, nearest); steel.a *= step(nearest, reach);
          c = lerp(c, steel.rgb * (0.30 + 0.35 * saturate((o.y + to.y * nearest) / 16)), steel.a); thin *= 1 - steel.a; hot *= 1 - 0.8 * steel.a;
          float3 from = o - mastAt - float3(0, hook + 1.2, 0), too = to; float swing = atan2(mastAt.z, -mastAt.x); from.xz = Turned(from.xz, swing); too.xz = Turned(too.xz, swing);
          nearest = 1e9; float4 arm = Beam(from.yxz, too.yxz, 0.48, -4, 13.5, fine, nearest); c = lerp(c, arm.rgb * 0.62, arm.a); thin *= 1 - arm.a;
          float3 hung = float3(0, middle.y + hook + 0.8, AWAY);
          float rope = Rope(d, hung, hung - float3(0, 2.6, 0));
          if (!isDone) for (int e = 0; e < 4; e++) { float2 at = Turned(float2(e & 1 ? 1 : -1, e & 2 ? 1 : -1) * (isHat ? 2.4 : HALF - 0.2), -turn); rope = min(rope, Rope(d, hung - float3(0, 2.6, 0), float3(at.x, isHat ? middle.y + base + 0.3 : roofAt, AWAY + at.y))); }
          c = lerp(c, 0.075, 0.8 * Cover(rope - 0.05, AWAY * 1.2 * fine));
          float3 lampAt = hung + float3(0, 0.4, 0), off0 = lampAt - d * dot(lampAt, d); thin += float3(1, 0.03, 0.02) * (exp(-dot(off0, off0) * 14) + 0.12 * exp(-dot(off0, off0) * 1.5)) * (_Calm > 0 ? 0.5 : 0.35 + 0.65 * pow(0.5 + 0.5 * sin(_Clock * 2.4), 3));

          c = pow(c, 1.3) * 2.6; // a clear night
          c *= 1 + 0.8 * _Power * exp(-abs(i.place.z + 3 - _Since * 22) * 0.35);
          c = UnderNotes(c, i.place.x) + (thin + hot * 0.9) * (0.65 + 0.35 * smoothstep(1.6, 2.4, abs(i.place.x)));
          // a girder on each side
          float edge = smoothstep(2.30, 2.34, abs(i.place.x)); float g = i.place.z + _Scroll;
          float3 girder = float3(0.030, 0.034, 0.042) * (0.6 + 0.4 * smoothstep(2.51, 2.36, abs(i.place.x)));
          float2 bolt = float2(abs(i.place.x) - 2.42, frac(g * 1.4) / 1.4 - 0.36); girder += 0.05 * smoothstep(0.045, 0.03, length(bolt)) - 0.02 * smoothstep(0.03, 0.0, abs(length(bolt) - 0.05));
          girder += White * smoothstep(0.02, 0.0, abs(abs(i.place.x) - 2.345)) * (0.10 + 0.20 * _Pulse * (0.4 + _Streak) + 0.45 * _Power);
          c = lerp(c, girder, edge);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
