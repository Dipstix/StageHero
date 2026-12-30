// Bottled lightning. Each note is a small round bottle with a cork: lightning in its own colour runs from the neck to the foot, and it leaves sparks behind.
Shader "StageHero/Notes/Storm" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 }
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
          float2 p = i.place.xz;
          float3 own = NoteColor(_Color);
          float pool = exp(-max(length(p * float2(0.92, 1)) - 0.40, 0) * 7.5) * 0.34;
          float back = saturate((p.y - 0.3) / 2.7), wide = 0.24 * (1 - back);
          float tail = exp(-p.x * p.x / max(wide * wide, 1e-4)) * pow(1 - back, 2.2) * step(0.3, p.y) * 0.16;
          float thread = 0;
          for (int n = 0; n < 2; n++)
          {
              float off = Bolt(p.x - (n - 0.5) * 0.22 * (1 - back), p.y, i.own + n * 3.1, 0.42 * saturate(back * 4));
              thread += exp(-off * 42) * pow(1 - back, 1.6) * step(0.3, p.y);
          }
          float3 c = own * (pool + tail + thread * 0.55) + thread * thread * 0.12;
          return float4(c * (_Kind == 1 ? 1.25 : 1) * smoothstep(1, 0.6, abs(p.x)) * smoothstep(-1, -0.6, p.y), 0);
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
          float3 n = normalize(i.normal), eye = normalize(i.eye), own = NoteColor(_Color);
          float edge = pow(1 - saturate(dot(n, eye)), 2);
          float3 back = reflect(-eye, n);
          float lamp = pow(saturate(dot(back, normalize(float3(-0.35, 0.85, 0.25)))), 26) + 0.45 * smoothstep(0.55, 0.75, back.y) * smoothstep(0.35, 0.0, abs(back.x + 0.25));
          float a = i.around.x, far = i.around.y;
          bool strum = _Kind < 0.5, tap = _Kind > 1.5;

          if (i.part < 0.5) // the foot: the clear colour of the note, with light running round in it
          {
              float run = Bolt((i.place.y + 0.01) * 13, a * 14, i.own, 1.1);
              float3 c = own * (0.8 + 0.3 * saturate(n.y)) + own * exp(-run * 5) * 0.7 + exp(-run * 14) * 0.3;
              if (_Kind == 1) c = lerp(c, 0.95, smoothstep(0.030, 0.042, i.place.y)); // a white line around a note without a strum
              return float4(c + lamp * 0.22 + own * edge * 0.25, 1);
          }

          if (i.part < 1.5) // the glass, with the lightning
          {
              float r = length(i.place.xz), turn = a * 2 * PI, along = saturate((far - 0.47) / 0.46);
              float sparks = 0, halo = 0;
              for (int k = 0; k < 6; k++)
              {
                  float at = (k + 0.5 * sin(_Clock * (1.1 + 0.3 * k) + i.own * 40 + k * 2.4)) * (2 * PI / 6) + _Clock * 0.35;
                  float off = turn - at; off -= round(off / (2 * PI)) * 2 * PI;
                  float d = Bolt(off * r, along, k + i.own * 9, 0.13);
                  sparks += exp(-d * 75); halo += exp(-d * 17);
              }

              // dark inside and light at its edges, as glass is, with one sharp window of light on the left shoulder and a thin one on the right
              // To tap, the lightning and the edges of the glass are white.
              float3 c = own * 0.035 + own * 0.95 * saturate(halo * 0.5) + lerp(own, 1, tap ? 1 : 0.55) * sparks * (tap ? 1.5 : 1.1);
              float rim = pow(1 - saturate(dot(n, eye)), 3) + 0.55 * smoothstep(0.56, 0.48, far);
              c += tap ? lerp(own, 1, 0.8) * rim * 1.1 : (own * 0.75 + 0.10) * rim;
              float2 left = abs(float2(turn - 3.80, far - 0.755)) - float2(0.30, 0.075), right = abs(float2(turn - 5.72, far - 0.80)) - float2(0.10, 0.07);
              float window = smoothstep(0.03, 0.0, max(left.x * 0.35, left.y)) * smoothstep(0.018, 0.03, abs(turn - 3.80) * 0.35) + 0.45 * smoothstep(0.03, 0.0, max(right.x * 0.35, right.y));
              return float4(max(c, 0) + window * 0.85 + lamp * 0.10, 1);
          }

          // the cork: grey for a strum, white without one, white with a dark middle to tap
          float top = smoothstep(0.183, 0.237, i.place.y);
          float3 dome = strum ? 0.10 + 0.24 * top : (0.72 + 0.35 * top) * (tap ? smoothstep(0.27, 0.33, far) : 1);
          dome *= strum ? 0.75 + 0.5 * saturate(n.z * 0.6 + n.y * 0.5) : 1;
          dome = lerp(dome, own * 0.8, saturate(1 - (i.place.y - 0.173) / 0.026) * 0.7);
          return float4(dome + lamp * 0.3 + own * edge * 0.3, 1);
      }
      ENDHLSL }
  }
}
