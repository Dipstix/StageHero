// The sound itself, as bars of light along both sides of the lane.
Shader "StageHero/Power/Signal/Walls" {
  SubShader { Tags { "Queue" = "Transparent+5" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Up
      #pragma fragment Bars
      #pragma target 4.5
      #include "../Shared/Signal.hlsl"

      struct OnWall { float4 at : SV_POSITION; float3 place : TEXCOORD0; };
      OnWall Up(Point i) { OnWall o; o.at = UnityObjectToClipPos(i.at); o.place = i.at.xyz; return o; }

      float4 Bars(OnWall i) : SV_Target
      {
          float z = i.place.z, y = i.place.y, behind = Front() - z;
          if (_Power <= 0 || behind < 0 || z > FAR_END) return 0;
          float at = z / 0.62; int bar = (int)floor(at);
          float burst = exp(-max(behind - 1, 0) * 0.16) * exp(-_Since * 1.1);
          float high = (Loud(bar) * 1.7 + 1.5 * burst) * smoothstep(0, 1.5, behind);
          // a bar with a round top
          float2 q = float2((frac(at) - 0.5) * 0.62, max(y - high, 0));
          float off = length(q) - 0.15, soft = max(fwidth(z) * 0.7, 0.03);
          float solid = smoothstep(soft, -soft, off), halo = exp(-max(off, 0) * 7) * 0.22;
          float part = y / max(high + 0.15, 0.4); // blue at the bottom, and its tip is as orange as the bar is loud
          float3 c = SignalColor(part * (0.62 + 0.5 * saturate(high))) * (solid * (0.50 + 0.75 * saturate(part)) + halo);
          c += float3(1.1, 0.75, 0.45) * solid * smoothstep(0.30, 0, high - y) * 0.35;
          return Solid(c * _Power * smoothstep(-4, -2, z) * lerp(0.85, 0.6, saturate(z / 21)));
      }
      ENDHLSL }
  }
}
