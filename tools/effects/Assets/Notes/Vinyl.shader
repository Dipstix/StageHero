// Black records with a label and an edge in the colours of the frets. They spin below two still wedges of light, and the sound that comes out of the groove follows them.
Shader "StageHero/Notes/Vinyl" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 }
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
          float2 p = i.place.xz;
          float3 own = NoteColor(_Color);
          float pool = exp(-max(length(p) - 0.40, 0) * 9) * 0.30;
          // a line of sound that gets quiet
          float back = saturate((p.y - 0.36) / 2.3), loud = 0.20 * (1 - back) * smoothstep(0, 0.12, back);
          float wave = (sin(p.y * 17 - _Clock * 21) * 0.6 + sin(p.y * 31 + i.own * 40 - _Clock * 33) * 0.4) * loud * (0.7 + 0.5 * _Pulse);
          float slope = 1 + 9 * loud; // it is steep where it is loud, so it needs a wider pen
          float pen = exp(-abs(p.x - wave) * 46 / slope) + 0.22 * exp(-abs(p.x - wave) * 11);
          float3 c = own * (pool + pen * 0.55 * pow(1 - back, 1.5) * step(0.36, p.y));
          return float4(c * (_Kind == 1 ? 1.25 : 1) * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
      }
      ENDHLSL }

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Record
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Record(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = NoteColor(_Color);
          float2 p = i.place.xz; float r = length(p), turn = atan2(p.y, p.x);
          float spin = _Clock * 3.5 + i.own * 9; // about as fast as a single
          bool strum = _Kind < 0.5, tap = _Kind > 1.5;

          if (i.part < 0.5)
          {
              // the thick edge, with light in it that goes round with the record
              float glint = pow(0.5 + 0.5 * cos(turn * 2 + spin), 8);
              float3 c = own * (0.72 + 0.3 * saturate(n.y)) + own * glint * 0.35 + glint * 0.10;
              if (_Kind == 1) c = lerp(c, 0.95, smoothstep(0.022, 0.031, i.place.y)); // a white line around a note without a strum
              return float4(c, 1);
          }

          if (i.part < 1.5)
          {
              float2 q = Turned(p, spin);
              float at = saturate((r - 0.19) / 0.20), paper = smoothstep(0.196, 0.190, r);
              float fine = saturate(1.2 - fwidth(r) * 90); // from far away the grooves are one grey, or they would flicker
              float grooves = lerp(0.5, 0.5 + 0.5 * sin(r * 520), fine), gap = smoothstep(0.05, 0.02, abs(at - 0.45));
              // light lies across the grooves as two wedges that stay where they are. The record is not quite flat, so they breathe as it turns
              float warp = 0.10 * sin(turn + spin);
              float wedge = pow(abs(cos(turn - 0.30 - warp)), 13) + 0.45 * pow(abs(cos(turn - 1.35 + warp)), 40);
              float3 vinyl = 0.010 + 0.014 * grooves; // black for every way to play it, and in Stage Power
              vinyl *= 1 - 0.6 * gap;
              vinyl += lerp(own, 0.8, 0.6) * 0.36 * wedge * (0.45 + 0.55 * grooves) * (1 - 0.5 * gap);
              // the label in the colour of the fret, or white to tap, with a mark that goes round. It is small, so that at least half of what is seen is black
              float round1 = atan2(q.y, q.x), print = step(abs(abs(round1) - PI), 0.16);
              float3 label = tap ? 0.92 : own * 0.92;
              label = lerp(label, own * 0.12, print * fine);
              return float4(lerp(vinyl, label, paper), 1);
          }

          // what holds it down: grey for a strum, white without one, white with a dark middle to tap. It has the pin, a ring and a mark that goes round
          float top = smoothstep(0.058, 0.082, i.place.y);
          float2 q = Turned(p, spin);
          float3 paper = strum ? 0.30 : 0.92 * (tap ? smoothstep(0.080, 0.092, r) : 1);
          float line0 = smoothstep(0.008, 0.003, abs(r - 0.108)) + step(abs(q.y), 0.011) * step(0.048, q.x) * step(q.x, 0.090) + step(length(q + float2(0.070, 0)), 0.015);
          float3 c = lerp(own * 0.7, paper, top);
          c = lerp(c, strum ? 0.05 : own * 0.75, saturate(line0) * top * (tap ? 0 : 1));
          c = lerp(c, 0.004, step(r, 0.030));
          float lamp = pow(saturate(dot(reflect(-eye, n), normalize(float3(-0.35, 0.85, 0.25)))), 14);
          return float4(c * (0.75 + 0.35 * saturate(n.y)) + lamp * 0.16, 1);
      }
      ENDHLSL }
  }
}
