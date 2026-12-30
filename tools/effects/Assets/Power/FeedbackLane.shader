// The lane in front of the amplifiers: the bang at the start, the glow of the tubes at the edges, and the sound that rolls down.
Shader "StageHero/Power/Feedback/Lane" {
  SubShader { Tags { "Queue" = "Geometry+792" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Floor
      #pragma target 4.5
      #include "../Shared/Feedback.hlsl"

      float4 Floor(OnLane i) : SV_Target
      {
          float x = i.place.x, z = i.place.z, side = HALF_LANE - abs(x), behind = Front() - z, middle = smoothstep(0.25, 1.1, side);
          // the howl shakes at the edges, and amber light falls on them
          float belly = sin(z * PI / 3.5), swing = 0.24 + 0.16 * Howl() * belly * cos(_Clock * 6);
          float3 c = HOWL * (exp(-abs(side - swing) * 26) * 0.55 + exp(-side * 6) * 0.07) * Lit(z);
          c += float3(1.0, 0.36, 0.06) * exp(-side * 5) * (0.07 + 0.08 * _Pulse) * Lit(z);
          // light from the backline on the far part of the lane
          c += HOWL * 0.022 * smoothstep(12, 21, z) * saturate(_Since * 2 - 1) * _Power * Howl();
          for (int n = 0; n < 2; n++)
          {
              float2 boom = Boom(n); float off = (z + 0.75 * abs(x) - boom.x) / 2.6;
              c += HOWL * exp(-off * off) * boom.y * lerp(0.16, 0.010, smoothstep(0.05, 0.7, side));
          }

          // the bang at the start pushes the air up the lane
          float wave = Swell(x, behind);
          c += (HOWL * wave * lerp(0.50, 0.030, smoothstep(0.02, 0.55, side)) + float3(0.6, 1.0, 0.7) * wave * wave * 0.30 * exp(-side * 9)) * _Power * saturate(2 - _Since * 1.4);
          return float4(c * smoothstep(-4, -1, z) * BesideHole(i), 0);
      }
      ENDHLSL }
  }
}
