// What is behind the highway in the window of the shop: a dark hall with two slow beams of light in the haze, and the heads of the front rows.
Shader "StageHero/Shop/Backdrop" {
  SubShader { Tags { "Queue" = "Background" }
    Pass { ZWrite Off ZTest Always Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Hall
      #pragma target 4.5
      #include "../Shared/Stage.hlsl"
      struct Seen { float4 at : SV_POSITION; float2 p : TEXCOORD0; };

      Seen Whole(float4 extra : TANGENT) // the whole picture, wherever the camera is
      {
          Seen o; o.p = extra.zw; o.at = float4(extra.z, extra.w * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE == 1 ? 0.0001 : 0.9999, 1);
          return o;
      }

      float Row(float2 p, float size, int row) // heads next to each other, some with an arm up
      {
          float x = p.x / size + row * 0.37; int who = (int)floor(x);
          float2 r = Random2(int2(who, row + 3)), q = float2((frac(x) - 0.5) * size, p.y - (r.x - 0.5) * size * 0.5 - 0.012 * _Pulse * r.y);
          float head = length(q * float2(1.15, 1)) - size * 0.27;
          float body = max(abs(q.x) - size * 0.46, q.y + size * 0.30);
          float arm = r.y > 0.62 ? max(abs(q.x - size * 0.36 - q.y * 0.16) - size * 0.075, abs(q.y - size * 0.25) - size * 0.75) : 1;
          return min(min(head, body), arm);
      }

      float4 Hall(Seen i) : SV_Target
      {
          float2 p = float2(i.p.x * 1.42, i.p.y);
          float3 c = lerp(float3(0.0015, 0.002, 0.005), float3(0.004, 0.005, 0.014), saturate(p.y * 0.5 + 0.5));
          float haze = 0.45 + 0.8 * Clouds(p * 1.4 + float2(_Clock * 0.05, 0), 3);
          for (int b = 0; b < 4; b++)
          {
              float2 q = p - float2((b - 1.5) * 0.95, 1.5);
              float lean = (b < 2 ? 0.30 : -0.30) + 0.22 * sin(_Clock * 0.23 + b * 1.9), off = q.x - q.y * lean;
              float wide = 0.05 + 0.13 * -q.y;
              float3 own = b == 0 || b == 3 ? float3(0.05, 0.16, 0.42) : float3(0.22, 0.08, 0.36);
              c += own * exp(-off * off / (wide * wide)) * exp(q.y * 0.65) * haze * 0.30;
          }

          float back = Row(p - float2(0, -0.40), 0.17, 0), front = Row(p - float2(0, -0.80), 0.27, 1);
          c = lerp(c, float3(0.003, 0.004, 0.010), smoothstep(0.012, -0.004, back) * 0.85);
          c = lerp(c, float3(0.0008, 0.001, 0.003), smoothstep(0.012, -0.004, front) * 0.95);
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
