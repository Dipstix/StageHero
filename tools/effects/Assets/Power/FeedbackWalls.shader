// The howl along both sides: a wave that stands in the air like a string, and gets wilder the longer Stage Power is on.
Shader "StageHero/Power/Feedback/Walls" {
  SubShader { Tags { "Queue" = "Transparent+5" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Up
      #pragma fragment Wave
      #pragma target 4.5
      #include "../Shared/Feedback.hlsl"

      struct OnWall { float4 at : SV_POSITION; float3 place : TEXCOORD0; nointerpolation float side : TEXCOORD1; };
      OnWall Up(Point i) { OnWall o; o.at = UnityObjectToClipPos(i.at); o.place = i.at.xyz; o.side = i.extra.x; return o; }

      float4 Wave(OnWall i) : SV_Target
      {
          float z = i.place.z, y = i.place.y, behind = Front() - z;
          if (_Power <= 0 || behind < 0 || z > FAR_END) return 0;
          float burst = exp(-behind * 0.10) * exp(-_Since * 1.0);
          float belly = sin(z * PI / 3.5), wild = 0.42 * Howl() + 0.9 * burst;
          float rough = (Noise(float2(z * 4, _Clock * 7)) - 0.5) * 0.35 * Howl();
          float middle = 1.0, c = 0, fill = 0;
          for (int n = 0; n < 3; n++)
          {
              float swing = cos(_Clock * 6 + n * 0.45 + i.side) * belly * wild * (1 - 0.25 * n) + rough * wild;
              float slope = 1 + 1.5 * abs(cos(z * PI / 3.5)) * wild;
              c += exp(-abs(y - middle - swing) * 24 / slope) / (1 + n * 1.3);
          }

          fill = smoothstep(1.15, 0.2, abs(y - middle) / max(abs(belly) * wild, 0.05)) * 0.12;
          float3 light = HOWL * (c * 0.9 + fill) + float3(0.7, 1, 0.75) * pow(saturate(c * 0.75), 3) * 0.7;
          light += float3(1.0, 0.36, 0.06) * exp(-y * 7) * (0.35 + 0.25 * _Pulse); // the glow of the tubes from below
          return Solid(light * _Power * smoothstep(-4, -2, z) * lerp(0.9, 0.5, saturate(z / 21)));
      }
      ENDHLSL }
  }
}
