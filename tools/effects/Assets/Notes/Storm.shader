// Bottled lightning. To strum, a round bottle full of coloured light with a dark cork. Without a strum, a white-hot bulb. To tap, a dark plate with lightning only along its edge and across it.
Shader "StageHero/Notes/Storm" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 _Open ("1 for an open note", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+795" }
    HLSLINCLUDE
      #pragma target 4.5
      #pragma multi_compile_local __ ONE_BY_ONE
      #include "../Shared/Note.hlsl"

      // One line of lightning. "across" is how far off its middle we are, and "along" how far down.
      float Bolt(float across, float along, float seed, float wild)
      {
          float bend = (Noise(float2(along * 3.2 + seed * 31, Jump(13) * 1.7 + seed * 7)) - 0.5) * wild;
          bend += (Noise(float2(along * 9 + seed * 17, Jump(17) * 2.3)) - 0.5) * wild * 0.35;
          return abs(across - bend);
      }
    ENDHLSL

    // the light that it throws on the lane, and the sparks behind it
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
          float pool = exp(-max(length(p * float2(0.92, 1)) - (HOPO ? 0.30 : 0.40), 0) * 7.5) * 0.34;
          float back = saturate((p.y - 0.3) / 2.7), wide = 0.24 * (1 - back);
          float tail = exp(-p.x * p.x / max(wide * wide, 1e-4)) * pow(1 - back, 2.2) * step(0.3, p.y) * 0.16;
          float thread = 0;
          for (int n = 0; n < 2; n++)
          {
              float off = Bolt(p.x - (n - 0.5) * 0.22 * (1 - back), p.y, i.own + n * 3.1, 0.42 * saturate(back * 4));
              thread += exp(-off * 42) * pow(1 - back, 1.6) * step(0.3, p.y);
          }
          thread *= 1 - _Open; tail *= 1 - _Open;
          float3 c = PoolLight() * pool + (own * (tail + thread * 0.55) + thread * thread * 0.12) * (HOPO ? 1.4 : 0.6);
          return float4(c * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
      }
      ENDHLSL }

    // the note itself
    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Glass
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Glass(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = OwnColor(i);
          float2 p = InNote(i);
          float face = saturate(dot(n, eye)), edge = pow(1 - face, 2);
          float3 back = reflect(-eye, n);
          float lamp = pow(saturate(dot(back, normalize(float3(-0.35, 0.85, 0.25)))), 26);
          float a = i.around.x, far = i.around.y;

          if (TAP)
          {
              float jitter = (Noise(float2(a * 40, Jump(13) * 1.7 + i.own * 7)) - 0.5) * 0.05 * (1 - FarOff(i));
              i.around.y += i.part > 0.5 ? jitter : 0;
              float lines = i.part < 0.5 ? smoothstep(-0.034, -0.026, i.up) : TapLines(i, p + jitter, 1);
              return float4(0.006 + own * 0.012 + own * lines * 1.1 + lamp * 0.02, 1);
          }

          if (i.part < 0.5) // the foot: the clear colour of the note, with light running round in it, on a dark ring if it is to strum
          {
              float run = Bolt((i.up + 0.01) * 13, a * 14, i.own, 1.1);
              float3 c = own * (0.8 + 0.3 * saturate(n.y)) + own * exp(-run * 5) * 0.5;
              if (STRUM) c = lerp(0.015, c, smoothstep(-0.040, -0.030, i.up));
              return float4(c + lamp * 0.10 + own * edge * 0.25, 1);
          }

          if (HOPO) // white-hot in the middle, and the colour is left where the glass turns away
          {
              float hot = smoothstep(0.24, 0.52, face + 0.25 * smoothstep(0.7, 0.3, far)) * smoothstep(0.050, 0.085, i.up);
              float arc = _Open > 0 ? Bolt(far - 0.45, i.place.x * 1.6, i.own * 9, 0.7) : Bolt((frac(a * 6 + _Clock * 0.1) - 0.5) * far, far * 2.2, i.own * 9 + floor(a * 6 + _Clock * 0.1), 0.35);
              float vein = (exp(-arc * 60) + 0.35 * exp(-arc * 14)) * saturate(1 - FarOff(i) * 2) * smoothstep(0.10, 0.3, far);
              return float4(lerp(own * 1.05, lerp(1.0, own, saturate(vein) * 0.55), hot), 1);
          }

          if (i.part < 1.5) // the glass, full of light in the colour of the note, with the lightning
          {
              float r = length(p), turn = a * 2 * PI, along = saturate((far - 0.50) / 0.43);
              float sparks = 0, halo = 0;
              if (_Open > 0) { float d = Bolt((along - 0.45) * 0.3, i.place.x * 1.3, i.own * 9, 0.26); sparks = exp(-d * 75); halo = exp(-d * 17); }
              else for (int k = 0; k < 6; k++)
              {
                  float at = (k + 0.5 * sin(_Clock * (1.1 + 0.3 * k) + i.own * 40 + k * 2.4)) * (2 * PI / 6) + _Clock * 0.35;
                  float off = turn - at; off -= round(off / (2 * PI)) * 2 * PI;
                  float d = Bolt(off * r, along, k + i.own * 9, 0.13);
                  sparks += exp(-d * 75); halo += exp(-d * 17);
              }

              float3 c = own * (0.72 + 0.34 * saturate(halo * 0.5)) + lerp(own, 1, 0.25) * sparks * 0.55;
              float rim = pow(1 - face, 3) + 0.55 * smoothstep(0.56, 0.48, far);
              c += own * 0.6 * rim;
              // one small window of light on the left shoulder. White is for the notes without a strum, so it stays small
              float2 left = abs(float2(turn - 3.80, far - 0.755)) - float2(0.22, 0.050);
              float window = smoothstep(0.03, 0.0, max(left.x * 0.35, left.y)) * (1 - _Open);
              return float4(max(c, 0) + lerp(own, 1, 0.4) * window * 0.35 + lamp * 0.06, 1);
          }

          // the cork, dark
          float3 cork = 0.030 + 0.035 * smoothstep(0.200, 0.237, i.up);
          return float4(cork * (0.75 + 0.5 * saturate(n.z * 0.6 + n.y * 0.5)) + lamp * 0.05, 1);
      }
      ENDHLSL }
  }
}
