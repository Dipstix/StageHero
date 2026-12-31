// Old picks. To strum, one of coloured pearl with a dark rubber grip. Without a strum, a small thick one that glows white. To tap, a thin black one with a line and a cross in its colour.
// The pearl moves as they come closer, their edges are worn, and the string that they lie on swings behind them.
Shader "StageHero/Notes/Picks" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 _Open ("1 for an open note", Float) = 0 }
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
          if (TAP) return 0;
          float2 p = InLight(i);
          float3 own = NoteColor(_Color);
          float pool = exp(-dot(p, p) * 5.5) * (HOPO ? 0.34 : 0.24);
          // the string is seen twice while it swings: that is how it looks to the eye
          float back = saturate((p.y - 0.30) / 2.6), wide = 0.085 * sin(back * PI) * (0.75 + 0.25 * sin(_Clock * 43 + i.own * 30));
          float two = (exp(-abs(abs(p.x) - wide) * 60) + 0.25 * step(abs(p.x), wide) + 0.25 * exp(-abs(p.x) * 14)) * (1 - _Open);
          float3 c = PoolLight() * pool + own * two * 0.42 * pow(1 - back, 1.3) * step(0.30, p.y) * (HOPO ? 1.4 : 0.6);
          return float4(c * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
      }
      ENDHLSL }

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Pick
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Pick(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = OwnColor(i);
          float2 p = InNote(i);
          float lamp = pow(saturate(dot(reflect(-eye, n), normalize(float3(-0.35, 0.85, 0.25)))), 20);

          // pearl: three or four wide, soft bands that wander across it as it comes nearer, and are bent by the sheets in the plastic
          float2 q = (_Open > 0 ? i.place.xz : p) * float2(4.2, 3.0) + i.own * 31;
          float sheet = Noise(q + 1.3 * Noise(q * 0.8 + 5)), near = i.eye.z;
          float pearl = 0.5 + 0.5 * sin(q.x * 6 + q.y * 5.7 + sheet * 2.6 + near * 1.1 + i.own * 40);
          pearl = lerp(0.5, pearl * pearl * (3 - 2 * pearl), saturate(1.6 - fwidth(p.x) * 14));

          if (TAP)
          {
              float lines = i.part < 0.5 ? smoothstep(-0.034, -0.026, i.up) : TapLines(i, p + float2(0, _Open > 0 ? 0 : 0.055), _Open > 0 ? 1 : 0.72);
              return float4(0.005 + 0.007 * pearl + own * lines * lerp(1.1, 1.5, FarOff(i)) + lamp * 0.02, 1);
          }

          if (i.part < 0.5)
          {
              float3 c = own * (0.74 + 0.35 * saturate(n.y));
              if (STRUM)
              {
                  // worn paler where the fingers and the strings were, but never white: that is for the notes without a strum
                  float worn = smoothstep(0.42, 0.75, Noise(float2(i.around.x * 26, i.own * 50))) * smoothstep(0.004, 0.028, i.up);
                  c = lerp(c, lerp(own, 0.8, 0.22), worn * 0.8);
                  c = lerp(0.015, c, smoothstep(-0.032, -0.022, i.up)); // on a dark ring
              }
              return float4(c + lamp * 0.06, 1);
          }

          if (i.part < 1.5)
          {
              float scratch = 0;
              for (int k = 0; k < 4; k++)
              {
                  float2 r = Random2(int2(k * 5 + (int)(i.own * 90), 3)); float2 s = Turned(p - (r - 0.5) * 0.4, r.x * 6);
                  scratch += smoothstep(0.007, 0.002, abs(s.x + s.y * s.y * 0.6)) * step(abs(s.y), 0.06 + 0.12 * r.y);
              }
              float glint = pow(0.5 + 0.5 * sin(p.x * 5 - p.y * 8 + sheet * 5 - near * 0.3), 12);
              float3 c = own * (0.72 + 0.34 * pearl) + lerp(own, 1, 0.25) * (0.06 * pearl * pearl + 0.05 * glint);
              c = lerp(c, own * 0.25, saturate(scratch) * 0.6);
              return float4((HOPO ? own * 0.95 : c) + lamp * 0.05, 1);
          }

          // the middle, with ridges that the thumb has worn: dark rubber to strum, and white with light in it without one
          float far = i.around.y, ridge = lerp(0.5, 0.5 + 0.5 * sin(far * 48), saturate(1.2 - fwidth(far) * 9));
          if (HOPO) return float4(lerp(own, lerp(1.0, own, ridge * 0.30 * saturate(1 - FarOff(i) * 2)), smoothstep(0.055, 0.080, i.up)), 1);
          float3 grip = (0.030 + 0.030 * smoothstep(0.076, 0.106, i.up)) * (0.72 + 0.28 * ridge);
          return float4(grip * (0.75 + 0.35 * saturate(n.y + n.z * 0.4)) + lamp * 0.04, 1);
      }
      ENDHLSL }
  }
}
