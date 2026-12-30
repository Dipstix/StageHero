// Old picks of pearly celluloid. The pearl moves as they come closer, their edges are worn white, and the string that they lie on swings behind them.
Shader "StageHero/Notes/Picks" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+795" }
    HLSLINCLUDE
      #pragma target 4.5
      #pragma multi_compile_local __ ONE_BY_ONE
      #include "../Shared/Note.hlsl"
    ENDHLSL

    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex Behind
      #pragma fragment Glow
      OnNote Behind(NoteCorner corner) { return Placed(corner, true); }
      float4 Glow(OnNote i) : SV_Target
      {
          float2 p = i.place.xz;
          float3 own = NoteColor(_Color);
          float pool = exp(-dot(p, p) * 5.5) * 0.24;
          // the string is seen twice while it swings: that is how it looks to the eye
          float back = saturate((p.y - 0.30) / 2.6), wide = 0.085 * sin(back * PI) * (0.75 + 0.25 * sin(_Clock * 43 + i.own * 30));
          float two = exp(-abs(abs(p.x) - wide) * 60) + 0.25 * step(abs(p.x), wide) + 0.25 * exp(-abs(p.x) * 14);
          float3 c = own * (pool + two * 0.42 * pow(1 - back, 1.3) * step(0.30, p.y));
          return float4(c * (_Kind == 1 ? 1.25 : 1) * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
      }
      ENDHLSL }

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Pick
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Pick(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = NoteColor(_Color);
          float2 p = i.place.xz;
          bool strum = _Kind < 0.5, tap = _Kind > 1.5;
          float lamp = pow(saturate(dot(reflect(-eye, n), normalize(float3(-0.35, 0.85, 0.25)))), 20);

          // pearl: three or four wide, soft bands that wander across it as it comes nearer, and are bent by the sheets in the plastic
          float2 q = p * float2(4.2, 3.0) + i.own * 31;
          float sheet = Noise(q + 1.3 * Noise(q * 0.8 + 5)), near = i.eye.z;
          float pearl = 0.5 + 0.5 * sin(p.x * 25 + p.y * 17 + sheet * 2.6 + near * 1.1 + i.own * 40);
          pearl = lerp(0.5, pearl * pearl * (3 - 2 * pearl), saturate(1.6 - fwidth(p.x) * 14));
          float glint = pow(0.5 + 0.5 * sin(p.x * 5 - p.y * 8 + sheet * 5 - near * 0.3), 12);
          float scratch = 0;
          for (int k = 0; k < 4; k++)
          {
              float2 r = Random2(int2(k * 5 + (int)(i.own * 90), 3)); float2 s = Turned(p - (r - 0.5) * 0.4, r.x * 6);
              scratch += smoothstep(0.007, 0.002, abs(s.x + s.y * s.y * 0.6)) * step(abs(s.y), 0.06 + 0.12 * r.y);
          }

          if (i.part < 0.5)
          {
              // worn white only here, where the fingers and the strings were, and most at the point
              float high = i.place.y - 0.16 * (p.y + 0.3);
              float worn = smoothstep(0.42 - 0.22 * smoothstep(-0.25, -0.5, p.y), 0.75, Noise(float2(i.around.x * 26, i.own * 50))) * smoothstep(0.004, 0.028, high);
              float3 c = own * (0.74 + 0.35 * saturate(n.y));
              worn = max(worn * 0.8, smoothstep(0.02, 0.10, -p.x - 0.35 * p.y) * smoothstep(0.004, 0.028, high) * 0.9); // one edge is worn more than the others
              c = lerp(c, lerp(own, 0.95, 0.72), worn);
              if (_Kind == 1) c = lerp(c, 0.95, smoothstep(0.024, 0.034, high)); // a white line around a note without a strum
              return float4(c + lamp * 0.12, 1);
          }

          if (i.part < 1.5)
          {
              float3 c = tap ? lerp(0.62, 0.92, pearl) * lerp(1, own, 0.16) : own * (0.42 + 0.56 * pearl) + lerp(own, 1, 0.45) * (0.12 * pearl * pearl + 0.08 * glint);
              float side = smoothstep(0.84, 0.94, i.around.y + 0.05 * Noise(p * 22 + i.own * 60)) * smoothstep(0.02, 0.10, -p.x - 0.35 * p.y); // one edge is worn more than the others
              c = lerp(c, lerp(own, 0.95, 0.72), side * 0.75);
              c = lerp(c, tap ? 0.45 : own * 0.25, saturate(scratch) * 0.6);
              return float4(c + lamp * 0.14, 1);
          }

          // a grip of rubber in the shape of the pick: grey for a strum, white without one, dark to tap, with ridges that the thumb has worn
          float top = smoothstep(0.076, 0.106, i.place.y - 0.16 * (p.y + 0.3)), far = i.around.y;
          float ridge = lerp(0.5, 0.5 + 0.5 * sin(far * 48), saturate(1.2 - fwidth(far) * 9));
          float3 grip = strum ? 0.27 : tap ? 0.012 : 0.90;
          float3 c = lerp(own * (tap ? 0.35 : 0.75), grip * (0.72 + 0.28 * ridge), top) * (0.75 + 0.35 * saturate(n.y + n.z * 0.4));
          return float4(c + lamp * (tap ? 0.12 : 0.10), 1);
      }
      ENDHLSL }
  }
}
