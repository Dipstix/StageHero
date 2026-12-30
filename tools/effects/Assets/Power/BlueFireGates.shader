// Arches of lightning from one side of the lane to the other, behind the notes. The first one runs up the lane with the wave, and more follow on the beat.
Shader "StageHero/Power/BlueFire/Gates" {
  SubShader { Tags { "Queue" = "Geometry+793" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Stand
      #pragma fragment Arch
      #pragma target 4.5
      #include "../Shared/BlueFire.hlsl"

      struct OnGate { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float2 how : TEXCOORD1; };

      OnGate Stand(Point i)
      {
          OnGate o; int n = (int)i.extra.y;
          float z = Front() - 0.5, bright = _Power * smoothstep(-1, 5, z); // it is born behind the frets
          if (n > 0)
          {
              // one for every second beat, each at its own time
              float age = frac(_Pulses * 0.5 + n * 0.5);
              z = 3 + age * 24; bright = _Power * 0.5 * saturate(_Since - 1.2) * smoothstep(0, 0.12, age) * step(n, 1.5) * (1 - _Calm);
          }

          bright *= smoothstep(21, 9, z);
          o.p = float2(i.at.x * 3.6, (i.at.y + 1) * 1.7); o.how = float2(bright, n);
          o.at = bright > 0.001 ? UnityObjectToClipPos(float4(o.p, z, 1)) : float4(0, 0, -10, 1);
          return o;
      }

      float4 Arch(OnGate i) : SV_Target
      {
          float2 p = float2(i.p.x / 2.72, i.p.y / 2.0);
          float turn = atan2(p.y, p.x), far = length(p), c = 0, halo = 0;
          for (int n = 0; n < 3; n++)
          {
              float jump = Jump(20) + n * 17 + i.how.y * 5;
              float bend = (Noise(float2(turn * 4, jump)) - 0.5) * 0.36 + (Noise(float2(turn * 13, jump + 9)) - 0.5) * 0.15;
              bend *= sin(clamp(turn, 0, PI)) + 0.12;
              float off = abs(far - 1 - bend);
              c += exp(-off * 85); halo += exp(-off * 13);
          }

          float3 light = float3(0.75, 0.95, 1.2) * c * 1.1 + float3(0.02, 0.22, 1) * halo * 0.34;
          return Shine(light * i.how.x * smoothstep(0, 0.05, p.y) * smoothstep(3.6, 2.9, abs(i.p.x)) * smoothstep(3.4, 2.8, i.p.y));
      }
      ENDHLSL }
  }
}
