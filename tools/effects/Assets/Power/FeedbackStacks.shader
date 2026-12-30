// The backline: three stacks of amplifiers jump up at the far end of the lane, and the outer two look at the player. Their speakers pump, and
// their tubes get hotter and hotter.
Shader "StageHero/Power/Feedback/Stacks" {
  Properties { [HideInInspector] _MainTex ("What a picture on a page has to have", 2D) = "white" {} }
  SubShader { Tags { "Queue" = "Transparent+4" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Stand
      #pragma fragment Amps
      #pragma target 4.5
      #pragma multi_compile_local __ ON_PAGE
      #include "../Shared/Feedback.hlsl"

      static const float3 Eye = float3(0, 5.075, -11.58);  // where the player looks from
      static const float3 Cab = float3(1.04, 1.90, 0.80);  // half of a cabinet with four speakers in two rows of one
      static const float3 Head = float3(0.96, 0.42, 0.52); // half of the amplifier on top of it
      static const float3 Ember = float3(1.2, 0.34, 0.05);
      #define FOOT 0.7

      OnCard Stand(FarPoint i) { return Far(i, float2(3.8, 5.8), FOOT); }

      float Rounded(float2 p, float2 size, float round) { float2 q = abs(p) - size + round; return length(max(q, 0)) + min(max(q.x, q.y), 0) - round; }

      // Where a line of sight comes into a box: how far, and the side that it hits.
      float Into(float3 from, float3 way, float3 size, out float3 side)
      {
          float3 near = (-sign(way) * size - from) / way, far = (sign(way) * size - from) / way;
          float into = max(near.x, max(near.y, near.z)), out0 = min(far.x, min(far.y, far.z));
          side = step(into.xxx, near) * -sign(way);
          return into < out0 && into > 0 ? into : 1e4;
      }

      // The beat for what moves and glows: up quickly but not at once, and down. For a calm player it only breathes, slowly and half as strong.
      float Swell() { return _Calm > 0 ? 0.25 + 0.25 * sin(_Clock * 3) : _Pulse * smoothstep(0, 0.10, frac(_Pulses)); }

      // The front of a cabinet. "q" is a place on it, with 0 in the middle.
      float3 Speakers(float2 q, float soft, float beat)
      {
          float net = 0.80 + 0.20 * sin(q.x * 60) * sin(q.y * 60) * saturate(1 - soft * 25);
          float3 paint = float3(0.022, 0.022, 0.023) * net;
          float frame = Rounded(q, Cab.xy, 0.05);
          paint = lerp(float3(0.050, 0.050, 0.052), paint, smoothstep(-0.07, -0.10, frame));
          q.y = abs(q.y) - 0.95;
          float r = length(q), t = atan2(q.y, q.x), lamp = 0.5 + 0.5 * sin(t + 0.9), size = 0.80;
          float cone = smoothstep(soft, -soft, r - size), out0 = 1 + 0.22 * beat, s = r / out0; // the paper comes out by a fifth on the beat
          float3 paper = float3(0.050, 0.050, 0.052) * (0.35 + 1.0 * lamp) * (0.40 + 0.75 * s / size) * (0.88 + 0.12 * cos(s * 46));
          float cap = 0.26 * out0;
          paper = lerp(paper, float3(0.085, 0.085, 0.090) * (0.25 + 1.6 * pow(saturate(0.5 + dot(q, float2(-0.7, 1.0)) * 2.0), 2)) * (1 + 0.5 * beat), smoothstep(soft, -soft, r - cap));
          paper *= 1 - 0.55 * exp(-pow((s - 0.70) * 14, 2)) - 0.45 * exp(-pow((r - cap) * 16, 2)); // the soft ring around the paper, and the seam of the cap
          paper += HOWL * 0.65 * beat * (0.25 * smoothstep(size, 0.2, r) + 0.75 * smoothstep(cap + 0.10, 0, r)); // the howl shines through the paper
          paint = lerp(paint, paper, cone);
          paint += float3(0.36, 0.37, 0.38) * exp(-abs(r - size) / max(0.020, soft * 0.8)) * (0.45 + 0.55 * lamp); // a thin rim of metal
          return paint;
      }

      // The front of the amplifier: tubes behind a window, and all of its knobs are turned up.
      float3 Tubes0(float2 q, float soft, float heat)
      {
          float box = Rounded(q, Head.xy, 0.05);
          float3 paint = lerp(float3(0.060, 0.060, 0.062), float3(0.020, 0.020, 0.021), smoothstep(-0.03, -0.06, box));
          float2 g = float2(q.x, q.y - 0.10); float window = smoothstep(soft, -soft, Rounded(g, float2(0.82, 0.21), 0.05));
          float at = g.x / 0.27, tube = exp(-pow((frac(at) - 0.5) * 4.2, 2)) * smoothstep(0.24, 0.05, abs(g.y)), flick = 0.85 + 0.15 * Noise(float2(floor(at) * 7, _Clock * 3));
          paint = lerp(paint, float3(0.05, 0.012, 0.004) + (Ember * tube + float3(0.9, 0.7, 0.4) * pow(tube, 4)) * heat * flick, window);
          float2 k = float2((frac(q.x / 0.26) - 0.5) * 0.26, q.y + 0.25); float knob = length(k);
          if (abs(q.x) < 0.78) paint = lerp(paint, float3(0.32, 0.30, 0.24) * step(0.018, abs(k.x - k.y) + 9 * step(k.x + k.y, 0)), smoothstep(soft, -soft, knob - 0.075));
          return paint;
      }

      // What is seen at a place of the card, and if it is solid.
      float4 See(float2 p, float soft)
      {
          float3 way = float3(p, FAR_END) - Eye, c = 0; float nearest = 1e4; float beat = Swell();
          float heat = (0.40 + 0.75 * saturate(_Since / 6)) * (0.85 + 0.35 * beat);
          for (int n = -1; n <= 1; n++)
          {
              float time = _Since - 0.35 - 0.16 * abs(n);
              if (time <= 0) continue;
              // they come out of the floor too fast, and settle. On the beat they jump
              float up = -5.4 * exp(-time * 8) * cos(time * 9) + 0.28 * beat * (1 - _Calm);
              float turn = n * 0.44; // 25 degrees
              float3 from = Eye - float3(n * 2.42, up, FAR_END + (n == 0 ? 1.25 : 0.95)), to = way;
              from.xz = Turned(from.xz, turn); to.xz = Turned(to.xz, turn);
              for (int part = 0; part < 2; part++)
              {
                  float3 size = part == 0 ? Cab : Head, middle = float3(0, part == 0 ? Cab.y : 2 * Cab.y + Head.y + 0.03, part == 0 ? 0 : -0.12), side;
                  float far = Into(from - middle, to, size, side);
                  if (far >= nearest) continue;
                  float3 q = from - middle + to * far;
                  if (q.y + middle.y + up < -0.02) continue; // still under the floor
                  nearest = far;
                  if (side.z < 0) c = part == 0 ? Speakers(q.xy, soft, beat) : Tubes0(q.xy, soft, heat);
                  else if (side.y > 0) c = float3(0.030, 0.030, 0.031) + (part == 0 ? Ember * 0.30 * heat * exp(-abs(q.z + 0.65) * 3) : Ember * 0.05 * heat);
                  else
                  {
                      // its side: black leather, metal corners and a handle
                      float2 s = float2(q.z, q.y); float rim = Rounded(s, size.zy, 0.04);
                      c = float3(0.020, 0.020, 0.022) * (0.7 + 0.6 * Noise(s * 26)) * (0.6 + 0.4 * smoothstep(size.z, -size.z, s.x));
                      c += float3(0.10, 0.10, 0.105) * exp(-abs(rim + 0.03) / 0.030) * 0.9;
                      if (part == 0) c = lerp(c, 0.002, smoothstep(soft, -soft, Rounded(s - float2(0, 0.55), float2(0.26, 0.12), 0.06)));
                  }

                  if (part == 0) c += Ember * 0.12 * heat * exp((q.y - Cab.y) * 3.2) * (side.z < 0 ? 1 : 0.3); // light of the tubes on what is below them
                  c *= 0.45 + 0.55 * smoothstep(-0.2, 1.3, q.y + middle.y); // and it is dark at the floor
              }
          }

          return float4(c, nearest < 1e4 ? 1 : 0);
      }

      float4 Amps(OnCard i) : SV_Target
      {
          float soft = max(fwidth(i.p.y), 0.004); float2 dx = ddx(i.p), dy = ddy(i.p); float4 seen = 0;
          int many = _Simple > 0 ? 1 : 4;
          for (int n = 0; n < many; n++) seen += See(i.p + (many == 1 ? 0 : dx * ((n & 1) - 0.5) * 0.5 + dy * ((n >> 1) - 0.5) * 0.5), soft) / many;

          // the light of the howl behind them, and their shadow on the floor
          float2 b = float2(i.p.x / 3.4, (i.p.y - 1.8) / 2.6);
          float3 back = HOWL * exp(-dot(b, b) * 3.2) * 0.22 * Howl() * saturate(_Since * 2 - 1) * smoothstep(-0.2, 0.6, i.p.y);
          float shadow = 0.75 * saturate(_Since * 3 - 1) * smoothstep(3.75, 2.6, abs(i.p.x)) * smoothstep(-FOOT, -0.05, i.p.y) * smoothstep(0.9, 0.0, i.p.y);
          float3 c = seen.rgb + (back + Ember * 0.035 * shadow * (0.5 + _Pulse)) * (1 - seen.a);
          float cover = max(seen.a, saturate(max(shadow, max(back.r, max(back.g, back.b)))) * (1 - seen.a));
          float edge = smoothstep(3.8, 3.5, abs(i.p.x)) * smoothstep(5.8, 5.2, i.p.y);
          return float4(c, cover) * edge * _Power;
      }
      ENDHLSL }
  }
}
