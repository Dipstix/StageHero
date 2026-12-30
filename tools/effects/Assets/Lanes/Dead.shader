// A dead channel. Behind the glass it is snowing, and in the snow there is a crowd with its back to us. The longer the streak, the more of them
// turn around, and the nearer comes the face behind them. Its eyes follow every note. In Stage Power it is right behind the glass.
Shader "StageHero/Lanes/Dead" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Dead
      #pragma target 4.5
      #include "../Shared/World.hlsl"

      #define GROUND -8.9
      #define GONE (_Scroll * 0.12)
      static const float2 Room = float2(2.75, 4.6); // that each of them has

      // How many of them look at us.
      float Turning(int2 id) { float r = Random(id + 5); return smoothstep(r * 0.9 + 0.03, r * 0.9 + 0.12, _Streak * 1.05 + _Power); }

      float Someone(float3 p, int2 id, float size)
      {
          p /= size;
          float body = length(float2(p.x * lerp(0.66, 0.80, saturate((5.0 - p.y) * 0.3)), p.z)) - 0.60 * sqrt(saturate((5.55 - p.y) * 1.3)) - 0.02;
          body = max(body, p.y - 5.55);
          float neck = max(length(p.xz) - 0.20, abs(p.y - 5.7) - 0.4);
          float3 h = p - float3(0, 6.25, 0); h.y *= 0.80;
          return Join(Join(body * 0.8, neck, 0.25), length(h) - 0.43, 0.12) * size;
      }

      // Everybody in the crowd. "turned" is how the head of the one who was hit is turned.
      float Crowd(float3 p, out int2 id, out float3 at, out float size)
      {
          float2 q = float2(p.x, p.z + GONE) / Room;
          q.x += 0.5 * (((int)floor(q.y)) & 1) + 0.5;
          id = (int2)floor(q);
          float2 r = Random2(id * 3 + 1), in0 = frac(q) - 0.5;
          size = 0.74 + 0.20 * Random(id + 9);
          at = float3(in0.x * Room.x - (r.x - 0.5) * 0.9, p.y - GROUND, in0.y * Room.y - (r.y - 0.5) * 2.2);
          float stands = p.z - at.z; at.y += _Power * 14 * smoothstep(38, 26, stands); // room for the one who comes
          at.y += 9 * smoothstep(16, 12.5, stands); // nobody may reach through the glass
          at.x += 0.05 * at.y * sin(_Clock * 0.5 + r.x * 40) * 0.5;
          float2 rest = (0.5 - abs(in0)) * Room;
          return min(Someone(at, id, size), min(rest.x, rest.y) + 0.25);
      }

      // Where the face is, and how large.
      float3 FacePlace(out float size)
      {
          float near = smoothstep(0, 1.1, _Since) * _Power;
          float far = lerp(lerp(120, 29, pow(_Streak, 0.6)), 17.6, near);
          size = lerp(3.0, 1.90, near); // so that there is room for a hand on both sides
          return float3(0.25 * sin(_Clock * 0.37), lerp(-0.9, -1.00, near) + 0.12 * sin(_Clock * 0.53), far);
      }

      float Mouth() { return _Power * (0.35 + 0.65 * _Pulse) + 0.12 * _Streak; }

      float Face(float3 p)
      {
          float3 q = p; q.x = abs(q.x);
          float skull = (length(q / float3(0.80, 1.02, 0.88)) - 1) * 0.80;
          float3 j = q - float3(0, -0.50 - 0.10 * Mouth(), -0.12);
          float d = Join(skull, (length(j / float3(0.52, 0.62, 0.66)) - 1) * 0.52, 0.22);
          d = Join(d, length(q - float3(0.44, -0.22, -0.58)) - 0.17, 0.22); // cheeks
          d = Join(d, Line(q, float3(0, 0.36, -0.86), float3(0.46, 0.33, -0.66)) - 0.07, 0.14); // brow
          d = Join(d, Line(q, float3(0, 0.12, -0.84), float3(0, -0.20, -1.03)) - 0.075, 0.12); // nose
          d = Join(d, length(q - float3(0.08, -0.22, -0.92)) - 0.065, 0.08);
          d = -Join(-d, length(q - float3(0.31, 0.12, -0.90)) - 0.21, 0.12); // eye sockets
          float open = 0.035 + 0.26 * Mouth();
          d = Join(d, length((q - float3(0, -0.58, -0.80)) / float3(0.30, 0.10 + open, 0.16)) * 0.12 - 0.12, 0.08); // lips
          return -Join(-d, (length((q - float3(0, -0.58, -0.86)) / float3(0.23 - 0.05 * Mouth(), open, 0.32)) - 1) * min(open, 0.2), 0.05);
      }

      // Snow: grains that are as long as a line of the screen is high, and change all the time.
      float Grain(float2 at, float fine, float time)
      {
          float size = exp2(floor(log2(max(fine * 2.6, 0.002))));
          return Random(int3((int2)floor(at / float2(size * 2.2, size * 2.2)), (int)time));
      }

      float4 Dead(OnLane i) : SV_Target
      {
          Look l = LookInto(i, 0.215);
          float2 lane = float2(i.place.x, i.place.z);
          float fine = fwidth(i.place.x);

          // the picture slips sideways, in bands, most of all when a note is hit
          float shake = 0;
          for (int k = 0; k < 8; k++) if (_Hits[k].w > 0) shake += exp(-_Hits[k].y * 9);
          float band = floor(lane.y * 1.7 + _Clock * 2), torn = Random(int2((int)band, (int)Jump(14)));
          float tears = step(0.965, Random(int2((int)band + 70, (int)Jump(5)))) * 0.5 + min(shake, 1) * step(0.8, Random((int)band + 9)) * 0.35;
          if (_Power > 0.02) // no tears in the face when it comes, and later one every four beats
          {
              float bar = _Pulses * 0.25, at0 = 4 + 9 * Random((int)floor(bar) + 3);
              tears = 0.7 * step(1.5, _Since) * step(frac(bar), 0.055) * step(abs(lane.y - at0 - 6 * frac(bar)), 0.28);
          }

          float slip = (torn > 0.5 ? 0.5 : -0.5) * lerp(abs(torn * 2 - 1), 1, _Power) * tears * (1 - _Calm);
          l.to.x += slip * 0.06;

          float faceSize; float3 facePlace = FacePlace(faceSize);
          float look = 0, sum = 0.3; // where the last notes were
          for (int m = 0; m < 8; m++) if (_Hits[m].w > 0) { float w = exp(-_Hits[m].y * 5); look += _Hits[m].x * w; sum += w; }
          look /= sum;

          // through the crowd
          float t = l.start, stop = min(130, GROUND / min(l.to.y, -0.01)), hit = 0; int2 id = 0; float3 at = 0; float size = 1; float close = 9;
          // first to the face, but only where it can be
          float3 toFace = -facePlace / faceSize; float along = -dot(toFace, l.to), off = dot(toFace, toFace) - along * along;
          if (off < 1.35 * 1.35)
          {
              float half0 = sqrt(1.35 * 1.35 - off), s = along - half0;
              for (int f = 0; f < (_Simple > 0 ? 22 : 30) && s < along + half0; f++)
              {
                  float near = Face(toFace + l.to * s);
                  if (near < 0.004) { hit = 2; stop = min(stop, s * faceSize); break; }
                  s += near * 0.95;
              }
          }

          // then through the crowd, that begins below the tallest of them, and in Stage Power behind the one who comes
          if (l.to.y < 0 && (hit == 0 || _Power < 0.99))
          {
              t = max(t, max((GROUND + 6.7) / l.to.y, _Power < 0.99 ? 0 : 25 / l.to.z)); int steps = _Simple > 0 ? 40 : 56; float enough = _Simple > 0 ? 0.004 : 0.0014, near = 9; bool found = false;
              for (int n = 0; n < steps && t < stop; n++)
              {
                  near = Crowd(l.to * t, id, at, size);
                  if (near < t * enough) { found = true; break; }
                  t += near;
              }

              if (found || (t < stop && near < lerp(0.35, 0.02, _Power))) hit = 1; else t = stop; // out of steps close to somebody is somebody too
          }
          else t = stop;

          float fog = exp(-max(t - 26, 0) * 0.017);
          float up = l.to.y;
          float glow = 0.030 + 0.30 * exp(-pow((up + 0.045) * (up > -0.045 ? 9 : 5.5), 2)) * (0.55 + 0.9 * exp(-pow(l.to.x * 16, 2))) * (0.85 + 0.30 * _Pulse) * (1 - 0.90 * _Power); // the light behind all of them
          float light = glow, eyes = 0, tint = 0;
          float3 p = l.to * t;
          if (hit == 1)
          {
              float2 e = float2(0.03, -0.03);
              float3 q = at; int2 same = id;
              float3 normal = normalize(e.xyy * Someone(q + e.xyy, same, size) + e.yyx * Someone(q + e.yyx, same, size) + e.yxy * Someone(q + e.yxy, same, size) + e.xxx * Someone(q + e.xxx, same, size));
              float rim = pow(1 - saturate(-dot(normal, l.to)), 2.5);
              light = 0.0015 + 0.75 * rim * rim * saturate(0.35 + normal.y) + 0.02 * pow(saturate(normal.y), 3);
              // the head turns from the back to the front
              float turn = Turning(id);
              float3 h = q / size - float3(0, 6.25, 0); h.xz = Turned(h.xz, (1 - turn) * PI * (Random(id + 3) > 0.5 ? 1 : -1) + 0.12 * look * turn);
              float2 eye = float2(abs(h.x) - 0.165, h.y - 0.03);
              eyes = h.z < 0 ? exp(-dot(eye, eye) * 210) * smoothstep(0, 0.4, turn) : 0;
              eyes *= step(0.03, frac(_Clock * 0.21 + Random(id + 13) * 7)); // they blink
              light += eyes * (0.6 + 0.5 * _Power);
              light = lerp(glow, light, fog);
          }
          else if (hit == 2)
          {
              float3 q = (p - facePlace) / faceSize; float2 e = float2(0.012, -0.012);
              float3 normal = normalize(e.xyy * Face(q + e.xyy) + e.yyx * Face(q + e.yyx) + e.yxy * Face(q + e.yxy) + e.xxx * Face(q + e.xxx));
              float key = saturate(dot(normal, normalize(float3(-0.45, 0.65, -0.55)))), below = saturate(dot(normal, normalize(float3(0.5, -0.8, -0.35))));
              light = 0.001 + lerp(0.62, 0.95 * key, _Power) * key * key * key + 0.05 * below * below + lerp(0.30, 0.16, _Power) * pow(1 - saturate(-dot(normal, l.to)), 3);
              float inside = step(length((q - float3(0, -0.58, -0.80)).xy / float2(0.24, 0.05 + 0.27 * Mouth())), 1) * step(-0.80, q.z);
              light *= 1 - 0.95 * inside;
              // the eyes, that look at the last note
              float3 b = float3(abs(q.x) - 0.31, q.y - 0.11, q.z);
              float ball = length(b.xy);
              float2 iris = float2(q.x - sign(q.x) * 0.31 - 0.055 * clamp(look, -2, 2) * 0.8, q.y - 0.11 + 0.035);
              float white = smoothstep(0.150, 0.135, length(b.xy * float2(1, 1.35)));
              float seen = length(iris) * (1 + 0.25 * _Pulse), pupil = smoothstep(0.022, 0.014, seen);
              float glare = smoothstep(0.056, 0.044, seen) * (1 - pupil);
              eyes = white * (glare + 0.30 * exp(-seen * seen * 260));
              light = lerp(light, 0.05, white * 0.9) * (1 - white * pupil) + 0.6 * eyes;
              light = lerp(glow, light * lerp(1.15, 0.72, _Power), exp(-max(t - 30, 0) * 0.035) * smoothstep(0.02, 0.35, _Streak + _Power));
          }
          else if (l.to.y < 0 && t >= stop - 0.5)
          {
              float2 g = float2(p.x, p.z + GONE);
              light = lerp(glow, 0.006 + 0.05 * pow(Noise(g * float2(0.7, 0.25)), 2), fog);
          }

          // all of it is made of snow
          float time = Jump(24), grain = Grain(lane, fine, time), fineGrain = Grain(lane * 1.7 + 31, fine * 1.7, time + 0.5);
          float noisy = grain * grain * 1.7 + 0.35 * fineGrain;
          light *= lerp(noisy, 1, 0.22 + 0.30 * _Power);
          float3 c = light * lerp(float3(0.42, 0.80, 1.0), float3(0.75, 0.95, 0.90), fineGrain);

          // snow that floats between us and them
          float flakes = 0;
          for (int s = 0; s < (_Simple > 0 ? 2 : 4); s++)
          {
              float down = 0.25 + s * s * 0.55, far0 = 1 + down * 0.2;
              float2 g = (i.place + normalize(i.place - i.eye) * (down / max(-normalize(i.place - i.eye).y, 0.05))).xz;
              g.y += _Scroll * (0.62 - 0.12 * s); g *= float2(9, 4.2) / far0;
              int2 cell = (int2)floor(g); float2 r = Random2(cell);
              float2 q = (frac(g) - 0.2 - 0.6 * r) * float2(1, 1.7);
              float on = step(0.62, Random(int3(cell, (int)Jump(9) + s * 40)));
              flakes += on * smoothstep(0.10 + fine * 5, 0.0, length(q)) * (0.55 - 0.1 * s);
          }

          c += float3(0.7, 0.92, 1) * flakes * (0.05 + 0.06 * _Streak);

          // both hands flat on the glass, beside its eyes
          float ring = 0, hands = 0;
          if (_Power > 0)
          {
              float2 seen0 = (l.to.xy / l.to.z - float2(0, -0.056)) / 0.128;
              float side = seen0.x < 0 ? -1 : 1, on = _Calm > 0 ? 1 : smoothstep(side < 0 ? 0.75 : 1.10, side < 0 ? 0.90 : 1.25, _Since);
              float2 a = Turned(float2(seen0.x * side, seen0.y) - float2(0.84, -0.18), -0.41) / 0.78;
              if (abs(a.x) < 0.7 && abs(a.y) < 1.0)
              {
                  static const float4 Fingers[5] = { float4(-0.10, -0.08, -0.37, 0.06), float4(-0.11, 0.12, -0.29, 0.49), float4(-0.04, 0.16, -0.075, 0.63), float4(0.05, 0.15, 0.085, 0.60), float4(0.12, 0.08, 0.225, 0.43) };
                  float d = Box(a, float2(0.08, 0.11)) - 0.09, tip = 9, bend = 9;
                  for (int n = 0; n < 5; n++)
                  {
                      float2 f = Fingers[n].xy, g = Fingers[n].zw; float along0 = saturate(dot(a - f, g - f) / dot(g - f, g - f));
                      d = Join(d, length(a - lerp(f, g, along0)) - lerp(0.052, 0.045, along0), 0.030);
                      tip = min(tip, length(a - g)); bend = min(bend, abs(along0 - 0.52) + (length(a - lerp(f, g, along0)) > 0.07));
                  }

                  float arm = Line(a, float2(0, -0.15), float2(0.10, -0.9)) - 0.10;
                  float skin = smoothstep(0.006 + fine, -0.012, d), pressed = 0.55 + 0.45 * smoothstep(0.0, -0.045, d); // paler where it is flat
                  pressed *= 1 - 0.45 * exp(-bend * bend * 900) - 0.35 * exp(-pow((length(a - float2(-0.16, -0.10)) - 0.17) * 45, 2)) * step(d, -0.02) - 0.25 * exp(-pow((a.y - 0.03 + 0.25 * a.x) * 45, 2)) * step(d, -0.02);
                  pressed += 0.45 * smoothstep(0.050, 0.030, tip);
                  c *= 1 - 0.80 * on * smoothstep(0.16, -0.02, min(d, arm + 0.3 * saturate(-0.5 - a.y))); // it keeps the light away around it
                  hands = on * skin * pressed; eyes *= hit == 2 ? 1 : 1 - on * skin;
                  c += float3(0.42, 0.75, 0.9) * 0.05 * on * smoothstep(0.02, -0.06, arm) * smoothstep(-0.85, -0.15, a.y) * (1 - skin) * lerp(noisy, 1, 0.6);
                  ring = on * exp(-pow((tip - 0.078 - 0.008 * _Pulse) * 95, 2)) * (1 - skin);
              }

              c += float3(0.42, 0.75, 0.9) * hands * 0.44 * lerp(noisy, 1, 0.55);
          }

          // a dark bar that rolls through the picture, and lines
          float roll = frac(lane.y * 0.028 + _Clock * 0.11);
          c *= 1 - 0.45 * smoothstep(0, 0.14, roll) * smoothstep(0.34, 0.16, roll);
          c *= 0.88 + 0.12 * lerp(sin(lane.y * 62), 0, saturate(fine * 40));
          float slipped = saturate(abs(slip) * 6);
          c += 0.6 * max(float3(0.06, -0.01, 0.05) * (torn - 0.5), 0) * slipped * (1 - _Power);
          c *= 1 + 0.8 * _Power * exp(-abs(i.place.z + 3 - _Since * 22) * 0.35);

          float3 thin = float3(0.75, 0.95, 1) * eyes * (hit == 2 ? 0.95 - 0.60 * _Power : 0.85 * fog) * (0.6 + 0.4 * grain);
          thin += float3(0.55, 0.85, 1) * (ring * 0.20 + hands * 0.07);
          c = UnderNotes(c, lane.x) + thin;
          // the edge of the tube
          float edge = smoothstep(2.05, 2.51, abs(lane.x));
          c *= 1 - 0.75 * edge * edge;
          c += float3(0.35, 0.75, 0.9) * smoothstep(2.39, 2.45, abs(lane.x)) * smoothstep(2.51, 2.47, abs(lane.x)) * (0.10 + 0.16 * _Pulse * (0.4 + _Streak) + 0.35 * _Power) * (0.6 + 0.4 * grain);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
