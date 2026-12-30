// The lane under the signal: it runs away from the player, and what the tower answers comes back over it.
Shader "StageHero/Power/Signal/Lane" {
  SubShader { Tags { "Queue" = "Geometry+792" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Floor
      #pragma target 4.5
      #include "../Shared/Signal.hlsl"

      float4 Floor(OnLane i) : SV_Target
      {
          float x = i.place.x, z = i.place.z, side = HALF_LANE - abs(x), behind = Front() - z;
          float middle = smoothstep(0.25, 1.1, side);
          // the bars lie on the floor too, short enough for the notes
          float at = z / 0.62; int bar = (int)floor(at);
          float reach = 0.06 + 0.30 * Loud(bar), across = abs(frac(at) - 0.5) * 0.62;
          float solid = smoothstep(0.17, 0.12, across) * smoothstep(reach + 0.03, reach - 0.03, side);
          float3 c = SignalColor(0.8 * (1 - side / reach)) * (solid * 0.34 * (1 - 0.7 * side / reach) ) * Lit(z) + float3(0.03, 0.42, 1.25) * exp(-side * 5) * (0.22 + 0.2 * _Pulse) * Lit(z);

          // what the tower says runs under the notes, bright only at the edges
          for (int n = 0; n < 2; n++)
          {
              float2 answer = Answer(n); float off = (z + 0.75 * abs(x) - answer.x) / 2.6;
              c += SignalColor(saturate(z / FAR_END)) * exp(-off * off) * answer.y * lerp(0.35, 0.035, middle);
          }

          // the shout at the start, wider where it is loud
          float wave = Swell(x, behind) * (0.75 + 0.25 * cos(x * PI * 2));
          c += (float3(0.04, 0.40, 1.1) * wave * lerp(0.6, 0.075, smoothstep(0.02, 0.55, side)) + float3(0.4, 0.8, 1.2) * wave * wave * 0.35 * exp(-side * 9)) * _Power * saturate(2 - _Since * 1.4);
          return float4(c * smoothstep(-4, -1, z) * BesideHole(i), 0);
      }
      ENDHLSL }
  }
}
