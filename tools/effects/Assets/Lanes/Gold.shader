// Goldie's vault. A sea of molten gold runs towards the player, and over it a golden record rises like the sun, higher with every hit in a row.
// Hits throw up coins, a streak breaks open the boxes along the walls, and in Stage Power all of it pours out at once.
Shader "StageHero/Lanes/Gold" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Vault
      #pragma target 4.5
      #include "../Shared/World.hlsl"

      #define SEA -5.0
      #define WALL 6.3
      #define ROOF 5.2
      #define FAR 46.0      // where the record is
      #define SIZE 5.1      // of the record
      #define GONE (_Scroll * 0.30)
      static const float3 Gold = float3(1.0, 0.47, 0.045), Pale = float3(1.0, 0.74, 0.24), Dark = float3(0.40, 0.12, 0.010);

      float Shameless() { return max(_Streak, _Power); }
      float High() { return SEA + SIZE * (lerp(-0.45, 0.55, smoothstep(0, 1, _Streak)) + (0.95 - lerp(-0.45, 0.55, smoothstep(0, 1, _Streak))) * _Power * smoothstep(0, 1.1, _Since)) + 0.10 * _Pulse; }

      // How far a box is open. Two on each side open at 25 notes in a row, two more at 50, and all of them in Stage Power.
      static const float2 BOX = float2(7.0, 2.04);
      float Open(int2 id, bool isRight)
      {
          uint n = (uint)(id.x + (isRight ? 1 : 0) + 300000) % 3u; float when = id.y == 1 && n == 0 ? 0.28 : id.y == 2 && n == 1 ? 0.58 : 9;
          return max(smoothstep(when, when + 0.06, _Streak), _Power * smoothstep(0, 0.25, _Since - 0.9 * Random(id * 7 + 3)) * step(Random(id + 40), 0.7));
      }

      // A star with five points. Below 0 inside, and "size" is how far its points go.
      float FivePoints(float2 p, float size)
      {
          float a = abs(frac(atan2(p.x, p.y) / (2 * PI) * 5 + 0.5) - 0.5) * 2 * PI / 5; float2 q = length(p) * float2(cos(a), sin(a));
          float2 tip = float2(size, 0), way = normalize(size * 0.40 * float2(0.809, 0.588) - tip);
          return dot(q - tip, float2(way.y, -way.x));
      }

      // The record. "p" is 1 at its edge. The last number is what is thin and may be bright.
      float4 Record(float2 p, float fine)
      {
          float r = length(p), turn = atan2(p.y, p.x), spin = turn - _Clock * 1.1;
          float light = 0.32 + 0.33 * _Streak + 0.06 * _Power; // in Stage Power the shine needs room
          float3 c; float thin = 0;
          if (r < 0.34)
          {
              // the label, black with a star on it
              float2 q = Turned(p, -_Clock * 1.1) / 0.34; float star = FivePoints(q, 0.56), rings = min(abs(length(q) - 0.90), abs(length(q) - 0.74) + 0.012);
              c = lerp(float3(0.012, 0.007, 0.004), Pale * 0.30, max(Cover(star - 0.0, fine * 4), Cover(rings - 0.03, fine * 4)));
              float beads = length(float2(frac(atan2(q.y, q.x) / (2 * PI) * 20) - 0.5, (length(q) - 0.82) * 7)); c += Pale * 0.12 * smoothstep(0.28, 0.12, beads);
              c *= 0.4 + 0.9 * light;
              if (length(q) < 0.06) c = Gold * 0.5;
          }
          else
          {
              float groove = 0.5 + 0.5 * sin(r * 215), gap = min(min(abs(r - 0.48), abs(r - 0.61)), min(abs(r - 0.73), abs(r - 0.86)));
              float uneven = Noise(float2(r * 34, 3)) * 0.6 + 0.4 * Noise(float2(r * 90, 8));
              // light on a record stands still, in the shape of two fans
              float fan = pow(abs(cos(turn - 0.95 + 0.10 * (uneven - 0.5))), 26) + 0.55 * pow(abs(cos(turn + 0.35 + 0.16 * (uneven - 0.5))), 60) + 0.35 * pow(abs(cos(turn - 1.9)), 90);
              float warp = 0.5 + 0.5 * cos(spin * 1 + r * 2); // it is not quite flat
              c = Gold * float3(1, 0.85, 1) * (0.040 + 0.055 * warp) * (0.7 + 0.5 * uneven) * (0.72 + 0.28 * groove);
              c += lerp(Gold, Pale, 0.18 * fan) * fan * (0.45 + 0.8 * uneven) * (0.6 + 0.4 * groove) * light * 1.5;
              c *= 0.30 + 0.70 * smoothstep(0.004, 0.016 + fine, gap);
              // in Stage Power one shine goes over it slowly, from the left to the right, and then again after a while
              float shine = dot(p, float2(0.86, -0.51)) + 1.5 - 4.4 * frac(max(_Since - 1.3, 0) / (_Calm > 0 ? 14 : 7)); shine = _Power * (exp(-shine * shine * 22) + 0.8 * exp(-shine * shine * 260));
              c += lerp(Gold, Pale, 0.5) * shine * (0.35 + 0.5 * groove) * 0.70;
              thin = shine * (0.04 + 0.16 * uneven) * (0.5 + 0.5 * groove) + fan * light * (0.32 - 0.10 * _Power) * uneven * uneven + smoothstep(0.022, 0.0, abs(r - 0.985)) * light * 0.7 * (0.5 + 0.5 * p.y);
          }

          return float4(c, thin);
      }

      // Streams of gold out of a box. "low" is how far below the box.
      float Stream(float along, float low, int id)
      {
          float x = along + 0.10 * sin(low * 1.1 + id) + 0.05 * sin(low * 2.7 - _Clock * 3 + id);
          return exp(-x * x * 16 / (0.5 + 0.12 * low)) * (0.65 + 0.35 * Noise(float2(along * 9, low * 1.3 - _Clock * 5)));
      }

      // What is above the sea: walls full of boxes, the roof, and the record. From "o" to "d".
      float3 Room(float3 o, float3 d, float fine, bool isMirror, out float3 thin)
      {
          thin = 0; float3 c = 0;
          float side = d.x < 0 ? -1 : 1;
          float wall = (WALL - side * o.x) / max(abs(d.x), 1e-4), roof = d.y > 0 ? (ROOF - o.y) / d.y : 1e6, end = (FAR + 9 - o.z) / max(d.z, 1e-4);
          float t = min(wall, min(roof, end)); float3 p = o + d * t; float far = isMirror ? t + o.z : t; float glory = Shameless();
          if (t == wall)
          {
              float2 cell = float2((p.z + GONE) / BOX.x, (p.y - SEA) / BOX.y); int2 id = (int2)floor(cell); int no = id.x * 13 + id.y * 5 + (side > 0 ? 700 : 0);
              float2 q = (frac(cell) - 0.5) * BOX; float soft = far * fine, open = Open(id, side > 0);
              // the door turns on its left side, so the more it is open the less of it is seen
              float2 half0 = BOX * 0.5 - float2(0.22, 0.13); float leaf = q.x + half0.x - half0.x * (1 - 0.88 * open); // from the middle of the door
              float frame = Box(q, half0), door = max(frame, leaf - half0.x * (1 - 0.88 * open)); float2 m = float2(leaf / (1 - 0.88 * open), q.y);
              float sheen = 0.35 + 0.65 * pow(saturate(0.5 + 0.5 * sin(p.z * 0.35 + p.y * 0.6 + 1.0)), 3);
              float3 face = Gold * (0.070 + 0.100 * sheen) * (0.8 + 0.3 * Noise(float2(p.z * 1.1, p.y * 26))); // brushed
              float inset = Box(m, half0 - float2(0.42, 0.20)); face = lerp(face, Dark * 0.03, Cover(abs(inset) - 0.035, soft)); face *= inset < 0 ? 0.72 : 1;
              // a wheel with four arms, that turns when the box opens
              float2 wheel = Turned(float2(m.x * 0.42, m.y), open * 5 + 0.4); float round0 = length(wheel), arms = min(abs(wheel.x), abs(wheel.y));
              face = lerp(face, Pale * (0.24 + 0.30 * saturate(m.y * 2 + 0.4)), Cover(min(abs(round0 - 0.42) - 0.065, max(arms - 0.045, round0 - 0.42)), soft));
              // an open box is full of light, and of bars of gold
              float shelf = frac((q.y + half0.y) / 0.52), bar = min(abs(frac(q.x / 0.9 + 0.5 * floor((q.y + half0.y) / 0.52)) - 0.5) * 2, 1);
              float3 inside = Gold * (0.10 + 0.20 * exp(-abs(q.y + 0.6) * 1.6)) * (0.55 + 0.45 * smoothstep(0.98, 0.86, bar) * smoothstep(0.0, 0.18, shelf)) * (0.85 + 0.25 * _Pulse);
              c = lerp(Dark * 0.02, lerp(inside, face, Cover(door, soft)), Cover(frame, soft));
              c += Pale * (0.30 + 0.35 * open) * Cover(abs(frame) - 0.045, soft) * (q.y > 0 ? 1 : 0.45);
              thin += float3(1, 0.42, 0.05) * open * Cover(frame, soft) * (1 - Cover(door, soft)) * (0.16 + 0.40 * exp(-abs(q.y + 0.7) * 2)) * (0.45 + 0.55 * smoothstep(0.98, 0.80, bar) * smoothstep(0.0, 0.22, shelf));
              thin += float3(1, 0.5, 0.1) * open * 0.10 * exp(-max(frame, 0) * 3); // it shines on the wall around it
              // and it runs down over the ones below
              for (int k = 0; k < (_Simple > 0 ? 1 : 3); k++)
              {
                  int above = no + (k + 1) * 5; float pours = Open(id + int2(0, k + 1), side > 0) * step(0.35, Random(above + 3));
                  float low = BOX.y * (0.5 + k) - q.y, s = Stream(q.x - 1.2 * (Random(above + 9) - 0.5), low, above) * pours;
                  c = lerp(c, lerp(Gold, Pale, s * s) * (0.12 + 0.30 * s), saturate(s * 1.5)); thin += Pale * 0.18 * pow(s, 5);
              }

              c *= exp(-max(far - 30, 0) * 0.02) * (0.35 + 0.65 * smoothstep(ROOF, SEA, p.y));
          }
          else if (t == roof)
          {
              // rows of lamps in a black roof, with golden ribs
              float2 g = float2(p.x / 2.1, (p.z + GONE) / 5.4); float2 f = abs(frac(g + float2(0.5, 0)) - 0.5) * float2(2.1, 5.4);
              c = Dark * 0.05 + Gold * 0.16 * Cover(abs(f.x - 1.05) - 0.07, far * fine) + Gold * 0.10 * Cover(f.y - 0.12, far * fine);
              float lamp = length(float2(f.x, (frac(g.y) - 0.5) * 5.4) * float2(1, 0.5));
              c += Pale * (0.55 * exp(-lamp * lamp * 14) + 0.06 * exp(-lamp * 2)) * (0.5 + 0.35 * _Pulse + 0.5 * glory);
              c *= exp(-max(far - 30, 0) * 0.018);
          }
          else
          {
              // the wall at the end: rays of gold in black stone
              float2 q = float2(p.x, p.y - SEA); float ray = frac(atan2(q.x, q.y) * 5.0 + 0.5), edge = min(ray, 1 - ray) * length(q) / 5.0;
              c = Dark * 0.07 + Gold * (0.07 + 0.08 * glory * (1 - _Power)) * Cover(edge - 0.07, far * fine) + Gold * 0.03 * step(0.5, frac(atan2(q.x, q.y) * 2.5 + 0.25)) * saturate(1 - length(q) * 0.07);
          }

          float s0 = (FAR - o.z) / max(d.z, 1e-4); float2 q0 = ((o + d * s0).xy - float2(0, High())) / SIZE;
          float r = length(q0);
          if (s0 > 0 && s0 < t + 0.5 && r < 1)
          {
              float4 record = Record(q0, (isMirror ? s0 + o.z : s0) * fine / SIZE); c = record.rgb; thin = float3(1, 0.62, 0.12) * record.a * 1.3;
          }
          else if (s0 > 0)
          {
              // it shines
              float a = atan2(q0.x, q0.y) / (2 * PI) + 0.5; float n = a * 30 - _Clock * 0.5; uint ray = (uint)(int)(floor(n) + 3000000) % 30u; float at = frac(n);
              float beam = pow(smoothstep(0.42, 0.02, abs(at - 0.5)), 1.5) * (0.35 + 0.65 * Random((int)ray));
              c += lerp(Dark, Gold, 0.4) * exp(-(r - 1) * 1.7) * (0.04 + 0.08 * _Streak + 0.03 * _Power);
              c += Gold * beam * exp(-(r - 1) * 0.75) * smoothstep(1.0, 1.12, r) * (0.06 * _Streak * _Streak + 0.42 * _Power); thin += Pale * beam * exp(-(r - 1) * 2.2) * smoothstep(1.0, 1.06, r) * 0.30 * _Power;
          }

          return c;
      }

      // The same room as the gold mirrors it: only its lights, and all of them soft.
      float3 Mirrored(float3 o, float3 d)
      {
          float glory = Shameless(), s = (FAR - o.z) / max(d.z, 1e-3); float2 q = ((o + d * s).xy - float2(0, High())) / SIZE; float r = length(q), turn = atan2(q.y, q.x);
          float3 c = Dark * 0.02;
          c += Gold * smoothstep(1.06, 0.92, r)  * (0.12 + 0.9 * smoothstep(0.1, 0.7, r) * (pow(abs(cos(turn - 0.95)), 10) + 0.5 * pow(abs(cos(turn + 0.35)), 20))) * (0.35 + 0.25 * _Streak + 0.25 * _Power);
          c += lerp(Dark, Gold, 0.5) * exp(-max(r - 1, 0) * 2.0) * step(1, r) * (0.10 + 0.10 * glory);
          float side = d.x < 0 ? -1 : 1, wall = (WALL - side * o.x) / max(abs(d.x), 1e-3); float3 p = o + d * wall;
          if (p.y < ROOF && p.z < FAR + 9) c += Gold * (0.06 + 0.7 * pow(Noise(float2((p.z + GONE) * 0.35, side * 9 + p.y * 0.2)), 3) * (0.25 + glory));
          float roof = (ROOF - o.y) / max(d.y, 1e-3); p = o + d * roof;
          if (abs(p.x) < WALL && p.z < FAR + 9) { float x = abs(frac(p.x / 2.1 + 0.5) - 0.5) * 2.1; c += Pale * exp(-x * x * 16) * (0.35 + 0.3 * _Pulse) * (0.5 + 0.5 * cos((p.z + GONE) * 1.16)); }
          return c;
      }

      // A coin that turns over in the air: how much of it is here, and how it shines.
      float2 Coin(float2 q, float size, float over, float lean, float fine)
      {
          if (dot(q, q) > size * size * 1.3) return 0;
          q = Turned(q, lean); float flat0 = cos(over), y = q.y / max(abs(flat0), 0.12);
          float r = length(float2(q.x, y)) / size;
          float star = FivePoints(float2(q.x, y) / size, 0.66), shine = 0.42 + 0.60 * pow(abs(cos(over + 0.9)), 5) - 0.16 * smoothstep(0.08, 0.0, star) + 0.15 * smoothstep(0.12, 0.04, abs(r - 0.92)) + 0.25 * saturate(0.6 - abs(q.x / size + 0.4 - y / size));
          return float2(Cover((r - 1) * size * max(abs(flat0), 0.12), fine), shine);
      }

      float Star(float2 p, float size) { p = abs(p) / size; return exp(-p.x * 9 - p.y * 1.6) + exp(-p.y * 9 - p.x * 1.6); }

      float4 Vault(OnLane i) : SV_Target
      {
          Look l = LookInto(i, 0.275); float3 d = l.to; float fine = l.fine;
          float glory = Shameless();
          float sea = d.y < 0 ? SEA / d.y : 1e6; float2 g = d.xz * sea;
          float3 c, thin; float t = 60;
          if (sea < FAR + 9 && abs(g.x) < WALL)
          {
              t = sea; float3 p = d * sea; float z = p.z + GONE * 1.6;
              // coins have gathered along the walls
              float shore = WALL - (0.7 + 2.0 * glory) * (0.55 + 0.9 * Noise(float2(z * 0.35, p.x > 0 ? 4 : 9))), heap = abs(p.x) - shore;
              // the gold is thick, so its waves are slow and round
              float2 w = float2(p.x * 0.42 + 0.10 * _Clock, z * 0.26); float beat = 0.55 + 0.45 * _Pulse;
              w += float2(0.52, 0.6) * float2(sin(w.y * 1.3 + _Clock * 0.30), sin(w.x * 1.1 - _Clock * 0.24)); w.x += 0.16 * sin(w.y * 2.3 - _Clock * 0.34);
              float2 slope = float2(cos(w.x * 1.7 + 0.6 * w.y), cos(w.y * 1.9 - 0.4 * w.x)) * 0.36 * beat;
              for (int k = 0; k < (_Simple > 0 ? 2 : 8); k++)
              {
                  float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.5) continue;
                  float2 q = p.xz - float2(_Hits[k].x * 1.15, 22); float r = length(q), off = r - age * 6;
                  slope += q / max(r, 0.3) * cos(off * 3.2) * exp(-off * off * 1.2) * exp(-age * 2.2) * 0.7;
              }

              slope *= exp(-t * 0.018);
              float3 r = normalize(float3(d.x + slope.x * 0.30, max(-d.y + 0.34 * slope.y, 0.01), d.z));
              c = Mirrored(p, r) * (0.22 + 0.25 * (1 - r.y)) + Dark * 0.05;
              // broad waves of dark gold: each rises slowly to a thin bright crest, and falls into the shade behind it
              float run = w.x * 3.0 + 0.7 * sin(w.y * 0.9) + 0.35 * w.y, wave = frac(run / (2 * PI)), rise = wave * smoothstep(1.0, 0.93, wave), soft = max(fwidth(run) / (2 * PI), 1e-4);
              if (soft > 0.4) soft = 0.02; // where one wave ends and the next begins
              float shown = (0.45 + 0.55 * Noise(float2(w.x * 1.6, w.y * 1.2 - _Clock * 0.2))) * (0.6 + 0.4 * glory + 0.15 * _Pulse) * exp(-max(t - 26, 0) * 0.03);
              float crest = exp(-pow((wave - 0.935) / (0.007 + soft), 2)); c += Gold * (0.24 * rise * rise * rise + 0.45 * crest) * shown;
              thin = float3(1, 0.66, 0.14) * (0.85 * crest * shown + 0.45 * pow(saturate(slope.y * 1.6 + slope.x * 0.4), 12)) * (0.35 + 0.3 * glory) * exp(-max(t - 22, 0) * 0.04);
              c += float3(1, 0.20, 0.01) * pow(saturate(-slope.y * 1.3), 3) * (0.03 + 0.06 * glory); // it is still hot below
              if (heap > 0)
              {
                  float3 pile = 0; float tops = 0;
                  for (int n = 0; n < 2; n++)
                  {
                      float2 m = float2(p.x * 3.1, z * 1.75) + n * 0.5; int2 id = (int2)floor(m); float2 r2 = Random2(id + n * 50), in0 = (frac(m) - 0.35 - 0.3 * r2); float lies = length(in0 * float2(1, 0.8 + 0.8 * r2.x)) - 0.42;
                      float face = 0.05 + 0.32 * pow(Random(id + 90 + n * 7), 5) + 0.05 * smoothstep(0.05, 0.0, abs(lies + 0.10));
                      if (lies < 0) { pile = Gold * face * smoothstep(0, -0.08, lies) + Gold * 0.02; tops = Random(id + 61 + n); }
                  }

                  float edge = smoothstep(0, 0.25, heap); c = lerp(c, pile * (0.5 + 0.8 * glory) * exp(-t * 0.012) * (0.6 + 0.5 * saturate(heap)), edge); thin *= 1 - edge;
              }
          }
          else c = Room(0, d, fine, false, thin);

          // stones that sparkle among the coins and on the record
          for (int e = 0; e < (_Simple > 0 ? 3 : 7); e++)
          {
              float beat = _Clock * 0.55 + e / 7.0, live = frac(beat); int n = (int)floor(beat) * 7 + e; float2 r = Random2(int2(n, 5)); float side = e & 1 ? 1 : -1;
              float3 at = e < 5 ? float3(side * (WALL - 0.4 - 1.6 * r.x * glory), SEA + 0.1, 24 + 20 * r.y - live * 2) : float3(SIZE * 0.97 * sin(r.x * 6.3), High() + SIZE * 0.97 * cos(r.x * 6.3), FAR); if (at.y < SEA) continue;
              float2 q = (d * (at.z / d.z) - at).xy / at.z * 26; thin += Pale * Star(q, 0.42) * sin(live * PI) * (0.25 + 0.75 * glory) * (e < 5 ? 1 : 0.7);
          }

          // coins fly up where a note was hit, and fall to the sides
          for (int h = 0; h < 8; h++)
          {
              float age = _Hits[h].y; if (_Hits[h].w == 0 || age > 1.5) continue;
              for (int n = 0; n < (_Simple > 0 ? 2 : 5); n++)
              {
                  float2 r = Random2(int2(h * 9 + n, (int)_Hits[h].x + 20)); float away = (_Hits[h].x > 0.5 || (abs(_Hits[h].x) < 0.6 && (n & 1)) ? 1 : -1);
                  float3 at = float3(_Hits[h].x * 1.15 + away * (0.4 + 2.6 * r.x) * age, SEA + (4.6 + 3.2 * r.y) * age - 5.2 * age * age, 22 - 2.5 * r.x * age + n * 0.5);
                  if (at.y < SEA) continue;
                  float2 q = (d * (at.z / d.z) - at).xy; float aside = smoothstep(2.0, 2.6, abs(at.x) * l.start * d.z / at.z); float2 coin = Coin(q, lerp(0.12, 0.21, aside), age * (7 + 5 * r.y) + r.x * 6, r.x * 3 + age * 2, at.z * fine);
                  c = lerp(c, lerp(Dark, Gold, coin.y) * float3(1, 1.1, 1) * coin.y * lerp(0.6, 0.95, aside), coin.x); thin = lerp(thin, Pale * pow(coin.y, 4) * 0.35 * aside, coin.x);
              }
          }

          // it rains money
          if (_Power > 0)
          {
              for (int n = 0; n < (_Simple > 0 ? 2 : 4); n++)
              {
                  float far = 17 + 6.5 * n; float2 q = d.xy * (far / d.z), cell = float2(q.x / 1.7 + 0.3 * n, (q.y + _Clock * (6.5 + n)) / 2.1); int2 id = (int2)floor(cell); float2 r = Random2(id + n * 31);
                  if (r.x > 0.42 || sea < far) continue;
                  float2 in0 = (frac(cell) - 0.3 - 0.4 * r.yx) * float2(1.7, 2.1); float aside = smoothstep(2.0, 2.6, abs(q.x - in0.x) * l.start * d.z / far); // small where the notes are
                  float2 coin = Coin(in0, lerp(0.10, 0.27, aside), _Clock * (5 + 6 * r.y) + r.x * 20, r.y * 6 + _Clock, far * fine);
                  float come = smoothstep(0.2, 1.2, _Since); c = lerp(c, lerp(Dark, Gold, coin.y) * float3(1, 1.1, 1) * coin.y * lerp(0.6, 0.95, aside), coin.x * come); thin = lerp(thin, Pale * pow(coin.y, 4) * 0.5 * aside, coin.x * come);
              }
          }

          // gold is nearly black in the shade, red where it begins to shine and yellow in the light: without this it is only brown
          float v = max(c.r, max(c.g, c.b)); v = v * v * lerp(5.2, 2.7, _Power); v = v / (1 + 0.5 * v);
          c = v * lerp(float3(1, 0.26, 0.012), float3(1, 0.53, 0.050), smoothstep(0.0, 0.20, v));
          c *= 1 + 0.9 * _Power * exp(-abs(i.place.z + 3 - _Since * 22) * 0.35);
          // cooler and darker behind the yellow and the orange notes
          float like = max(exp(-pow(i.place.x * 2.0, 2)), exp(-pow((i.place.x - 2) * 2.0, 2))) * (1 - _Power); c = lerp(c, Light(c) * float3(0.95, 1, 1.05), 0.22 * like) * (1 - 0.17 * like); thin *= 1 - 0.25 * like;
          c = UnderNotes(c, i.place.x) + thin * (0.6 + 0.5 * smoothstep(1.6, 2.4, abs(i.place.x)));
          // the edge: black stone with a line of gold, and small lamps in it
          float x = abs(i.place.x), edge = smoothstep(2.30, 2.34, x), run = (i.place.z + _Scroll) * 1.25;
          float lamp = length(float2(frac(run) - 0.5, (x - 2.425) * 5.5)), lit = 0.35 + 0.65 * step(0.5, frac(floor(run) * 0.25 - floor(_Pulses * 2) * 0.25));
          float3 rail = Dark * 0.06 + Gold * 0.35 * smoothstep(0.018, 0.0, abs(x - 2.345)) + Pale * smoothstep(0.30, 0.12, lamp) * (0.12 + 0.25 * _Streak + 0.35 * _Power) * lerp(lit, 0.7, _Calm);
          c = lerp(c, rail, edge);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
