// Sparks: first a fountain on each side of the frets, away from the notes, and then some that rise from the fire.
Shader "StageHero/Power/BlueFire/Sparks" {
  SubShader { Tags { "Queue" = "Transparent+7" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Fly
      #pragma fragment Spark
      #pragma target 4.5
      #include "../Shared/BlueFire.hlsl"

      #define FOUNTAIN 76

      struct OnSpark { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float2 bright : TEXCOORD1; };

      // Where a spark is, and how bright.
      float4 Path(int n, float back)
      {
          float2 r = Random2(int2(n, 5)), s = Random2(int2(n, 91));
          if (n < FOUNTAIN)
          {
              float age = _Since - back - r.y * 0.12, lasts = 0.6 + 0.8 * s.y;
              float from = (n & 1) == 0 ? -1 : 1; float3 way = float3(from * (0.4 + r.x * 4.2), 2.5 + 5.5 * s.x, (s.y - 0.25) * 10);
              float slow = (1 - exp(-age * 2.2)) / 2.2;
              float3 at = float3(from * (2.72 + 0.3 * r.y), 0.1, 0) + way * slow - float3(0, 3.2 * age * age, 0);
              return float4(at, age < 0 || at.y < 0 ? 0 : saturate(1 - age / lasts) * 1.6);
          }

          float lives = 0.9 + 0.9 * r.x, turn = _Clock / lives + s.y; int life = (int)floor(turn);
          float2 u = Random2(int2(n, life + 300)), v = Random2(int2(n, life + 700));
          float time = (turn - life) * lives - back, side = (n & 1) == 0 ? -1 : 1;
          float z = -2 + 20 * u.x * u.x;
          float3 at = float3(side * (2.72 + 0.12 * (v.x - 0.5)), 0.1 + (1.2 + 1.3 * u.y) * time, z - time * 1.5);
          at.x += side * (0.35 * time * time + 0.16 * sin(time * 7 + n)); at.z += 0.2 * sin(time * 5 + n * 1.7);
          return float4(at, Lit(z) * step(0, time) * smoothstep(0, 0.1, time) * saturate(1 - time / lives) * 0.9);
      }

      OnSpark Fly(Point i)
      {
          OnSpark o; int n = (int)i.extra.y;
          float4 now = Path(n, 0), old = Path(n, 0.035);
          o.p = i.extra.zw; o.bright = float2(now.w * _Power, Random(n)); o.at = float4(0, 0, -10, 1);
          if (now.w <= 0 || _Power <= 0) return o;
          float3 at = mul(unity_ObjectToWorld, float4(now.xyz, 1)).xyz, before = mul(unity_ObjectToWorld, float4(old.xyz, 1)).xyz;
          float3 way = at - before, eye = normalize(_WorldSpaceCameraPos - at);
          float3 wide = normalize(cross(way + float3(0, 1e-4, 0), eye));
          float size = 0.016 + 0.022 * Random(n + 40);
          at += wide * i.at.x * size + (way * 0.5 + normalize(way + 1e-5) * size) * i.at.y;
          o.at = mul(UNITY_MATRIX_VP, float4(at, 1));
          return o;
      }

      float4 Spark(OnSpark i) : SV_Target
      {
          float glow = saturate(1 - length(i.p)); glow *= glow;
          return Shine(lerp(float3(0.05, 0.30, 1.2), float3(0.9, 1.05, 1.2), glow * (0.5 + 0.5 * i.bright.y)) * glow * i.bright.x * 2.2);
      }
      ENDHLSL }
  }
}
