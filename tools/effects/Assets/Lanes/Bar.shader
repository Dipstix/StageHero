// The dive bar of Last Call Lorraine, seen through the counter. A river of beer runs between two shelves that are full of bottles, down to an old
// jukebox. Every hit lights two bottles from within, and in Stage Power her bell swings under the glass and wakes all of them.
Shader "StageHero/Lanes/Bar" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Bar
      #pragma target 4.5
      #include "../Shared/World.hlsl"

      #define GONE (_Scroll * 0.3)  // how far we have come along the bar
      #define APART 2.3             // from one bottle to the next
      #define BEER -5.3             // how low it is
      #define END 25.0              // where the jukebox stands

      static const float3 Pink = float3(1, 0.06, 0.24), Teal = float3(0.04, 0.85, 0.72);

      float3 Glass(int id)
      {
          uint which = (uint)(Random(id + 11) * 6);
          return which == 0 ? float3(0.05, 0.75, 0.22) : which == 1 ? float3(1, 0.36, 0.05) : which == 2 ? float3(0.95, 0.10, 0.07) : which == 3 ? float3(0.10, 0.40, 1) : which == 4 ? float3(0.50, 0.13, 0.85) : float3(1, 0.55, 0.12);
      }

      // Each hit lights two bottles from within, for about half a second. "cell" is which bottle of its shelf it is.
      float Struck(int cell, float side, float low)
      {
          float all = 0;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.2) continue;
              int no = k * 11 + (int)_Hits[k].x * 3 + 40; bool isMiddle = abs(_Hits[k].x) < 0.5;
              bool isMine = isMiddle ? (Random(no + (side > 0 ? 7 : 0)) > 0.5) == (low > 0) : _Hits[k].x * side > 0;
              if (isMine && (uint)(cell + 16000) % 8u == (uint)(Random(no + (low > 0 ? 1 : 0) + (side > 0 ? 3 : 0)) * 8)) all = max(all, smoothstep(0, 0.05, age) * smoothstep(0.65, 0.12, age));
          }
          return all;
      }

      // When her bell rings, light runs along the shelves.
      float Rung(float z) { float off = frac(_Pulses * 0.5) * 2 * 14 - abs(z - 7.9); return _Power * (1 - _Calm) * smoothstep(0, 1.5, off) * exp(-max(off, 0) * 0.28) * 0.35; }

      // How wide a bottle is, "y" above its shelf: straight sides, a round shoulder, a straight neck, and a lip.
      // "own" is what is its own about each: four chances from its number.
      float4 Own(int id) { return frac(Random(id) * float4(1, 57.31, 313.7, 1093.3)); }
      float High(float4 own) { return 1.45 + 0.35 * own.y; }
      float Wide(float y, float4 own)
      {
          float high = High(own), kind = own.x, wide = 0.34 + 0.09 * own.z, neck = kind > 0.7 ? 0.15 : 0.115;
          float from = high * (kind < 0.35 ? 0.54 : 0.62), up = saturate((y - from) / (kind < 0.35 ? 0.34 : 0.22));
          float body = lerp(neck, wide, (1 - up * up) * (1 - 0.35 * up));
          return body + 0.035 * step(abs(y - high + 0.07), 0.07);
      }

      // Both shelves. x is without its side, and z is along the bar. "q" is where that is from the foot of the bottle.
      float2 Shelves(float3 p, float side, out int id, out float3 q, out float4 own)
      {
          float low = step(p.y, -2.35);
          float3 at = float3(low ? 2.44 : 2.74, low ? -4.57 : -2.31, 0);
          float cell = floor(p.z / APART + 0.5 * low);
          id = (int)cell * 4 + (side > 0 ? 1 : 0) + (low ? 2 : 0);
          own = Own(id);
          at.z = (cell + 0.5 - 0.5 * low) * APART + 0.2 * (own.w - 0.5);
          q = p - at; q.x += 0.08 * (own.z - 0.5);
          // they rattle when the bell rings
          float shake = _Power * exp(-abs(frac(_Pulses * 0.5) * 2) * 2) * (1 - _Calm);
          q.x += q.y * 0.05 * shake * sin(_Clock * 41 + id * 2.4);
          float high = High(own), bottle = max(length(q.xz) - Wide(q.y, own), q.y - high) * 0.72;
          float plank = min(Box(p.xy - float2(3.2, -2.36), float2(0.95, 0.05)), Box(p.xy - float2(3.0, -4.63), float2(1.05, 0.06)));
          return bottle < plank ? float2(bottle, 1) : float2(plank, 2);
      }

      // What lights the bottles from below and behind them, without their shapes. For what is far away and what is mirrored.
      float3 Glow(float y, float z, float side, float lit)
      {
          float low = step(y, -2.35), cell = floor(z / APART + 0.5 * low), at = frac(z / APART + 0.5 * low) - 0.5;
          int id = (int)cell * 4 + (side > 0 ? 1 : 0) + (low ? 2 : 0);
          float up = y + (low ? 4.6 : 2.3);
          return Glass(id) * exp(-at * at * 20) * smoothstep(1.9, 0.2, up) * (0.08 + 0.12 * _Streak + 1.2 * max(lit, Struck((int)cell, side, low)));
      }

      // The neon sign with this number, on a pane that looks at the player.
      static const uint Signs[40] =
      {
          57, 63, 56, 507952, 0, 2015344, 249, 249, 8435, 0,   56, 63, 62, 507952, 0, 56, 4617, 57, 9328, 237,
          8502, 63, 0, 0, 0, 4609, 247, 56, 9328, 0,      56, 247, 237, 4609, 0, 57, 247, 56, 56, 0,
      };
      float3 Sign(float2 p, int number, float soft, out float3 thin)
      {
          uint which = (uint)number % 4u;
          float2 q = p / 0.2; uint row = q.y > 0 ? 0 : 1;
          float letters = which == 1 && row == 1 ? 5 : which == 2 && row == 0 ? 2 : 4;
          float2 at = float2(q.x + letters * 0.7 - 0.05, q.y + (row > 0 ? 2.5 : -0.5));
          int letter = clamp((int)floor(at.x / 1.4 + 0.14), 0, 4);
          float wire = Letter(float2(at.x - letter * 1.4, at.y), Signs[which * 10 + row * 5 + (uint)letter]) * 0.2;
          float frame = abs(Box(p, float2(0.84, 0.70)) + 0.02);
          float buzz = 0.82 + 0.18 * step(0.3, Noise(float2(_Clock * 9, number))), tired = Random(number * 5 + letter) > 0.86 ? step(0.45, Noise(float2(_Clock * 3.1, letter + number))) * 0.5 + 0.5 : 1; // never so dark that a word looks like another one
          buzz = lerp(buzz, 1, _Calm); tired = lerp(tired, 0.9, _Calm);
          float3 a = which % 2u == 0u ? Pink : Teal, b = which % 2u == 0u ? Teal : Pink;
          float2 near = float2(max(Box(p - float2(0, row > 0 ? -0.3 : 0.3), float2(letters * 0.14 - 0.1, 0.16)), 0) * 0.6 + 0.05, frame), glow = 0.05 * exp(-near * 5) + 0.22 * exp(-near * 22);
          float2 tube = smoothstep(0.036 + soft, 0.010, float2(wire, frame));
          thin = (lerp(b, 1, 0.45 * tube.x) * tube.x * tired * 1.3 + lerp(a, 1, 0.25 * tube.y) * tube.y * 0.9) * buzz;
          return (b * glow.x * tired + a * glow.y * 0.8) * buzz;
      }

      // An old jukebox: arches of light around its window, and records behind it.
      float4 Jukebox(float2 p)
      {
          float2 q = p; q.y -= 2.0;
          float arch = q.y > 0 ? length(q) : abs(q.x), low = max(-p.y, 0);
          float inside = step(arch, 1.75) * step(0, p.y);
          if (inside == 0) return 0;
          float around = q.y > 0 ? atan2(abs(q.x), q.y) * 1.2 : 1.9 - q.y;
          float3 c = float3(0.05, 0.016, 0.008);
          float run = 0.55 + 0.45 * sin(around * 3 - _Pulses * PI);
          c += float3(1, 0.42, 0.04) * exp(-pow((arch - 1.55) * 13, 2)) * (0.5 + 0.8 * run);
          c += Pink * exp(-pow((arch - 1.28) * 15, 2)) * (1.3 - 0.8 * run);
          c += Teal * exp(-pow((arch - 1.05) * 19, 2)) * (0.4 + 0.6 * run);
          // bubbles rise in the outer tube
          c += float3(1, 0.7, 0.3) * exp(-pow((arch - 1.55) * 20, 2)) * step(0.7, Noise(float2(around * 7 + _Clock * 3, q.x > 0 ? 3 : 9)));
          float window = step(arch, 0.92) * step(1.75, p.y);
          float2 disc = p - float2(0, 2.05); disc.y *= 2.3; float r = length(disc);
          c += window * (float3(0.30, 0.10, 0.025) * (1.2 - 0.6 * q.y) + step(r, 0.8) * (-0.13 + 0.12 * pow(abs(cos(atan2(disc.y, disc.x) + _Clock * 2)), 12)) + step(r, 0.25) * Pink * 0.5);
          float grille = step(arch, 0.92) * step(p.y, 1.55) * step(0.15, p.y);
          c += grille * float3(0.55, 0.25, 0.06) * (0.12 + 0.5 * smoothstep(0.25, 0.1, abs(frac(p.x * 4.5 + abs(frac(p.y * 1.2) - 0.5)) - 0.5))) * (0.45 + 0.7 * _Pulse);
          return float4(c * (0.5 + 0.4 * _Streak + 0.3 * _Power), 1);
      }

      float Bell(float3 p)
      {
          // it hangs at 0, and its mouth is 2.5 below that
          float down = -p.y, r = length(p.xz);
          float up = saturate(1 - down / 0.95), wide = 0.66 * sqrt(1 - up * up) + 0.34 * smoothstep(0.5, 2.3, down) + 0.50 * pow(saturate((down - 1.35) / 1.15), 2.5); // round at its shoulder
          return min(max(abs(r - wide) - 0.05, max(down - 2.5, -down)), length(p) - 0.17) * 0.6;
      }

      float4 Bar(OnLane i) : SV_Target
      {
          float3 o = float3(i.place.x, 0, i.place.z), d = i.place - i.eye; float away = length(d); d /= away;
          float fine = max(length(ddx(d)), 1e-5);
          float side = 1; // of the shelf that is looked at
          float t = 0, hit = 0; int id = 0; float3 p = o, q = 0; float4 own = 0;
          float floor0 = BEER / d.y, wall = END / d.z - o.z / d.z;
          float back = (3.2 - abs(o.x)) / max(abs(d.x), 1e-4), most = min(min(floor0, wall), d.x * o.x < 0 ? 1e4 : back);
          int steps = _Simple > 0 ? 32 : 42; float enough = _Simple > 0 ? 2 : 1; float2 near = 0;
          t = max(max((1.88 - abs(o.x)) / max(abs(d.x), 1e-4), -0.12 / d.y), 0); // the first place where a bottle can be
          for (int n = 0; n < steps && t < most; n++)
          {
              p = o + d * t; side = p.x < 0 ? -1 : 1;
              near = Shelves(float3(abs(p.x), p.y, p.z + GONE), side, id, q, own);
              if (near.x < (away + t) * fine * enough) { hit = near.y; break; }
              t += min(near.x, 0.75);
          }

          if (_Simple > 0 && hit == 0 && t < most && near.x < 0.03) hit = near.y; // it was nearly there
          float3 c = 0, thin = 0; // what is thin may be brighter
          float far = away + t;
          if (hit > 0 && t < most)
          {
              float3 at = float3(abs(p.x), p.y, p.z + GONE);
              float low = step(p.y, -2.35), lit = max(Rung(p.z), Struck((int)floor(at.z / APART + 0.5 * low), side, low)), up = p.y + (low ? 4.55 : 2.3);
              if (hit < 1.5)
              {
                  // "across" is where on the glass this is, seen from here: 0 in the middle and 1 at both edges. So the light on it stays straight.
                  float2 v = normalize(float2(d.x * side, d.z)); float across = clamp((q.x * v.y - q.z * v.x) / Wide(q.y, own) * side, -1, 1), core = 1 - across * across;
                  float high = High(own), full = high * (0.30 + 0.40 * Random(id + 21)); // how much is left in it
                  float3 tint = Glass(id);
                  float awake = smoothstep(1.0 - 0.85 * _Streak, 1.15 - 0.85 * _Streak, Random(id + 41)); // more of them glow when it goes well
                  float wet = smoothstep(0.03, -0.03, q.y - full), soft = fine * far / 0.35;
                  // the light behind the shelf comes through the glass
                  float through = (0.030 + 0.055 * awake + 0.10 * exp(-q.y * 2.4)) * lerp(0.45, 1, wet);
                  c = tint * lerp(tint, 1, 0.10) * through * (0.10 + 1.25 * core * core);
                  c += tint * exp(-pow((q.y - full) * 26, 2)) * 0.10 * core;
                  // lit from inside: a bright core, and a dark edge
                  float heart = core * core * exp(-pow((q.y - 0.42 * high) * 1.5, 2));
                  c += tint * lit * (0.10 + 0.55 * core); thin += lerp(tint, 1, 0.26 * heart * lit) * lit * (0.10 * core + 1.25 * pow(heart, 1.4));
                  // paper on it
                  float paper = step(abs(q.y - 0.42), 0.20) * step(0.62, Random(id + 31)) * step(abs(across), 0.94);
                  float3 ink = lerp(float3(0.50, 0.38, 0.22), tint * 0.5, step(abs(q.y - 0.42), 0.07));
                  c = lerp(c, ink * (0.05 + 0.03 * awake + 0.22 * lit) * (0.35 + 0.65 * core), paper); thin *= 1 - 0.75 * paper;
                  // a thin rim of light, and one straight shine
                  float rim = smoothstep(1 - 0.07 - 1.5 * soft, 1 - 0.01, abs(across)), shine = smoothstep(0.075 + soft, 0.02, abs(across + 0.52)) * smoothstep(0.06, 0.14, q.y);
                  thin += lerp(tint, 1, 0.30) * rim * (0.045 + 0.035 * awake + 0.12 * lit);
                  thin += lerp(tint, 1, 0.65) * shine * (0.10 + 0.04 * awake + 0.2 * lit) * (1 - 0.6 * paper);
                  float hole = length(q.xz) / Wide(high - 0.05, own);
                  if (q.y > high - 0.02) { c *= 0.3; thin = lerp(tint, 1, 0.3) * (0.02 + 0.13 * smoothstep(0.55, 0.8, hole)) * (1 + lit); } // its mouth
              }
              else
              {
                  float edge = low ? step(at.x, 1.99) : step(at.x, 2.28);
                  c = float3(0.010, 0.004, 0.002) + Glow(p.y + 0.3, at.z, side, 0) * 0.30; thin += edge * float3(1, 0.42, 0.10) * (0.05 + 0.10 * _Streak + 0.3 * lit);
              }

              c *= exp(-t * 0.03); thin *= exp(-t * 0.03);
          }
          else if (back < min(floor0, wall) && d.x * o.x >= 0)
          {
              // the wall behind the bottles, with lamps under the shelves
              t = back; p = o + d * t; far = away + t;
              float low = step(p.y, -2.35), up = p.y + (low ? 4.57 : 2.31); side = p.x < 0 ? -1 : 1;
              c = float3(1, 0.36, 0.06) * (0.012 + 0.075 * exp(-up * 1.7)) * (0.6 + 0.4 * _Streak) + Glow(p.y, p.z + GONE, side, Rung(p.z)) * 0.55;
              c *= exp(-t * 0.03);
          }
          else if (floor0 < wall)
          {
              // the beer
              t = floor0; p = o + d * t; far = away + t;
              float z = p.z + GONE * 1.4;
              float swell = 0.35 + 0.65 * _Pulse;
              float calm = exp(-far * 0.035);
              float2 slope = float2(0.05 * sin(p.x * 2.3 + z * 0.9 + _Clock), 0) + swell * float2(0.35, 1) * (0.10 * sin(z * 2.6 + 0.8 * sin(p.x * 1.9 + _Clock) + _Clock * 1.3)
                  + calm * 0.13 * sin(z * 6.1 + 1.6 * sin(p.x * 2.7 - _Clock * 0.7) - _Clock * 2.1) + calm * 0.28 * (Noise(float2(p.x * 2.6 + 0.3 * _Clock, z * 7 + _Clock)) - 0.5));
              float ring = 0;
              float toBell = length(p.xz - float2(0, 7.9)), rang = frac(_Pulses * 0.5) * 2;
              for (int b = 0; b < 2; b++) { float off = toBell - (rang + b * 2) * 5; ring += exp(-off * off * 1.8) * exp(-(rang + b * 2) * 0.6); }
              ring *= _Power * (1 - _Calm);
              slope += (p.xz - float2(0, 7.9)) / max(toBell, 0.3) * ring * 0.35;
              for (int k = 0; k < (_Simple > 0 ? 2 : 8); k++)
              {
                  float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.2) continue;
                  float2 q = p.xz - float2(_Hits[k].x * 0.9, 7); float r = length(q), off = r - age * 7;
                  slope += q / max(r, 0.2) * exp(-off * off * 3) * exp(-age * 3) * 0.3 * cos(off * 5);
              }

              float3 r = normalize(float3(d.x + slope.x, -d.y + abs(slope.y) * 0.4, d.z + slope.y));
              float sideways = r.x < 0 ? -1 : 1, w = (2.35 - sideways * p.x) / max(abs(r.x), 0.02);
              float3 q = p + r * w;
              float3 mirror = 0;
              if (q.z < END && q.y < -0.3) mirror += Glow(q.y, q.z + GONE, sideways, Rung(q.z)) * exp(-w * 0.05);
              float toEnd = (END - p.z) / d.z, column = p.x + d.x * toEnd + slope.x * 9, low = saturate(1.1 - toEnd * 0.035);
              mirror += (float3(1, 0.40, 0.04) * exp(-pow((abs(column) - 1.5) * 3, 2)) + Pink * exp(-pow((abs(column) - 1.15) * 4, 2)) * 0.8 + float3(0.5, 0.2, 0.05) * exp(-column * column) * 0.5) * (0.12 + 0.5 * low) * (0.7 + 0.5 * _Pulse) * saturate(0.55 + slope.y * 5) * 1.6;
              // the neon tubes along the counter, mirrored
              for (int s = -1; s <= 1; s += 2)
              {
                  float2 up = p.xy + r.xy * ((-0.2 - p.y) / r.y); float x = up.x - s * 1.9;
                  mirror += (s < 0 ? Pink : Teal) * (0.012 / (0.012 + x * x)) * 0.75 * saturate(0.5 + slope.y * 5);
              }

              float bright = pow(1 - saturate(r.y), 3);
              float2 cell = float2(p.x * 3.2, z * 2.1); int2 no = (int2)floor(cell); float2 where = frac(cell) - 0.25 - 0.5 * Random2(no);
              float grow = frac(_Clock * 0.6 + Random(no + 5)), bubble = length(where) - 0.16 * grow;
              float bubbles = smoothstep(0.07, 0.0, abs(bubble)) * step(0.55, Random(no + 9)) * (1 - grow);
              float foam = smoothstep(0.62, 0.80, Clouds(float2(p.x * 1.6, z * 0.8) + 0.2 * slope, 3) + 0.62 * smoothstep(1.3, 2.3, abs(p.x) + 0.2 * sin(z * 1.3)));
              float cells = 0.25;
              for (int f = 0; f < (_Simple > 0 ? 0 : 2); f++)
              {
                  float2 net = float2(p.x * 6.5 + f * 0.37 + 0.7 * z, z * 5.5 - 0.9 * p.x) * (1 + 0.8 * f); int2 pore = (int2)floor(net); float2 in0 = frac(net) - 0.3 - 0.4 * Random2(pore);
                  float size = 0.18 + 0.32 * Random(pore + 3), rim0 = length(in0) / size;
                  cells += (0.35 * smoothstep(1.05, 0.9, rim0) * (0.35 + 0.65 * rim0) + 0.5 * exp(-dot(in0 - 0.4 * size, in0 - 0.4 * size) * 160)) * saturate(1.4 - far * 0.04);
              }
              float light = pow(saturate(Noise(float2(p.x * 1.3 + slope.x * 3, z * 0.5 + _Clock * 0.3)) * 1.3 - 0.2), 2); float3 deep = float3(0.10, 0.030, 0.0025) * (0.10 + 0.45 * light * (0.5 + 0.5 * _Streak) + 0.35 * _Pulse * _Streak);
              thin += float3(1, 0.62, 0.2) * pow(saturate(slope.y * 3.5 + 0.3 * bright), 6) * 0.4;
              c = deep + mirror * (0.12 + 0.88 * bright) * 0.9 + float3(0.5, 0.24, 0.05) * bubbles * 0.25;
              c = lerp(c, float3(0.30, 0.20, 0.10) * (0.08 + 0.5 * cells) * (0.6 + 0.5 * _Streak) + mirror * 0.25, foam * 0.9);
              thin += float3(1, 0.6, 0.2) * ring * ring * 0.25;
          }
          else
          {
              // the end of the bar
              t = wall; p = o + d * t; far = away + t;
              float4 box = Jukebox(float2(p.x, p.y - BEER) / 0.86);
              float2 brick = float2(p.x * 1.1 + 0.5 * floor(p.y * 2.4), p.y * 2.4);
              c = float3(0.030, 0.007, 0.006) * smoothstep(0, 0.1, frac(brick.x)) * smoothstep(0, 0.14, frac(brick.y)) * (0.2 + 3 * exp(-length(p.xy - float2(0, BEER + 2)) * 0.7));
              float2 sign = float2(p.x, p.y - BEER - 3.34);
              if (abs(sign.x) < 2.2 && sign.y > -0.2)
              {
                  static const uint Name[10] = { 57, 4617, 8502, 507952, 249, 8435, 0, 4609, 247, 243 };
                  float2 at = float2(sign.x / 0.30 + 6.8, (sign.y - 0.12) / 0.36); // one line, for the lane fades out above it
                  int letter = clamp((int)floor(at.x / 1.4 + 0.14), 0, 9);
                  float wire = Letter(float2(at.x - letter * 1.4, at.y), Name[letter]) * 0.36;
                  float3 color = lerp(Pink, float3(1, 0.42, 0.06), smoothstep(0.1, 1.0, sign.x));
                  c += color * 0.16 * exp(-max(Box(sign - float2(0, 0.45), float2(1.7, 0.25)), 0) * 2.2); thin += lerp(color, 1, 0.25) * smoothstep(0.07, 0.02, wire) * (0.7 + 0.3 * _Pulse);
              }

              c = lerp(c, box.rgb * 0.5, box.a); thin += pow(box.rgb, 2) * box.a * 0.5;
          }

          // small neon signs hang over the shelves, never more than two
          for (int m = 0; m < 2; m++)
          {
              int number = (int)floor((o.z + GONE) / 13) + m + 1;
              float at = number * 13 - GONE, s = (at - o.z) / d.z;
              if (s < 0 || s > t || at > END) continue;
              float2 q = ((o + d * s).xy - float2((number & 1) ? 2.10 : -2.10, -0.70)) / 0.58;
              if (abs(q.x) > 1.3 || abs(q.y) > 1.2) continue;
              float3 tubes, sign = Sign(q, number, (away + s) * fine / 0.58, tubes); float on = (0.50 + 0.14 * _Streak + 0.20 * _Power) * lerp(0.40, 1, smoothstep(4, 9, at)) * smoothstep(23, 18, at) * smoothstep(-3, 2, at); // calm where the notes arrive
              float glass = step(Box(q, float2(0.84, 0.70)), 0) * smoothstep(23, 18, at) * smoothstep(-3, 2, at);
              c = lerp(c, c * 0.3, glass) + sign * on; thin = lerp(thin, thin * 0.3, glass) + tubes * on * 0.9;
          }

          // her bell
          if (_Power > 0)
          {
              float swing = 0.52 * sin(_Pulses * PI) * (1 - 0.6 * _Calm);
              float3 from = o - float3(0, -0.4 - 3.5 * (1 - _Power), 7.9), to = d;
              from.xy = Turned(from.xy, swing); to.xy = Turned(to.xy, swing);
              float s = max(dot(-from - float3(0, 1.3, 0), to) - 2.4, 0), stop = s + 5; bool rings = false;
              float close = 9;
              for (int n = 0; n < (_Simple > 0 ? 24 : 38) && s < stop; n++) { float near = Bell(from + to * s); close = min(close, near); if (near < 0.01) { rings = true; break; } s += near; }
              float shade = 1 - 0.75 * _Power * exp(-max(close, 0) * 2.2); c *= shade; thin *= shade;
              if (rings) // in front of all the bottles
              {
                  float3 q = from + to * s; float2 e = float2(0.02, -0.02);
                  float3 normal = normalize(e.xyy * Bell(q + e.xyy) + e.yyx * Bell(q + e.yyx) + e.yxy * Bell(q + e.yxy) + e.xxx * Bell(q + e.xxx));
                  float3 r = reflect(to, normal);
                  float inside = step(dot(q.xz, normal.xz), 0);
                  float round = atan2(q.x, -q.z), shine = exp(-pow((round + 0.75) * 4, 2)) + 0.6 * exp(-pow((round - 0.95) * 6, 2)) + 0.25 * exp(-pow((round - 0.1) * 2.5, 2));
                  float band = smoothstep(0.03, 0.01, abs(abs(-q.y - 1.95) - 0.09)) + smoothstep(0.03, 0.01, abs(-q.y - 0.75));
                  c = float3(0.80, 0.34, 0.035) * (0.015 + 1.1 * shine * (0.35 + 0.65 * saturate(-q.y * 0.45))) * (1 - 0.85 * inside) * (1 - 0.65 * band) * smoothstep(0.02, 0.45, -dot(normal, to)); // dark at its edge
                  thin = float3(1, 0.68, 0.28) * (exp(-pow((round + 0.75) * 8, 2)) * 0.42 * (1 + 2 * exp(-pow((round + 0.75) * 22, 2))) + exp(-pow((round - 0.95) * 16, 2)) * 0.25 + 0.5 * pow(saturate(normal.y), 6) * exp(-pow(round + 0.4, 2)) + smoothstep(0.06, 0.02, abs(q.y + 2.46)) * 0.25) * (1 - inside) * (1 - 0.6 * band);
                  thin += (Pink * exp(-pow((round + 1.35) * 9, 2)) + Teal * exp(-pow((round - 1.35) * 9, 2))) * 0.6 * (1 - inside);
              }
          }

          c *= 1 + 0.7 * _Power * exp(-abs(o.z + 3 - _Since * 22) * 0.35);
          c = UnderNotes(c, o.x) + thin * (1 - 0.3 * _Power) * (0.7 + 0.4 * smoothstep(1.6, 2.4, abs(o.x)));
          // the counter itself: thick glass with a brass rail
          float edge = smoothstep(2.32, 2.51, abs(o.x));
          float rail = smoothstep(2.38, 2.43, abs(o.x)) * smoothstep(2.50, 2.45, abs(o.x));
          c = lerp(c, float3(0.020, 0.008, 0.004), edge * 0.75) + rail * (o.x < 0 ? Pink : Teal) * (0.16 + 0.2 * _Pulse * (0.4 + _Streak) + 0.35 * _Power);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
