// A tower for radio at the far end of the lane, so big that the notes come out between its legs. It stands there dark, the signal climbs it
// floor by floor, and then it is on air.
Shader "StageHero/Power/Signal/Tower" {
  Properties { [HideInInspector] _MainTex ("What a picture on a page has to have", 2D) = "white" {} }
  SubShader { Tags { "Queue" = "Transparent+4" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Stand
      #pragma fragment Tower
      #pragma target 4.5
      #pragma multi_compile_local __ ON_PAGE
      #include "../Shared/Signal.hlsl"

      #define HIGH 6.4
      #define FLOORS 8.5

      OnCard Stand(FarPoint i) { return Far(i, float2(3.8, 8.4), 0); }

      float Leg(float y) { return 2.62 * exp(-y * 0.52) + 0.12; }

      float4 Tower(OnCard i) : SV_Target
      {
          float2 p = i.p; float x = abs(p.x), wide = Leg(p.y), fine = max(fwidth(p.y), 0.004);
          float thick = max(0.050, fine), soft = max(fine, 0.012), here = _Power * smoothstep(0, 0.12, p.y);
          // the frame: two rods on each side, crossed ones between them, and an arch over the lane
          float floor0 = FLOORS * pow(max(p.y - 1.3, 0) / HIGH, 0.86) + 0.001, v = frac(floor0);
          float slant = 1 / sqrt(1 + 1.8 * exp(-p.y));
          float inside = step(x, wide) * step(1.3, p.y) * step(p.y, HIGH);
          float rod = abs(x - wide) * slant - thick, thin = abs(x - wide * 0.84) * slant - thick * 0.55;
          float cross0 = abs(x / wide - abs(2 * v - 1)) * wide * 0.7 - thick * 0.6, step0 = min(v, 1 - v) * 0.8 - thick * 0.6;
          float2 q = float2(x / 1.95, p.y / 1.25);
          float arch = p.y < 1.35 ? abs(length(q) - 1) * 1.3 - thick * 0.8 : 1;
          float beams = min(min(rod, thin), arch);
          if (inside > 0) beams = min(beams, min(cross0, step0));
          float solid = smoothstep(soft, -soft, beams) * smoothstep(HIGH + 0.03, HIGH - 0.03, p.y), halo = exp(-max(beams, 0) * 9) * smoothstep(HIGH + 0.4, HIGH - 0.4, p.y);

          // the signal comes to one floor after the other, in about two beats, and each of them flashes up once
          float climbed = (_Since - 0.30) * 9.5, own = p.y < 1.3 ? 0 : floor(floor0) + 1, lit = saturate((climbed - own) * 4);
          float fresh = lit * exp(-max(climbed - own, 0) * 0.75) * (1 - _Calm);
          float beat = exp(-abs(p.y - frac(_Pulses) * 9) * 1.3) * (1 - _Calm); // and later a bit of it climbs on each beat
          float3 paint = SignalColor(p.y / HIGH * 0.95) * (0.62 + 0.65 * beat) + float3(0.8, 0.95, 1.1) * fresh * 0.8;
          float round = 0.55 + 0.45 * saturate(1 + beams / thick * 0.8); // a rod is darker at its sides
          float3 c = lerp(float3(0.010, 0.016, 0.030), paint * round, lit) * solid;
          c += paint * halo * (1 - solid) * smoothstep(-0.2, 1.4, climbed - floor0) * 0.16; // its glow has no floors

          // nobody shines through it: the air in it is dark, and so is a seam around it
          float dark = smoothstep(HIGH + 0.25, HIGH - 0.5, p.y) * (p.y < 1.25 && length(q) < 1 ? 0.6 * smoothstep(0.80, 1, length(q)) : 1);
          float cover = max(solid, dark * (x < wide ? 0.97 : 0.97 * exp(-(x - wide) * (x - wide) * 14)));

          // the lamp on top, and the waves from it to both sides
          float2 tip = p - float2(0, HIGH + 0.12); float far = length(tip), air = saturate((_Since - 1.3) * 5), first = exp(-max(_Since - 1.3, 0) * 2.5) * air * (1 - _Calm);
          c += float3(1.1, 0.50, 0.16) * (exp(-far * far * 45) * 2.0 + exp(-far * 3.2) * (0.35 + 0.35 * _Pulse + 0.8 * first)) * air;
          float sides = smoothstep(0.50, 0.80, abs(tip.x) / max(far, 1e-3)), waves = 0;
          for (int n = 0; n < 3; n++)
          {
              float age = (n + (_Calm > 0 ? 0.5 : frac(_Pulses))) / 3;
              waves += smoothstep(0.075 + soft, 0.075 - soft, abs(far - 0.40 - 2.3 * age)) * (1 - age) * smoothstep(0, 0.12, age);
          }

          c += lerp(float3(1.1, 0.48, 0.14), float3(0.2, 0.65, 1.3), saturate(far * 0.45)) * waves * sides * air * 0.9;
          cover = max(cover, saturate(waves * sides * air * 0.8));
          float edge = smoothstep(3.8, 3.4, x) * smoothstep(8.4, 8.0, p.y);
          return float4(c, cover) * edge * here;
      }
      ENDHLSL }
  }
}
