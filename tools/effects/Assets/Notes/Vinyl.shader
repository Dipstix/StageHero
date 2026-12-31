// Records. To strum, one of coloured vinyl with a dark weight on it. Without a strum, a small single with a high white label that glows. To tap, a thin black one with a line and a cross in its colour.
// They spin below two still wedges of light, and the sound that comes out of the groove follows them.
Shader "StageHero/Notes/Vinyl" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 _Open ("1 for an open note", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+795" }
    HLSLINCLUDE
      #pragma target 4.5
      #pragma multi_compile_local __ ONE_BY_ONE
      #include "../Shared/Note.hlsl"
    ENDHLSL

    // the light of the edge on the lane, and the sound behind it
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
          float pool = exp(-max(length(p) - (HOPO ? 0.30 : 0.40), 0) * 9) * 0.30;
          // a line of sound that gets quiet
          float back = saturate((p.y - 0.36) / 2.3), loud = 0.20 * (1 - back) * smoothstep(0, 0.12, back);
          float wave = (sin(p.y * 17 - _Clock * 21) * 0.6 + sin(p.y * 31 + i.own * 40 - _Clock * 33) * 0.4) * loud * (0.7 + 0.5 * _Pulse);
          float slope = 1 + 9 * loud; // it is steep where it is loud, so it needs a wider pen
          float pen = (exp(-abs(p.x - wave) * 46 / slope) + 0.22 * exp(-abs(p.x - wave) * 11)) * (1 - _Open);
          float3 c = PoolLight() * pool + own * pen * 0.55 * pow(1 - back, 1.5) * step(0.36, p.y) * (HOPO ? 1.4 : 0.6);
          return float4(c * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
      }
      ENDHLSL }

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Record
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Record(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = OwnColor(i);
          float2 p = InNote(i); float r = length(p), turn = atan2(p.y, p.x);
          float spin = _Clock * 3.5 + i.own * 9; // about as fast as a single
          // light lies across the grooves as two wedges that stay where they are. The record is not quite flat, so they breathe as it turns
          float warp = 0.10 * sin(turn + spin);
          float wedge = (pow(abs(cos(turn - 0.30 - warp)), 13) + 0.45 * pow(abs(cos(turn - 1.35 + warp)), 40)) * (1 - _Open);
          float fine = saturate(1.2 - fwidth(r) * 90); // from far away the grooves are one grey, or they would flicker
          float grooves = lerp(0.5, 0.5 + 0.5 * sin(r * 520), fine);

          if (TAP)
          {
              float lines = i.part < 0.5 ? smoothstep(-0.034, -0.026, i.up) : TapLines(i, p, 1);
              return float4(0.005 + 0.006 * grooves + own * 0.05 * wedge * grooves + own * lines * 1.1, 1);
          }

          if (i.part < 0.5)
          {
              // the thick edge, with light in it that goes round with the record
              float glint = pow(0.5 + 0.5 * cos(turn * 2 + spin), 8) * (1 - _Open);
              float3 c = own * (0.72 + 0.3 * saturate(n.y)) + own * glint * 0.3;
              if (STRUM) c = lerp(0.015, c, smoothstep(-0.040, -0.030, i.up)); // on a dark ring
              return float4(c, 1);
          }

          if (i.part < 1.5)
          {
              float at = saturate((r - 0.19) / 0.20), gap = smoothstep(0.05, 0.02, abs(at - 0.50));
              float3 vinyl = own * (0.78 + 0.22 * grooves) * (1 - 0.35 * gap);
              vinyl += lerp(own, 1, 0.15) * 0.30 * wedge * (0.55 + 0.45 * grooves);
              return float4(HOPO ? own * 0.9 : vinyl, 1);
          }

          // what is in the middle: a dark weight to strum, and a white label that glows without one. Both have the pin and a mark that goes round
          float2 q = Turned(p, spin);
          if (HOPO)
          {
              float white = smoothstep(0.050, 0.075, i.up), print = smoothstep(0.016, 0.006, abs(r - 0.165)) + smoothstep(0.012, 0.004, abs(r - 0.075)) + step(length(q + float2(0.120, 0)), 0.026);
              float3 label = lerp(1.04, own, 0.8 * saturate(print) * saturate(1 - FarOff(i) * 2) * (1 - _Open));
              label = lerp(label, 0.02, step(r, 0.026) * (1 - _Open));
              return float4(lerp(own, label * (0.86 + 0.16 * saturate(n.y)), white), 1);
          }

          float3 c = 0.030 + 0.030 * smoothstep(0.100, 0.130, i.up);
          c += 0.10 * saturate(smoothstep(0.008, 0.003, abs(r - 0.090)) + step(abs(q.y), 0.011) * step(0.045, q.x) * step(q.x, 0.075)) * fine;
          c = lerp(c, 0.004, step(r, 0.030));
          float lamp = pow(saturate(dot(reflect(-eye, n), normalize(float3(-0.35, 0.85, 0.25)))), 14);
          return float4(c * (0.75 + 0.35 * saturate(n.y)) + lamp * 0.05, 1);
      }
      ENDHLSL }
  }
}
