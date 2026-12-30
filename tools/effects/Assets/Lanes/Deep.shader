// The deep sea under glass. Something enormous swims under the notes, dark against the light of the water. In Stage Power it opens an eye.
Shader "StageHero/Lanes/Deep" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Sea
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"

      static const float3 Glow = float3(0.05, 0.85, 1.0);
      #define DRIFT (_Scroll * 0.2)

      // The animal looks towards +z, 0 is its middle, and it is about 17 long. Each time that it comes it takes another way.
      #define SIZE 1.02
      #define PASSAGE (_Clock * 0.055 + 0.70)
      // At the end of its way it dives into the dark: 1 when nothing is seen of it any more, before the next one comes.
      float Dived() { return smoothstep(0.86, 0.99, frac(PASSAGE)); }
      float3 WhalePlace()
      {
          float far = frac(PASSAGE) * 2 - 1; far = lerp(far * far * far, far, 0.35); // it slows down under the notes, to listen
          float way = Random((int)floor(PASSAGE) + 5) - 0.5;
          return float3(way * 1.8 + 0.6 * sin(_Clock * 0.16), -6.2 + 0.5 * sin(_Clock * 0.21) - 5 * Dived(), 8 + far * 21);
      }
      float Bend(float z) { float tail = saturate((4 - z) / 13); return 1.3 * tail * tail * sin(_Clock * 1.5 + z * 0.25); }

      static float thin = 0; // 1 on the fins and the tail of the place that Whale was asked for last
      float Whale(float3 p)
      {
          p.y -= Bend(p.z);
          p.x = abs(p.x);
          float u = saturate((p.z + 8.5) / 17);
          float wide = 1.75 * smoothstep(-0.05, 0.62, u) * sqrt(max(1 - pow(saturate((u - 0.62) / 0.38), 2.6), 0)) + 0.1;
          float3 q = p; q.z = p.z - clamp(p.z, -8.4, 8.4);
          float body = (length(float3(q.x, q.y * (q.y > 0 ? 1.25 : 1.05), q.z)) - wide) * 0.75;

          // long fins, that row slowly
          float3 f = p - float3(1.35, -0.35, 3.1);
          f.xy = Turned(f.xy, 0.25 + 0.28 * sin(_Clock * 0.75 - 1));
          f.xz = Turned(f.xz, 0.62);
          float along = saturate(f.x / 4.6);
          float fin = length(float3(max(abs(f.x - 2.3) - 2.3, 0), f.y * 2.6, max(abs(f.z + along * along * 0.5) - 0.62 * (1 - 0.7 * along), 0))) - 0.13;

          float3 t = p - float3(0, 0, -8.6);
          t.z += t.x * t.x * 0.17 - 0.5;
          thin = saturate((min(fin, 0.6) < body ? 1 : 0) + smoothstep(-6.6, -8.0, p.z));
          float tail = length(float3(max(t.x - 2.3, 0), t.y * 2.2, max(abs(t.z) - 0.75 * saturate(1.15 - t.x / 2.6), 0))) - 0.1;
          return Join(Join(body, fin * 0.42, 0.35), tail * 0.48, 0.35); // they are flat, so they are nearer than they seem
      }

      // Its lights: a line down the spine, and rows of spots that light up one after the other from the tail to the head.
      // "from" is where on the animal the frets are, and "song" what comes from there.
      float WhaleLights(float3 p, float call, float from)
      {
          float song = 0;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 0.8 || age < 0) continue;
              float off = abs(p.z - from) - (age / 0.4) * (8.5 + abs(from)); // it reaches the head and the tail after 0.4 seconds
              song += exp(-off * off * 0.30) * smoothstep(0.8, 0.35, age) + 0.25 * exp(-age * 6);
          }

          call += 1.9 * min(song, 1.3);
          float along = p.z * 1.9, wave = exp(-6 * frac(_Clock * 0.33 - p.z * 0.045));
          float side = atan2(abs(p.x), p.y + 0.2);
          float row = side * 3.1 + 0.35 * sin(p.z * 0.9);
          float2 cell = float2(floor(along), floor(row)), at = float2(frac(along), frac(row)) - 0.5;
          float big = 0.1 + 0.2 * Random((int2)cell + 40), far = length(at * float2(1, 0.9));
          float spot = (smoothstep(big, big * 0.5, far) + 0.1 * exp(-far * far * 14)) * smoothstep(0.3, 1, Random((int2)cell));
          float spine = exp(-p.x * p.x * 300) * smoothstep(7.5, 6, p.z) * smoothstep(-8.5, -6, p.z) * (0.45 + 0.55 * sin(p.z * 7));
          return (spot * step(side, 1.9) + max(spine, 0) * 0.8) * (0.13 + 0.75 * wave + call);
      }

      // A light of its own with a bell and threads, drawn flat and turned to the player.
      float3 Jelly(float3 o, float3 d, int number, float drift, inout float veil)
      {
          float cell = floor(drift / 9) + number;
          float3 r = float3(Random((int)cell), Random((int)cell + 91), Random((int)cell + 57));
          float side = frac(cell * 0.5) < 0.25 ? -1 : 1;
          float beat = r.x * 6.28 + _Clock * 1.7, squeeze = 0.5 + 0.5 * sin(beat);
          float3 at = float3(side * lerp(1.5, 2.9, r.x), -lerp(1.3, 3.2, r.y) + 0.25 * sin(beat - 0.9), cell * 9 + r.z * 5 - drift - 4);
          float t = dot(at - o, d);
          if (t < 0) return 0;
          float3 q = o + d * t - at;
          float2 p = float2(q.x, q.y * 1.15 + q.z * 0.45) / lerp(0.55, 0.95, r.z);
          if (dot(p, p) > 6) return 0;
          float wide = lerp(1, 0.78, squeeze);
          float2 b = float2(p.x / wide, p.y * wide);
          float bell = length(b * float2(1, 1.25)), dome = smoothstep(1, 0.93, bell) * smoothstep(-0.12 - 0.07 * cos(b.x * 13), -0.02, b.y);
          float rim = dome * (0.18 + 0.9 * pow(saturate(bell), 5) + 0.5 * exp(-abs(b.y - 0.02) * 16));
          float ribs = dome * 0.25 * pow(abs(cos(b.x * 7 / max(sqrt(1.05 - b.y * b.y * 1.4), 0.2))), 6);
          float heart = exp(-dot(b - float2(0, 0.3), b - float2(0, 0.3)) * 14);
          float threads = 0, under = saturate(-p.y);
          for (int i = 0; i < 4; i++)
          {
              float x = (i - 1.5) * 0.42 * wide + 0.16 * sin(p.y * 3.2 + _Clock * 2.1 + i * 1.7) * under;
              threads += exp(-abs(p.x - x) * 26) * step(p.y, 0) * smoothstep(-2.1 + 0.3 * i, -0.1, p.y);
          }

          float near = exp(-t * 0.13);
          veil *= 1 - 0.5 * dome * near;
          float3 color = lerp(float3(1, 0.12, 0.62), float3(0.45, 0.2, 1), r.y);
          return near * (color * (rim + ribs + threads * 0.35 + 0.06 * exp(-dot(p, p) * 1.2)) + float3(1, 0.6, 0.75) * heart * 0.6) * (0.55 + 0.35 * _Pulse + 0.5 * _Streak);
      }

      // In Stage Power it is right under the player, and looks at them: one eye, as wide as the lane. "p" is a place on its side.
      float3 Eye(float2 p, float open, float2 look)
      {
          float fold = Noise(float2(p.x * 2.2, p.y * 3.1)) * 0.10;
          float lid = 1 - p.x * p.x / 5.3, slit = abs(p.y) - (0.95 * open * lid + fold * 0.3 - 0.06);
          float3 skin = float3(0.0015, 0.007, 0.010) * (0.4 + 1.4 * Clouds(p * 2.1 + 5, 3));
          float rings = sin((slit + fold * 2) * 13) * 0.5 + 0.5; // wrinkles around it
          skin += float3(0.01, 0.11, 0.15) * pow(rings, 6) * exp(-max(slit, 0) * 1.5) * 0.6 * saturate(lid + 0.4);
          skin += Glow * exp(-abs(slit) * 22) * 0.55 * saturate(lid * 3);
          if (slit > 0 || lid < 0) return skin;

          float2 q = p - look; float far = length(q), turn = atan2(q.y, q.x);
          float fibres = 0.45 + 0.55 * Noise(float2(turn * 9, far * 2.2)) * (0.6 + 0.4 * sin(turn * 46 + 3 * Noise(q * 4)));
          float iris = smoothstep(0.86, 0.80, far), pupil = smoothstep(0.30, 0.34, length(q * float2(1.55, 0.95)));
          float3 c = float3(0.004, 0.016, 0.022);
          c = lerp(c, lerp(float3(0.25, 0.95, 0.75), float3(0.0, 0.16, 0.42), smoothstep(0.32, 0.82, far)) * fibres * 0.62, iris) * lerp(0.02, 1, max(pupil, 1 - iris));
          c += float3(0.5, 0.9, 1) * smoothstep(0.17, 0.10, length(p - look * 0.6 - float2(-0.34, 0.30))) * 0.8;
          return c * smoothstep(0, -0.22, slit);
      }

      float Snow(float2 at, float size)
      {
          float fine = max(fwidth(at.x), fwidth(at.y) * 0.5);
          size = max(size, fine * 1.1);
          int2 cell = (int2)floor(at);
          float2 r = Random2(cell);
          return pow(smoothstep(size, 0, length(frac(at) - 0.15 - 0.7 * r)), 1.7) * (0.2 + 0.8 * Random(cell + 7)) * saturate(0.45 - fine) * 2.2 * step(0.5, Random(cell + 19));
      }

      float4 Sea(OnLane i) : SV_Target
      {
          float3 o = float3(i.place.x, 0, i.place.z), d = normalize(i.place - i.eye);

          // the skin of the water, with rings from the notes
          float2 w = float2(o.x, o.z + _Scroll);
          float2 slope = 0.022 * float2(cos(w.x * 2.1 + w.y * 0.7 + _Clock) + 0.6 * cos(w.x * 4.3 - w.y * 1.9 + _Clock * 1.7), cos(w.y * 1.3 + w.x * 0.6 - _Clock * 0.8) + 0.6 * cos(w.y * 2.9 - w.x * 2.2 + _Clock * 1.4));
          float3 rings = 0; float called = 0;
          for (int k = 0; k < 8; k++)
          {
              float age = _Hits[k].y; if (_Hits[k].w == 0 || age > 1.4) continue;
              float2 from = o.xz - float2(_Hits[k].x, 0);
              float far = length(from), front = far - age * 7 + 0.35 * (Noise(from * 1.7 + 4 * age) - 0.5);
              float ring = exp(-front * front * 5) * exp(-age * 5) * step(0, age);
              slope += from / max(far, 0.1) * ring * 0.55 * cos(front * 6);
              rings += FretColor(_Hits[k].z) * exp(-front * front * 3) * 0.055 * smoothstep(3.0, 1.0, far) * exp(-age * 5) * smoothstep(0.7, 2.2, o.z); // not over the frets
              called += exp(-age * 4);
          }

          called = min(called, 1.4);
          slope *= lerp(0.35, 0.8, smoothstep(1, 9, o.z)); // the animal is near here, and would be torn apart
          float3 r = refract(d, normalize(float3(-slope.x, 1, -slope.y)), 1 / 1.13);

          // the water itself, and light that falls into it
          float3 deep = lerp(float3(0.0, 0.006, 0.016), float3(0.0008, 0.021, 0.034), exp(-o.x * o.x * 0.24) * smoothstep(24, 3, o.z));
          float shafts = 0;
          for (int s = 0; s < (_Simple > 0 ? 1 : 4); s++)
          {
              float3 q = o + r * (0.8 + s * 1.7);
              float2 above = float2(q.x + q.y * 0.55, q.z + DRIFT + q.y * 0.3);
              float n = Noise(float2(above.x * 1.15 + 0.35 * _Clock, above.y * 0.33 - 0.12 * _Clock));
              shafts += pow(saturate(n * 1.25 - 0.2), 4) * exp(q.y * 0.22);
          }

          // three slanted beams of daylight, that sway with the waves
          float beams = 0;
          for (int b = 0; b < 3; b++)
          {
              float place = -2.6 + b * 2.3 + 0.35 * sin(_Clock * 0.23 + b * 2.1), wide = 0.40 + 0.10 * sin(b * 5.0);
              for (int c = 0; c < (_Simple > 0 ? 1 : 2); c++)
              {
                  float3 q = o + r * (0.5 + c * 0.9);
                  float off = (q.x - q.y * 0.62 - 0.09 * (q.z - 8) - place) / (wide * (1 - 0.18 * q.y));
                  beams += exp(-off * off) * exp(q.y * 0.35) * (_Simple > 0 ? 1.6 : 0.95) * (0.75 + 0.25 * sin(_Clock * 0.6 + b * 1.7));
              }
          }

          deep += float3(0.016, 0.105, 0.115) * beams * beams * 0.95 * smoothstep(26, 12, o.z);
          deep += float3(0.004, 0.08, 0.11) * shafts * (0.3 + 0.2 * _Pulse + 0.2 * _Streak);

          // In Stage Power a wave of light runs through everything that lives in the water.
          float wake = _Power * (0.3 + 1.6 * exp(-abs(o.z + 3 - _Since * 22) * 0.35) + 0.5 * _Pulse);
          deep += float3(0.0, 0.05, 0.13) * wake * (0.3 + 1.4 * Noise(float3((o + r * 3).xz * float2(0.7, 0.3) + float2(0, DRIFT), _Clock * 0.8)));

          // its eye opens, looks at the notes and closes again. Where it covers the animal, nobody has to look for that
          float when = fmod(_Since, 7.5); // and later it looks again. Calm starts at 60, which is 0 here too
          float open = _Power * smoothstep(0.30, 0.75, when) * smoothstep(4.6, 4.1, when) * (1 - 0.96 * exp(-pow((when - 2.9) * 11, 2)));
          float2 look = float2(0, 0), p0 = (o + r * (2.2 / max(-r.y, 0.05))).xz; float sum = 0.4;
          p0 = float2(p0.x * 0.80, (p0.y - 8.5) * 0.30);
          for (int h = 0; h < 8; h++) { float w = _Hits[h].w * exp(-_Hits[h].y * 5); look.x += _Hits[h].x * w; sum += w; }
          float there = saturate(open * 1.6) * smoothstep(2.0, 1.45, abs(p0.y));

          // the animal
          float3 color = deep; float veil = 1;
          float3 to = (o - WhalePlace()) / SIZE;
          float t0 = (2.4 - to.y) / min(r.y, -0.01), t1 = (-2.6 - to.y) / min(r.y, -0.01);
          float t = max(t0, 0), hit = -1;
          int steps = _Simple > 0 ? 18 : 52;
          if (there > 0.99 || to.z + r.z * t > 10 || to.z + r.z * t1 < -11.5) t = t1; // it is not in this line of sight
          for (int n = 0; n < steps && t < t1; n++)
          {
              float near = Whale(to + r * t);
              if (near < 0.012 + t * 0.001) { hit = t; break; }
              t += near; if (abs(to.x + r.x * t) > 7) break;
          }

          if (hit > 0)
          {
              float3 p = to + r * hit; float2 e = float2(0.05, -0.05);
              float3 normal = normalize(e.xyy * Whale(p + e.xyy) + e.yyx * Whale(p + e.yyx) + e.yxy * Whale(p + e.yxy) + e.xxx * Whale(p + e.xxx));
              Whale(p); float thinner = thin;
              float3 skin = p; skin.y -= Bend(p.z);
              float2 net = p.xz * 0.9 + 0.25 * _Clock;
              float web = _Simple > 0 ? 0 : pow(1 - abs(2 * Noise(net + 0.6 * Noise(net * 1.7)) - 1), 7);
              float up = saturate(normal.y), edge = pow(saturate(1.02 + dot(normal, r)), lerp(7, 16, thinner)) * lerp(1, 0.30, thinner);
              float marks = _Simple > 0 ? 0.45 : Clouds(p.xz * 1.6, 3);
              float3 body = float3(0.002, 0.011, 0.018) * (0.05 + 0.5 * marks) * pow(up, 3) + float3(0.02, 0.32, 0.42) * pow(up, 5) * web * 0.03 + float3(0.05, 0.62, 0.85) * edge * (0.55 + 0.5 * _Streak + wake);
              float power = WhaleLights(skin, 0.3 * _Streak * (0.5 + 0.5 * _Pulse) + 2.2 * wake, clamp(-WhalePlace().z / SIZE, -8, 8));
              body += lerp(Glow, float3(0.45, 1, 1), 0.6 * _Power) * power * 0.6;
              float3 eye = float3(abs(skin.x) - 1.35, skin.y - 0.25, skin.z - 5.6);
              body += float3(0.7, 1, 0.9) * (exp(-dot(eye, eye) * 34) * 1.6 + exp(-dot(eye, eye) * 5) * 0.12);
              color = lerp(deep, body, exp(-max(hit * SIZE - 8, 0) * 0.012) * (1 - Dived()));
          }

          if (there > 0) color = lerp(color, Eye(p0, open, float2(look.x / sum * 0.32, -0.10)), there);

          // what floats above it
          for (int j = 0; j < (_Simple > 0 ? 1 : 4); j++) color += 0.55 * (1 - open) * Jelly(o, r, j, DRIFT + 3, veil);
          float floating = 0, alive = 0;
          for (int m = 0; m < (_Simple > 0 ? 1 : 3); m++)
          {
              float down = 0.35 + m * 1.1;
              float2 q = (o + r * (down / max(-r.y, 0.05))).xz;
              q = q * (2.6 - 0.45 * m) + float2(m * 7.3 + 0.2 * sin(_Clock * 0.6 + m), DRIFT * (2.6 - 0.45 * m) * (1.6 - 0.2 * m));
              float dot = Snow(q, 0.11);
              floating += dot * (0.5 - 0.12 * m);
              alive += dot * step(0.55, Random((int2)floor(q) + 3));
          }

          color += float3(0.16, 0.42, 0.5) * floating * 0.14 + 0.45 * Glow * alive * (0.15 + 0.6 * called * exp(-abs(o.z) * 0.12) + 0.8 * _Streak * (0.4 + 0.6 * _Pulse) + 2 * wake);

          color = UnderNotes(color, o.x);
          // the glass: a thin shine of the skin, and light along the edges
          float shine = pow(saturate(0.3 + 5 * (slope.x * 0.6 + slope.y)), 9) * 0.05;
          color += float3(0.35, 0.8, 0.85) * shine + rings;
          float edge = smoothstep(2.28, 2.51, abs(o.x));
          color = lerp(color, float3(0.004, 0.02, 0.026), edge * 0.8) + Glow * smoothstep(2.4, 2.47, abs(o.x)) * smoothstep(2.51, 2.48, abs(o.x)) * (0.1 + 0.25 * _Pulse * (0.4 + _Streak) + 0.6 * wake);
          return float4(color, 1);
      }
      ENDHLSL }
  }
}
