// The Choirmaster's cathedral from within. We fly through the nave, light falls through the windows on one side and moves over piers, ribs and
// floor, and every hit lights some of the panes. At the far end is the rose window: a streak lights it ring by ring, and in Stage Power it blazes.
Shader "StageHero/Lanes/Glass" {
  SubShader { Tags { "Queue" = "Geometry+790" }
    Pass { ZWrite Off ZTest LEqual Cull Off
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Nave
      #pragma target 4.5
      #include "../Shared/World.hlsl"

      #define GONE (_Scroll * 0.42)
      #define WIDE 5.5      // from the middle to a pier
      #define DEEP 0.22      // how far the windows are behind the piers
      #define BAY 13.0      // from one pier to the next
      #define GROUND -8.0
      #define SPRING 0.6    // where the arches begin
      #define END (74.0 - 25.0 * _Power * smoothstep(0, 1.3, _Since)) // in Stage Power we fly up to it
      #define ROSE 4.9
      static const float3 RosePlace = float3(0, 0.35, END);

      float3 Pane(int id)
      {
          float r = Random(id);
          return r < 0.34 ? float3(0.03, 0.10, 0.95) : r < 0.56 ? float3(0.90, 0.02, 0.09) : r < 0.72 ? float3(0.42, 0.04, 0.85) : r < 0.84 ? float3(0.03, 0.62, 0.70) : r < 0.94 ? float3(1.0, 0.42, 0.05) : float3(0.95, 0.35, 0.60);
      }

      // The rose is where the notes travel, so it keeps away from the colours of the frets.
      float3 RosePane(int id)
      {
          float r = Random(id);
          return r < 0.36 ? float3(0.10, 0.06, 0.62) : r < 0.60 ? float3(0.46, 0.03, 0.52) : r < 0.76 ? float3(0.62, 0.04, 0.34) : r < 0.90 ? float3(0.05, 0.40, 0.46) : float3(0.26, 0.16, 0.52);
      }

      // How much a pane is lit by the last notes. Each note takes other panes.
      float Struck(int id)
      {
          float all = 0;
          for (int k = 0; k < 8; k++) if (_Hits[k].w > 0) all += step(0.78, Random(int2(id, k * 7 + (int)_Hits[k].x))) * exp(-_Hits[k].y * 2.4);
          return min(all, 1.2);
      }

      // The room, from inside of it. z is in one bay.
      float Room(float3 p)
      {
          float x = abs(p.x), z = abs(p.z), y = p.y - SPRING;
          float nave = y > 0 ? WIDE + 2 - length(float2(x + 2, y)) : WIDE - x;
          float half0 = BAY * 0.5 - 0.2;
          float across = y > 0 ? half0 + 1.0 - length(float2(z + 1.0, y)) : half0 - z;
          float seam = nave - across;
          float d = max(nave, min(across, WIDE + DEEP - x));
          d -= y > -0.4 ? 0.16 * smoothstep(0.32, 0.12, abs(seam)) + 0.24 * smoothstep(0.62, 0.42, BAY * 0.5 - z) : 0; // the ribs
          float2 pier = float2(x - WIDE, z - BAY * 0.5);
          float shafts = min(length(pier) - 0.26, length(pier - float2(-0.27, 0)) - 0.11); // with a small one in front of it
          shafts = min(shafts, max(length(pier) - 0.55 + 0.25 * saturate(abs(y) * 4), abs(y + 0.15) - 0.14)); // and what is on top of them
          return min(min(d, shafts), p.y - GROUND);
      }

      // The shape of a window: below 0 inside. "p" is across and up from its middle.
      float Lancet(float2 p, float wide, float high)
      {
          float up = p.y - high; p.x = abs(p.x);
          return max(up > 0 ? length(float2(p.x + wide, up)) - 2 * wide : p.x - wide, -p.y - 5.2);
      }

      // The light of a window without its panes, for what it shines on. z is along the nave.
      float3 Shine(float z, float y)
      {
          float bay = floor(z / BAY), at = frac(z / BAY) * BAY - BAY * 0.5;
          at *= 0.215; float d = Lancet(float2(at, y), 1.15, 0.9);
          if (d > 0.3) return 0;
          float row = y * 0.42 + 7;
          int id = (int)bay * 31;
          float3 c = lerp(Pane(id + (int)floor(row) * 3), Pane(id + (int)floor(row) * 3 + 3), smoothstep(0.35, 0.65, frac(row)));
          return (c + 0.03) * smoothstep(0.3, -0.25, d) * (0.35 + 0.65 * smoothstep(0.02, 0.10, abs(at)));
      }

      // A window with all its panes. The last number is how much of it is lead.
      float4 Window(float2 p, int bay, float side, float fine)
      {
          p.x *= 0.215; // it is always seen from the side, so its panes are long
          float d = max(Lancet(p, 1.15, 0.9), 0.05 - abs(p.x));
          if (d > 0) return float4(0, 0, 0, 1);
          int id = bay * 977 + (side > 0 ? 4001 : 0) + (p.x > 0 ? 131 : 0);
          float2 q = float2(abs(p.x) - 0.56, p.y);
          float lead; int pane;
          if (d > -0.13) { float row = q.y * 3.2; pane = (int)floor(row) * 5 + (d > -0.05 ? 1 : 0); lead = min(min(-d, d + 0.13), min(frac(row), 1 - frac(row)) / 3.2); }
          else
          {
              float row = q.y / 1.5 + 0.2; float2 m = float2(q.x, (frac(row) - 0.5) * 1.5); int number = (int)floor(row) * 17;
              float r = length(m), turn = atan2(m.y, m.x) / (2 * PI) + 0.5;
              if (r < 0.40)
              {
                  if (r < 0.14) { pane = number + 600; lead = 0.14 - r; }
                  else { float many = 6, a = frac(turn * many); pane = number + 601 + (int)((uint)floor(turn * many) % 3u); lead = min(min(r - 0.14, 0.40 - r), min(a, 1 - a) * r * 2 * PI / many); }
              }
              else { float2 g = float2(q.x + q.y, q.x - q.y) * 2.1; pane = number + (int)floor(g.x) * 3 + (int)floor(g.y) * 11 + 300; float2 f = min(frac(g), 1 - frac(g)) / 2.97; lead = min(min(f.x, f.y), min(r - 0.40, d < -0.13 ? -d - 0.13 : 0)); }
          }

          pane += id;
          float light = 0.05 + 0.30 * _Streak + 0.25 * Random(pane + 3) + 0.75 * _Power * (0.6 + 0.4 * _Pulse) + 1.5 * Struck(pane);
          light *= 0.65 + 0.7 * Noise(q * 5 + pane);
          return float4(Pane(pane) * light, 1 - smoothstep(0.012, 0.012 + fine * 1.2 + 0.012, lead));
      }

      // The rose. "p" is 1 at its edge. "heart" is how much light comes straight through: most in the middle of each pane.
      float4 Rose(float2 p, float fine, out float heart)
      {
          float r = length(p), turn = atan2(p.x, p.y) / (2 * PI) + 0.5 + 0.004 * _Clock;
          heart = 0; if (r > 1) return float4(0, 0, 0, 1);
          float lead, ring; int pane;
          if (r < 0.15) { ring = 0; float a = frac(turn * 6); pane = 1; lead = min(0.15 - r, min(a, 1 - a) * r); }
          else if (r < 0.52)
          {
              ring = 1; float a = frac(turn * 12) - 0.5, x = abs(a) * r * 2 * PI / 12; uint n = (uint)floor(turn * 12) % 12u;
              float petal = length(float2(x, r - 0.40)) - 0.082, stem = max(x - 0.10 * r * 1.6, r - 0.40);
              float d = min(petal, max(stem, 0.17 - r));
              pane = d < 0 ? 10 + (int)(n % 3u) + (r > 0.33 ? 3 : 0) : 20 + (int)(n % 2u); lead = min(abs(d), min(r - 0.15, 0.52 - r)); if (d < 0) lead = min(lead, abs(r - 0.33));
          }
          else if (r < 0.80)
          {
              ring = 2; float a = frac(turn * 24 + 0.5) - 0.5, x = abs(a) * r * 2 * PI / 24; uint n = (uint)floor(turn * 24 + 0.5) % 24u;
              float arch = max(length(float2(x + 0.06, r - 0.66)) - 0.135, 0.55 - r); float dots = length(float2(x, r - 0.60)) - 0.030;
              pane = dots < 0 ? 40 : arch < 0 ? 41 + (int)(n % 4u) : 48; lead = min(min(abs(arch), abs(dots)), min(r - 0.52, 0.80 - r));
          }
          else
          {
              ring = 3; float a = frac(turn * 24) - 0.5, x = abs(a) * r * 2 * PI / 24; uint n = (uint)floor(turn * 24) % 24u;
              float dots = length(float2(x, r - 0.895)) - 0.075; pane = dots < 0 ? 60 + (int)(n % 3u) : 70 + (r > 0.895 ? 1 : 0); lead = min(abs(dots), min(r - 0.80, 1 - r)); if (dots < 0) lead = min(lead, max(length(float2(x, r - 0.895)) - 0.028, 0.004 + 0.028 - length(float2(x, r - 0.895))));
          }

          float lit = smoothstep(r * 0.56 - 0.02, r * 0.56 + 0.07, _Streak) * (1.0 + 0.3 * _Streak + 0.5 * exp(-pow((r * 0.56 + 0.03 - _Streak) * 14, 2))) * (1 - 0.8 * _Power) + 0.95 * _Power; // from the middle outwards, all of it at 50 notes
          float wave = 0.72 + 0.28 * sin(ring * 1.7 + turn * 2 * PI * (ring == 2 ? 4 : 3) - _Pulses * PI * (ring == 1 ? -1 : 1));
          float light = 0.012 + 0.023 * _Power + lit * wave + 0.32 * Struck(pane * 13 + (int)floor(turn * 24));
          // the light is behind it: a pane is bright in its middle and dark at the lead, and one bright patch goes round every 8 seconds
          float deep = smoothstep(0.0, 0.050, lead), patch = 0.5 + 0.5 * cos(turn * 2 * PI - _Clock * 2 * PI / (_Calm > 0 ? 16 : 8)); patch = pow(patch, 4) * smoothstep(0.1, 0.5, r);
          heart = deep * deep * (0.55 + 1.35 * patch);
          light *= (0.70 + 0.6 * Noise(p * 26 + pane)) * (0.20 + 1.1 * deep) * (0.95 + 0.7 * patch);
          return float4((RosePane(pane * 7 + 5) * 1.25 + float3(0.05, 0.06, 0.07) * (1 - 0.5 * _Power)) * light, 1 - smoothstep(0.005, 0.009 + fine, lead));
      }

      float4 Nave(OnLane i) : SV_Target
      {
          Look l = LookInto(i, 0.285);
          float3 d = l.to; float t = l.start; bool hit = false; float3 p = 0;
          int steps = _Simple > 0 ? 34 : 64;
          for (int n = 0; n < steps && d.z * t < END; n++)
          {
              p = d * t; p.z = frac((p.z + GONE) / BAY) * BAY - BAY * 0.5;
              float near = Room(p);
              if (near < t * l.fine) { hit = true; break; }
              t += near * 0.92;
          }

          t = min(t, END / d.z); p = d * t;
          float3 c = 0, thin = 0, stone = float3(0.020, 0.018, 0.030);
          float3 sun = normalize(float3(0.72, 0.52, 0.22 * sin(_Clock * 0.13)));
          float bright = 0.45 + 0.55 * _Streak + 0.15 * _Power + 0.18 * _Pulse;
          float far = t;

          if (p.z > END - 0.3)
          {
              // the wall at the end
              float2 q = p.xy - RosePlace.xy; float r = length(q) / ROSE;
              float heart; float4 rose = Rose(q / ROSE, t * l.fine * 1.4 / ROSE, heart);
              float ledge = smoothstep(1.13, 1.09, r) * smoothstep(1.0, 1.03, r);
              c = stone * (0.35 + 1.6 * ledge * saturate(0.6 - q.y / ROSE * 0.5));
              c = lerp(c, rose.rgb * (1 - rose.a), step(r, 1));
              thin = lerp(rose.rgb, Light(rose.rgb), 0.20) * heart * (1 - rose.a) * step(r, 1) * (0.5 + 0.7 * _Streak * (1 - _Power) + 1.3 * _Power);
              float2 low = float2(q.x - clamp(round(q.x / 1.7), -2, 2) * 1.7, q.y + 8.0); // a row of small ones below it
              float small = Lancet(float2(low.x, low.y - 0.9), 0.55, 0.0);
              if (small < 0 && low.y > -0.2) c = Pane((int)round(q.x / 1.7) * 5 + (int)floor(low.y * 1.6) + 77) * (0.15 + 0.35 * bright) * step(0.06, abs(low.x)) * step(small, -0.08);
          }
          else
          {
              float3 g = p; g.z = p.z + GONE; int bay = (int)floor(g.z / BAY);
              float3 q = float3(p.x, p.y, g.z - (bay + 0.5) * BAY); float2 e = float2(0.03, -0.03);
              float3 normal = -normalize(e.xyy * Room(q + e.xyy) + e.yyx * Room(q + e.yyx) + e.yxy * Room(q + e.yxy) + e.xxx * Room(q + e.xxx));
              normal = -normal; if (dot(normal, d) > 0) normal = -normal;
              float side = p.x > 0 ? 1 : -1; bool isWall = abs(p.x) > WIDE + DEEP - 0.12;
              float4 window = isWall ? Window(float2(q.z, p.y), bay, side, t * l.fine * 2) : float4(0, 0, 0, 1);
              float joint = min(abs(frac(p.y * 0.9) - 0.5), abs(frac((abs(normal.x) > 0.5 ? g.z : p.x) * 0.55 + 0.5 * floor(p.y * 0.9 + 0.5)) - 0.5) * 1.6);
              float old = 0.7 + 0.5 * Noise(g * 1.3) + 0.2 * Noise(g * 6);
              float3 wall = stone * old;
              // what the windows on the right throw on it
              float w = (WIDE + DEEP - p.x) / sun.x; float3 from = g + sun * w;
              float3 falls = Shine(from.z, from.y) * saturate(dot(normal, sun)) * step(0.3, w) * bright;
              c = wall * (0.16 + 0.30 * saturate(normal.y) + 0.20 * saturate(dot(normal, normalize(float3(0, 0.2, -1)))) + 0.5 * _Power * saturate(normal.z * -1 + 0.3)) + falls * old * 0.30 * (1 - 0.4 * _Power);
              // each window shines on the stone around it
              float around = exp(-abs(abs(p.x) - WIDE - DEEP) * 0.7) * smoothstep(-8, -4, p.y) * smoothstep(5, 0, p.y);
              c += wall * lerp(float3(0.4, 0.5, 2.2), float3(2.0, 0.6, 1.4), Random(bay * 5 + (side > 0 ? 1 : 0))) * around * bright * 0.6;
              c += float3(0.9, 0.75, 1.0) * pow(1 - saturate(-dot(normal, d)), 4) * 0.022 * bright;
              c += lerp(float3(0.2, 0.25, 1), float3(1, 0.25, 0.4), 0.5 + 0.5 * sin(g.z * 0.5)) * saturate(normal.z * -1.2 - 0.05) * (0.02 * _Streak + 0.10 * _Power); // the rose, on every rib
              c = lerp(window.rgb * 1.1, c, window.a); thin += pow(window.rgb, 1.5) * (1 - window.a) * 0.35;
              if (p.y < GROUND + 0.05)
              {
                  // the floor: dark, polished, and laid in squares that stand on their corners
                  float2 s = float2(p.x + g.z, p.x - g.z) * 0.42; float2 f = min(frac(s), 1 - frac(s));
                  float tile = Random((int2)floor(s)), black = ((int)floor(s.x) + (int)floor(s.y)) & 1;
                  c = c * (0.45 + 0.55 * black) * (0.75 + 0.5 * tile) * smoothstep(0, 0.03 + t * l.fine * 2, min(f.x, f.y));
                  float3 r = float3(d.x + 0.012 * (tile - 0.5), -d.y + 0.02 * (Random((int2)floor(s) + 9) - 0.5), d.z);
                  float2 m = (p + r * ((END - p.z) / r.z)).xy - RosePlace.xy; float in0 = length(m) / ROSE;
                  if (in0 < 1.3) c += (RosePane(int(in0 * 4) * 7 + 12) * 0.5 + float3(0.12, 0.05, 0.16)) * smoothstep(1.2, 0.8, in0) * (0.05 + 0.22 * _Streak + 0.4 * _Power) * (0.5 + 0.5 * black);
              }

              c *= exp(-max(t - 30, 0) * 0.012);
          }

          // the light in the air
          int many = _Simple > 0 ? 5 : 11; float3 air = 0; float jitter = Random((int2)i.at.xy);
          for (int m = 0; m < many; m++)
          {
              float s = lerp(l.start, far, (m + jitter) / many); float3 q = d * s; q.z += GONE;
              float w = (WIDE + DEEP - q.x) / sun.x;
              if (w > 0) { float3 from = q + sun * w; air += Shine(from.z, from.y) * exp(-w * 0.09) * exp(-max(s - 20, 0) * 0.045); }
          }

          c += air / many * (far - l.start) * 0.011 * bright * (0.2 + 1.4 * Noise(float3(p.xy * 0.5, _Clock * 0.3)));

          // dust in it
          // the rose shines at us
          float2 v = d.xy / d.z - RosePlace.xy / END; float out0 = length(v) * END / ROSE, turn = atan2(v.x, v.y) / (2 * PI) + 0.5;
          float seam = smoothstep(0, 0.04, turn) * smoothstep(1, 0.96, turn), beams = 0;
          for (int b = 0; b < 3; b++) beams += pow(saturate(Noise(float2(turn * (31 + 29 * b) + b * 9, _Clock * (0.25 + 0.2 * b) * (b == 1 ? -1 : 1))) * 1.35 - 0.35), 3) * 1.1;
          float burst = _Power * (1 + 1.6 * exp(-_Since * 2.2)) + 0.07 * _Streak;
          c += lerp(lerp(float3(0.10, 0.14, 1), float3(0.9, 0.05, 0.3), Noise(float2(turn * 14, 3 + _Clock * 0.1))), float3(1, 0.55, 0.25), pow(Noise(float2(turn * 17, 9 - _Clock * 0.1)), 3)) * beams * seam * exp(-abs(out0 - 1) * 0.45) * smoothstep(0.98, 1.04, out0) * burst * 0.40;
          c += float3(0.30, 0.16, 0.42) * exp(-out0 * 1.3) * (0.03 * _Streak + 0.05 * _Power) * step(1, out0);

          c *= 1 + 0.8 * _Power * exp(-abs(i.place.z + 3 - _Since * 22) * 0.35);
          float under = 1 - 0.32 * _Power * smoothstep(11, 6, i.place.z) * smoothstep(-1.5, 0, i.place.z) * (0.6 + 0.4 * cos(i.place.x * 2 * PI)); // darker where the notes arrive
          c *= under; thin *= under;
          c = UnderNotes(c, i.place.x) * under + thin * (0.6 + 0.5 * smoothstep(1.6, 2.4, abs(i.place.x)));
          float edge = smoothstep(2.32, 2.51, abs(i.place.x));
          c = lerp(c, float3(0.010, 0.008, 0.014), edge * 0.8);
          float strip = frac((i.place.z + _Scroll) * 0.8); // small panes along the edge
          c += Pane((int)floor((i.place.z + _Scroll) * 0.8)) * smoothstep(2.40, 2.43, abs(i.place.x)) * smoothstep(2.50, 2.47, abs(i.place.x)) * smoothstep(0, 0.08, strip) * smoothstep(1, 0.92, strip) * (0.18 + 0.2 * _Pulse * (0.4 + _Streak) + 0.4 * _Power);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
