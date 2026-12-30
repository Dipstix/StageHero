// What is alive on the guitars of the bosses. It lies over the guitar that the game lights, on the same shape, so nothing of the game's is changed.
Shader "StageHero/Guitars/Skin" {
  Properties { _Boss ("Number of the guitar", Float) = 0 _Main ("Its colours", 2D) = "black" {} }
  SubShader { Tags { "Queue" = "Transparent+20" }
    Pass { ZWrite Off ZTest LEqual Cull Off Offset -1, -1 Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Over
      #pragma fragment Alive
      #pragma target 4.5
      #include "../Shared/Guitar.hlsl"

      sampler2D _Main;
      static float3 paint; // what the guitar has here

      struct OnSkin { float4 at : SV_POSITION; float3 p : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

      OnSkin Over(float4 at : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
      {
          OnSkin o; o.at = UnityObjectToClipPos(at); o.p = float3(-at.x, at.yz); o.normal = float3(-normal.x, normal.yz); o.uv = uv; return o;
      }

      // One number of a display with seven lines, 1 wide and 2 high.
      float Digit(float2 p, int number)
      {
          static const uint Lines[10] = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };
          uint on = Lines[clamp(number, 0, 9)]; float lit = 0;
          float2 flat = float2(0.34, 0.07), high = float2(0.07, 0.38);
          float far[7] = { Box(p - float2(0, 0.9), flat), Box(p - float2(0.45, 0.45), high), Box(p - float2(0.45, -0.45), high), Box(p - float2(0, -0.9), flat), Box(p - float2(-0.45, -0.45), high), Box(p - float2(-0.45, 0.45), high), Box(p, flat) };
          for (int n = 0; n < 7; n++) if (on >> (uint)n & 1u) lit = max(lit, exp(-max(far[n], 0) * 22));
          return lit;
      }

      // Ear defenders: how loud it is, in numbers.
      float4 Keith(float2 p, float3 n, float up)
      {
          float2 q = p - float2(-0.151, 0.002);
          float loud = 88 + 32 * _Streak + 12 * _Power + 9 * Struck() + 3 * sin(_Clock * 2.1);
          int number = (int)floor(loud); float cover = Inside(Box(q, float2(0.046, 0.040)), 0.002) * step(0.5, n.z);
          float2 d = (q - float2(-0.001, 0.004)) / 0.0135;
          float lit = Digit(d - float2(-1.75, 0), number / 100) * step(100, number) + Digit(d, number / 10 % 10) + Digit(d - float2(1.75, 0), number % 10);
          float bar = step(-0.036, q.y) * step(q.y, -0.028) * step(frac(q.x * 170), 0.7) * step(q.x, lerp(-0.04, 0.042, saturate((loud - 80) / 60)));
          float3 red = lerp(float3(1.6, 0.35, 0.05), float3(2.2, 0.06, 0.04), step(120, loud));
          float3 c = (red * (lit * 1.3 + bar * 0.9) + float3(0.02, 0.004, 0.002)) * cover;
          // the cups push rings of sound over themselves
          float r = length(float2(p.x, abs(p.y) - 0.183)), ring = 0;
          for (int k = 0; k < 2; k++) { float age = frac(_Clock * 0.6 + k * 0.5); ring += exp(-pow((r - 0.035 - 0.10 * age) * 130, 2)) * (1 - age); } // the larger ones are in the air
          c += float3(1.6, 0.55, 0.08) * ring * step(r, 0.13) * step(0.3, n.z) * (0.4 + 0.9 * Struck()) * Lively();
          return float4(c, cover);
      }

      // The screen under the deck: somebody small skates there, and jumps on the beat.
      float3 Game(float2 p)
      {
          const float Dot = 0.0115;
          float2 cell = floor(p / Dot), in0 = frac(p / Dot) - 0.5;
          float x = cell.x, y = cell.y + 5, run = floor(_Clock * 16), jump = frac(_Calm > 0 ? _Clock * 0.4 : _Pulses * 0.5);
          float high = floor(max(0, 26 * jump * (0.62 - jump)));
          float3 c = float3(0.02, 0.004, 0.03);
          c += float3(1.3, 0.12, 0.5) * step(abs(y + 3), 0.5); // the street, and what stands along it
          float far = x + run; int house = (int)floor(far * 0.5 / 7);
          c += float3(0.10, 0.03, 0.22) * step(y, 2 + 7 * Random(house)) * step(-2.5, y) * step(1, floor(far * 0.5) - house * 7);
          c += float3(0.1, 0.9, 1.2) * step(abs(y + 4), 0.5) * step(fmod(far + 7000, 9), 3) * 0.7;
          float2 q = float2(x + 2, y + 2 - high);
          int turn = high > 1 ? (int)(jump * 14) % 4 : 0; // the board turns below the feet
          float2 b = turn == 0 ? q : turn == 1 ? float2(q.x + q.y, q.y) : turn == 2 ? float2(q.y * 4, q.x) : float2(q.x - q.y, q.y);
          c = lerp(c, float3(1.5, 1.2, 0.1), step(abs(b.x), 3.5) * step(abs(b.y), 0.5));
          float2 m = float2(x + 2, y + 2 - high - (high > 1 ? 2 : 1));
          float man = step(abs(abs(m.x) - 1), 0.5) * step(0, m.y) * step(m.y, 1.5) + step(abs(m.x), 1) * step(1.5, m.y) * step(m.y, 4.5) + step(abs(m.x), 0.8) * step(5, m.y) * step(m.y, 6.5) + step(abs(m.x), 3.4) * step(abs(m.y - 3.5 - (high > 1 ? 1 : 0)), 0.5);
          c = lerp(c, float3(0.2, 1.3, 1.5), saturate(man));
          return c * (0.35 + 0.65 * smoothstep(0.5, 0.36, max(abs(in0.x), abs(in0.y))));
      }

      float4 Kickflip(float2 p, float3 n, float up)
      {
          float deck = Box(p - float2(-0.035, 0), float2(0.335, 0.095));
          float4 screen = 0;
          if (n.z < -0.6) { float cover = Inside(deck, 0.004) * smoothstep(0.10, 0.2, paint.r - paint.g); /* not on the wheels, and the right way up when it is turned over */ screen = float4(Game(float2(p.x + 0.035, -p.y)) * cover, cover * 0.96); }
          // a light runs around the edge, and the bolt is loaded
          float edge = Box(p - float2(-0.035, 0), float2(0.345, 0.10)), turn = atan2(p.y * 2.6, p.x + 0.035) / (2 * PI);
          float comet = pow(frac(turn - _Clock * 0.45), 5) + pow(frac(turn - _Clock * 0.45 + 0.5), 5);
          float3 c = float3(1.9, 0.12, 0.6) * exp(-abs(edge - 0.02) * 130) * comet * Lively() * 1.6;
          float bolt = step(p.x, -0.15) * step(-0.375, p.x) * step(abs(p.y), 0.09) * smoothstep(0.08, 0.25, paint.r - paint.g);
          float sweep = exp(-pow((p.x + p.y * 0.5 + 0.40 - frac(_Clock * 0.5) * 0.7) * 24, 2));
          c += float3(1.5, 0.10, 0.45) * bolt * (0.25 + 1.1 * sweep + 0.5 * Struck()) * step(0.4, n.z);
          // on the front of the deck: a striped sun over a road of light that comes nearer, painted where the board is black, so that it can be read from the back row
          float bare = Inside(deck, 0.004) * step(0.5, n.z) * (1 - smoothstep(0.05, 0.12, Light(paint)));
          bare *= step(0.002, Box(p - float2(0.079, 0), float2(0.018, 0.040))) * step(0.002, Box(p - float2(0.144, 0), float2(0.018, 0.040))); // the pickups stay black
          float2 s = float2(p.x + 0.035, p.y); float sun = length(s - float2(0, 0.004)) - 0.084, sky = s.x / 0.335;
          float3 front = lerp(float3(0.16, 0.02, 0.34), float3(0.42, 0.03, 0.30), saturate(1 - abs(sky)));
          float road = max(smoothstep(0.10, 0.04, abs(frac(s.y * 26) - 0.5)), smoothstep(0.10, 0.04, abs(frac(s.x * 16 + _Clock * 0.6) - 0.5)));
          front = lerp(front, float3(0.05, 0.62, 0.85), road * 0.75 * smoothstep(0.0, 0.02, sun));
          float stripes = smoothstep(0.02, 0.10, frac(s.x * 34) - 0.32 * saturate(0.75 + s.x * 9));
          front = lerp(front, lerp(float3(1.0, 0.72, 0.05), float3(1.0, 0.07, 0.36), saturate(0.5 + s.x * 7)), Inside(sun, 0.003) * stripes);
          if (bare > 0.01 && bolt < 0.5) return float4((front * (0.85 + 0.35 * Struck()) + c) * bare, bare * 0.96);

          // the wheels have lamps in them, and turn quicker with a long streak
          float2 w = float2(p.x - (p.x < 0 ? -0.275 : 0.222), up - WHEELS);
          if (abs(abs(p.y) - 0.107) < 0.021 && length(w) < 0.0345 && abs(paint.r - paint.g) < 0.12)
          {
              float spoke = frac(atan2(w.y, w.x) / (2 * PI) * 5 + _Clock * (2.5 + 2 * Lively()));
              float3 own = p.x < 0 ? float3(0.1, 1.2, 1.7) : float3(1.8, 0.2, 0.75);
              return float4(own * (0.25 + 1.3 * smoothstep(0.35, 0.05, abs(spoke - 0.5))), 0.75);
          }

          return n.z < -0.6 ? screen : float4(c, 0);
      }

      // Old blue: the varnish is deep water, every hit is a drop in it, and a small fire burns in the sound hole.
      float4 Lorraine(float2 p, float3 n, float up)
      {
          float hole = length(p - float2(0.163, 0)), wood = step(0.09, hole) * step(p.x, 0.315) * smoothstep(0.0, -0.03, max(p.x - 0.30, abs(p.y) - 0.225));
          float guard = Inside(Box(p - float2(0.08, -0.105), float2(0.10, 0.055)), 0.01) + Inside(Box(p - float2(0.012, 0), float2(0.02, 0.105)), 0.004);
          // light on water: three waves that bend each other
          float2 q = p * 52;
          float a1 = sin(q.x * 0.9 + 1.6 * sin(q.y * 0.55 + _Clock * 0.7)), a2 = sin(q.y * 1.1 + 1.7 * sin(q.x * 0.5 - _Clock * 0.6) + 2), a3 = sin((q.x + q.y) * 0.8 + 1.3 * sin((q.x - q.y) * 0.45 + _Clock * 0.8));
          float net = pow(1 - abs(a1 + a2 + a3) / 3, 6) * 0.75;
          // rings from every hit run over it, as from a drop that falls in at the bridge
          float drop = 0, from0 = length(p - float2(-0.06, 0));
          for (int k = 0; k < 8; k++) { float age = _Hits[k].y; if (_Hits[k].w > 0 && age < 0.9) drop += exp(-pow((from0 - 0.03 - age * 0.30) * 75, 2)) * (1 - age / 0.9); }
          float3 c = (float3(0.05, 0.55, 0.75) * net * (0.55 + 0.5 * Lively()) + float3(0.25, 0.75, 0.9) * min(drop, 1.2) * 0.5) * wood * saturate(1 - guard) * step(0.6, n.z);
          float flame = 0.65 + 0.35 * Noise(float2(_Clock * 3, 5));
          c += float3(1.6, 0.62, 0.12) * Inside(hole - 0.078, 0.01) * (0.07 + 0.75 * exp(-hole * hole * 900)) * (flame + 0.8 * Struck());
          return float4(c, 0);
      }

      // The shovel: it has just come out of the fire, and its warning light runs.
      float4 Foreman(float2 p, float3 n, float up)
      {
          float2 q = (p - float2(-0.02, 0.005)) / float2(0.27, 0.165); float far = length(q), left = smoothstep(0.10, -0.28, p.x);
          // white at the point, orange over the front half, and a last dark red at the middle. Every hit heats it again
          float heat = 0.74 + 0.16 * Lively() + 0.22 * Struck(), wave = Noise(p * 14 + float2(_Clock * 0.35, 0)) - 0.5;
          float hot = saturate((heat * 0.40 - (p.x + 0.285) + 0.12 * wave + 0.08 * pow(saturate(far), 3) * left) / 0.36) * step(p.x, 0.24);
          float scale = smoothstep(0.42, 0.66, Clouds(p * 30 + 7, 3)) * smoothstep(1.0, 0.45, hot); // skin that has cooled already
          hot *= 1 - 0.55 * scale;
          float3 c = float3(0.55, 0.03, 0.005) * smoothstep(0.02, 0.4, hot) + float3(0.50, 0.15, 0.01) * smoothstep(0.30, 0.75, hot) + float3(0.35, 0.23, 0.03) * smoothstep(0.74, 1.0, hot);
          c *= 0.45 + 1.5 * Light(paint) + 0.5 * pow(1 - saturate(n.z), 2); // rivets, edges and scratches stay to be seen
          float cover = smoothstep(0.0, 0.45, hot) * 0.95; // hot steel has no grey of its own
          float stripes = Inside(Box(p - float2(-0.152, 0.066), float2(0.060, 0.026)), 0.002) * step(0.5, frac((p.x - p.y * 0.55) * 32 - _Clock * 0.9)) * step(0.5, n.z);
          c = c * (1 - 0.8 * Inside(Box(p - float2(-0.152, 0.066), float2(0.066, 0.031)), 0.002)) + float3(1.5, 0.75, 0.05) * stripes * (0.5 + 0.6 * _Pulse);
          return float4(c, cover);
      }

      // The golden harp: light flows through the horns, and they answer the strings between them.
      float4 Choirmaster(float2 p, float3 n, float up)
      {
          float horn = saturate(step(0.085, abs(p.y)) + step(p.x, -0.165)) * step(p.x, 0.09), along = abs(atan2(p.y, 0.07 - p.x));
          float flow = pow(0.5 + 0.5 * sin(along * 7 - _Clock * 2.6), 6) + 1.2 * Struck() * pow(0.5 + 0.5 * sin(along * 7 - _Clock * 9), 4);
          float shine = 0.35 + 0.65 * pow(saturate(n.z), 2);
          // the gold is made deeper too, or the lamps of a stage bleach it
          return float4(float3(1.2, 0.58, 0.07) * horn * flow * shine * (0.25 + 0.40 * Lively()) + float3(0.30, 0.145, 0.010) * horn * shine, horn * 0.50);
      }

      // The diamond star: every stone has fire of its own, and a light runs along the gold.
      float4 Goldie(float2 p, float3 n, float up)
      {
          float3 look = normalize(float3(p * 34, 3)); // the facets are finer than the shape
          int2 cell = (int2)floor(p * 57); float2 r = Random2(cell);
          float2 in0 = frac(p * 57) - 0.5; float stone = pow(0.5 + 0.5 * sin(r.x * 40 + _Clock * (1 + 2 * r.y) + dot(n, look) * 9), 26) * exp(-abs(in0.x * in0.y) * 60 - dot(in0, in0) * 7);
          float turn = atan2(p.y, p.x + 0.02), run = pow(0.5 + 0.5 * cos(turn - _Clock * 1.4), 24) + pow(0.5 + 0.5 * cos(turn - _Clock * 1.4 + PI), 24);
          float rim = smoothstep(0.35, 0.75, length(float2(p.x + 0.02, p.y)) / 0.30);
          float3 fire = 0.6 + 0.6 * cos(6.28 * (r.y + float3(0, 0.33, 0.67)));
          float3 c = fire * stone * 2.6 * step(0.72, r.x) * smoothstep(0.35, 0.6, Light(paint)) * step(0.2, n.z) + float3(1.6, 1.1, 0.45) * run * rim * (0.35 + 0.5 * Lively());
          // the white of the body is pressed down, or the lamps of a stage make it flat and the stones cannot shine
          float white = smoothstep(0.35, 0.6, Light(paint)) * step(p.x, 0.27) * step(0.2, n.z);
          // it is cut like a stone: ten faces from its middle to its points, and light goes from one to the next
          float face = (atan2(p.y, -0.015 - p.x) / (2 * PI) + 1) * 10; int which = (int)floor(face) % 10;
          static const float Cut[10] = { 0.12, 0.74, 0.34, 0.82, 0.20, 0.66, 0.42, 0.80, 0.08, 0.70 };
          float dim = saturate(Cut[which] + 0.09 * sin(_Clock * 0.9 + which * 2.4));
          float off = (frac(face + 0.5) - 0.5) * length(p + float2(0.015, 0)); // and it breaks the light into its colours at each edge
          c += float3(0.9, 0.95, 1.1) * white * exp(-abs(off) * 260) * 0.20;
          c += saturate(0.5 + 0.6 * cos(6.28 * (off * 38 + float3(0, 0.33, 0.67) + 0.1 * which))) * white * smoothstep(0.016, 0.006, abs(off)) * smoothstep(0.02, 0.08, length(p + float2(0.015, 0))) * 0.42;
          return float4(c * (0.7 + 0.8 * Struck()) * step(p.x, 0.27), white * dim);
      }

      // The satellite dish: what it hears runs from its edge to the middle, and its lamps count.
      float4 Headliner(float2 p, float3 n, float up)
      {
          float2 q = p - float2(-0.03, 0); float r = length(q), dish = step(p.x, 0.17) * step(0.075, abs(p.y));
          float into = frac(r * 9 + _Clock * 0.8), turn = atan2(q.y, q.x);
          float3 c = float3(0.05, 0.75, 1.3) * dish * pow(into, 16) * 0.70 * Lively();
          c += float3(0.2, 1.1, 1.6) * dish * exp(-abs(sin((turn - _Clock * 0.9) * 0.5)) * 9) * (0.15 + 0.35 * smoothstep(0.05, 0.3, r)); // it looks around like a radar
          float lamp = (p.x + 0.285) / 0.0305; int number = (int)floor(lamp); // six small lamps
          float on = step(number, (int)floor(6 * saturate(0.2 + 0.6 * _Streak + 0.3 * _Pulse + 0.3 * Struck())) - 1);
          c += lerp(float3(0.1, 1.1, 1.8), float3(1.8, 0.6, 0.1), step(5, number)) * on * step(0, number) * step(number, 5) * step(abs(p.y), 0.011) * step(0.2, frac(lamp));
          c += (exp(-length(p - float2(1.23, 0)) * 60) * float3(2, 0.7, 0.1) + exp(-length(float2(p.x - 1.155, abs(p.y) - 0.075)) * 60) * float3(0.1, 1.2, 2)) * (0.5 + _Pulse);
          return float4(c, 0);
      }

      // The prototype: somebody left it switched on.
      float4 Protello(float2 p, float3 n, float up)
      {
          float front = step(0.5, n.z);
          float lamp = (p.x + 0.159) / 0.0378; int number = (int)floor(lamp);
          // the lamps show each hit: the one of its fret first, and from there the light runs to both sides
          float walk = 7 * abs(2 * frac(_Clock * 0.35) - 1), lit = 0.45 * exp(-abs(number - walk) * 1.4);
          for (int k = 0; k < 8; k++) { float age = _Hits[k].y; if (_Hits[k].w > 0 && age < 0.6) lit += 1.5 * exp(-abs(abs(number - (_Hits[k].x + 2) * 1.75) - age * 12) * 1.6) * (1 - age / 0.6); }
          float3 c = float3(2.0, 0.65, 0.08) * lit * step(0, number) * step(number, 7) * exp(-pow(length(float2((frac(lamp) - 0.5) * 0.0378, p.y - 0.120)) * 85, 4));
          c += float3(1.4, 0.42, 0.05) * lit * exp(-length(float2((lamp - clamp(number, 0, 7) - 0.5) * 0.0378, p.y - 0.120)) * 130) * front * 1.2; // and on the metal around it
          // the meter gets a needle that moves, on lit paper
          float2 q = p - float2(-0.095, -0.001); float cover = Inside(Box(q, float2(0.031, 0.038)), 0.001) * front;
          float lean = lerp(0.9, -0.9, saturate(0.08 + 0.25 * _Streak + 0.55 * Struck() + 0.15 * _Power + 0.03 * sin(_Clock * 9)));
          float2 h = Turned(q - float2(0, -0.026), -lean); float needle = step(abs(h.x), 0.0012) * step(0, h.y) * step(h.y, 0.050);
          float2 a = q - float2(0, -0.026); float around = atan2(a.x, a.y), far = length(a);
          float scale = step(abs(far - 0.050), 0.0012) * step(abs(around), 0.95) + step(abs(far - 0.046), 0.004) * step(0.86, frac(around * 5 + 0.43)) * step(abs(around), 0.95);
          float red = step(abs(far - 0.054), 0.003) * step(0.45, around) * step(around, 0.95);
          float3 paper = float3(0.95, 0.72, 0.36) * (0.75 + 0.3 * _Pulse) * (1 - saturate(scale + needle) * 0.95); paper = lerp(paper, float3(1.0, 0.06, 0.03), red);
          c += paper * cover + float3(0.9, 0.5, 0.15) * exp(-max(Box(q, float2(0.031, 0.038)), 0) * 45) * 0.35 * (0.7 + 0.5 * Struck()) * front * (1 - cover);
          // current in the metal between the lamps and the pickups
          float wire = exp(-abs(p.y - 0.075 - 0.010 * sin(p.x * 60) * (Noise(float2(p.x * 50, Jump(12))) - 0.5) * 4) * 420) * step(p.x, 0.17) * step(-0.17, p.x);
          c += float3(0.25, 0.75, 1.8) * wire * front * (0.25 + 1.1 * Struck()) * Lively();
          return float4(c, cover);
      }

      // The coffin: something looks out of it.
      float4 Chopula(float2 p, float3 n, float up)
      {
          float2 q = p - float2(0.05, 0); float lid = max(abs(q.x) - 0.205, max(abs(q.y) - 0.140, abs(q.x) * 0.36 + abs(q.y) - 0.158));
          float front = step(0.6, n.z), inside = Inside(lid, 0.004) * front;
          float mist = Clouds(p * 13 + float2(_Clock * 0.12, -_Clock * 0.2), _Simple > 0 ? 2 : 4);
          float3 c = float3(0.55, 0.05, 0.95) * pow(mist * 1.5, 3) * inside * (0.20 + 0.35 * Lively());
          c += float3(1.6, 0.06, 0.10) * exp(-abs(lid) * 260) * front * (0.35 + 0.5 * _Pulse + 0.5 * Struck());
          // it blinks now and then, and looks to and fro
          float blink = 1 - 0.95 * exp(-pow((frac(_Clock * 0.21) - 0.5) * 60, 2)), wide = smoothstep(0.86, 0.90, frac(_Clock / 8)); /* and for a second it stares */ float2 look = float2(0.006 * sin(_Clock * 0.7), 0.003 * sin(_Clock * 1.1));
          for (int k = -1; k <= 1; k += 2)
          {
              float2 e = p - float2(0.055 + k * 0.045, 0.090); e.x *= k; // above the strings
              float slant = e.x * 0.35, open = (0.017 + 0.006 * wide) * blink * saturate(0.6 + Lively() * 0.6), eye = max(abs(e.x) / 0.030, (abs(e.y - slant) + e.x * e.x * 9) / max(open, 1e-4));
              float pupil = Box(e - float2(0, slant) - look, float2(0.0022, 0.011));
              c += (float3(2.4, 0.35, 0.05) * smoothstep(1.05, 0.7, eye) * smoothstep(-0.0005, 0.002, pupil) + float3(1.2, 0.05, 0.03) * exp(-max(eye - 1, 0) * 2.2) * (0.35 + 0.9 * wide) * blink) * (1 + 0.8 * wide) * inside;
          }

          return float4(c, inside * 0.35);
      }

      // Hot coals: they breathe, and every hit is a breath of air on them.
      float4 Fyre(float2 p, float3 n, float up)
      {
          float3 head = float3(1.4, 0.35, 0.04) * pow(Noise(p * 40 + _Clock * 0.5), 4) * step(0.96, p.x) * 1.5;
          float2 q = p * 17; float2 bent = q + 1.2 * float2(Noise(q * 1.3 + 3), Noise(q * 1.3 + 50));
          float crack = pow(1 - abs(2 * Noise(bent) - 1), 9) + 0.6 * pow(1 - abs(2 * Noise(bent * 2.1 + 20) - 1), 10);
          float air = 0.45 + 0.35 * Noise(p * 9 + float2(_Clock * 0.5, 0)) + 0.4 * Lively() + 0.6 * Struck();
          float body = smoothstep(0.24, 0.17, length((p - float2(0.04, 0)) * float2(0.95, 1.05))), middle = 1 - 0.3 * smoothstep(0.16, 0.05, length(p - float2(0.02, 0))); // so that the coal can be seen between the cracks
          float3 c = lerp(float3(1.5, 0.14, 0.02), float3(2.4, 1.2, 0.30), saturate(crack * air - 0.25)) * crack * air * body * 1.4 * middle;
          float tongue = 1 - body, lick = Noise(float2(atan2(p.y, p.x - 0.04) * 5, length(p) * 22 - _Clock * 3.4));
          c += float3(1.8, 0.55, 0.06) * tongue * pow(lick, 3) * (0.6 + 0.6 * Lively()) * 1.3;
          return float4(p.x > 0.25 ? head : c, 0);
      }

      float4 Alive(OnSkin i) : SV_Target
      {
          float2 p = i.p.xy; float3 n = normalize(i.normal); int boss = (int)round(_Boss); float4 c = 0; paint = tex2D(_Main, i.uv).rgb;
          if (boss == KEITH) c = Keith(p, n, i.p.z);
          else if (boss == KICKFLIP) c = Kickflip(p, n, i.p.z);
          else if (boss == LORRAINE) c = Lorraine(p, n, i.p.z);
          else if (boss == FOREMAN) c = Foreman(p, n, i.p.z);
          else if (boss == CHOIRMASTER) c = Choirmaster(p, n, i.p.z);
          else if (boss == GOLDIE) c = Goldie(p, n, i.p.z);
          else if (boss == HEADLINER) c = Headliner(p, n, i.p.z);
          else if (boss == PROTELLO) c = Protello(p, n, i.p.z);
          else if (boss == CHOPULA) c = Chopula(p, n, i.p.z);
          else if (boss == FYRE) c = Fyre(p, n, i.p.z);
          c.rgb += Strings(p) * step(0, n.z);
          return float4(max(c.rgb, 0), saturate(c.a));
      }
      ENDHLSL }
  }
}
