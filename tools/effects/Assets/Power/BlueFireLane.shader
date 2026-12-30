// The lane under the blue static fire: the wave that runs up it, and then the light of the fire from both sides.
Shader "StageHero/Power/BlueFire/Lane" {
  SubShader { Tags { "Queue" = "Geometry+792" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      Stencil { Ref 1 Comp NotEqual Pass Keep }
      HLSLPROGRAM
      #pragma vertex LaneCorner
      #pragma fragment Fire
      #pragma target 4.5
      #include "../Shared/BlueFire.hlsl"

      float4 Fire(OnLane i) : SV_Target
      {
          float2 g = float2(i.place.x, i.place.z + _Scroll);
          float side = HALF_LANE - abs(i.place.x), behind = Front() - i.place.z;
          float lick = Noise(float2(g.y * 0.8, _Clock * 2.4)) * 0.6 + Noise(float2(g.y * 2.6 + 9, _Clock * 4)) * 0.4;
          float reach = 0.10 + 0.26 * lick + 0.10 * _Pulse;
          float heat = exp(-side / reach) * (0.62 + 0.2 * _Pulse);
          float3 c = Burning(heat) * Lit(i.place.z) * 0.85;

          // threads of static that creep in from the edges, and stop before the notes get lost in them
          float bend = (Noise(float2(g.y * 1.7, Jump(9))) - 0.5) * 0.9 + (Noise(float2(g.y * 5, Jump(9) + 40)) - 0.5) * 0.35;
          float thread = exp(-abs(side - 0.45 - bend) * 40) * step(0.35, Noise(float2(g.y * 0.4, Jump(4.5) * 3.1)));
          c += float3(0.12, 0.42, 1) * thread * 0.55 * Lit(i.place.z);

          // the wave: dark where the notes are, and bright only at the edges
          float wave = Swell(i.place.x, behind + 0.7 * Noise(float2(i.place.x * 1.6, _Clock * 8)));
          c += (Burning(wave * 0.62) * lerp(0.45, 0.050, smoothstep(0.02, 0.55, side)) + float3(0.25, 0.6, 1.1) * wave * wave * 0.35 * exp(-side * 9)) * _Power * saturate(2 - _Since * 1.4);
          return float4(c * smoothstep(-4, -1, i.place.z) * BesideHole(i), 0);
      }
      ENDHLSL }
  }
}
