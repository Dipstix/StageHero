// Blue fire along both sides of the lane.
Shader "StageHero/Power/BlueFire/Walls" {
  SubShader { Tags { "Queue" = "Transparent+5" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Up
      #pragma fragment Fire
      #pragma target 4.5
      #include "../Shared/BlueFire.hlsl"

      struct OnWall { float4 at : SV_POSITION; float3 place : TEXCOORD0; nointerpolation float side : TEXCOORD1; };

      OnWall Up(Point i) { OnWall o; o.at = UnityObjectToClipPos(i.at); o.place = i.at.xyz; o.side = i.extra.x; return o; }

      float4 Fire(OnWall i) : SV_Target
      {
          float z = i.place.z, y = i.place.y, along = z + _Scroll * 0.35 + i.side * 50;
          float behind = Front() - z;
          if (behind < 0 || _Power <= 0) return 0;
          float burst = exp(-behind * 0.11) * exp(-_Since * 0.9);
          float high = 0.77 + 0.70 * Noise(float2(along * 0.45, _Clock * 0.8)) + 0.30 * _Pulse + 1.8 * burst;
          high *= smoothstep(-3.5, 1, z) * 0.75 + 0.25;

          // flames: noise that rises, pulled out of shape by slower noise
          float2 p = float2(along * 1.5, y * 1.15 - _Clock * 3.1);
          p.x += (Noise(float2(along * 0.8, y * 0.9 - _Clock * 1.7)) - 0.5) * 1.6;
          float n = Noise(p) * 0.55 + Noise(p * 2.1 + 7) * 0.30 + (_Simple > 0 ? 0.07 : Noise(p * 4.3 + 3) * 0.15);
          float up = y / high;
          float heat = saturate(n * 1.55 - up * 0.95 + 0.18) * smoothstep(1.35, 0.5, up);
          heat = heat * heat * 1.5 + exp(-y * 9) * 0.55;
          float3 c = Burning(heat);

          // lightning that runs along in the fire
          float jump = Jump(11);
          float path = high * 0.55 + (Noise(float2(z * 0.9, jump)) - 0.5) * 0.9 + (Noise(float2(z * 3.1, jump + 30)) - 0.5) * 0.4;
          float alive = step(0.62, Noise(float2(z * 0.13 + jump * 0.7, i.side * 9)));
          c += float3(0.55, 0.85, 1.2) * exp(-abs(y - path) * 30) * alive * 0.9 + float3(0.02, 0.15, 0.6) * exp(-abs(y - path) * 6) * alive * 0.4;

          // once in a bar a big bolt climbs up along each side, first left and then right
          float bar = _Pulses * 0.5 + (i.side > 0 ? 0.5 : 0), age = frac(bar) * 2, head = -3 + 27 * smoothstep(0, 0.45, age);
          float seed = floor(bar) * 7 + i.side + floor(age * 9) * 13;
          float bolt = 0.35 + 1.75 * saturate((z + 3) / 22) + (Noise(float2(z * 0.7, seed)) - 0.5) * 1.5 + (Noise(float2(z * 2.6, seed + 30)) - 0.5) * 0.55;
          float off = abs(y - max(bolt, 0.1)), there = smoothstep(head, head - 1.5, z) * exp(-max(age - 0.4, 0) * 3.5) * (1 - _Calm) * saturate(_Since - 1);
          c += (float3(0.75, 0.95, 1.25) * exp(-off * 20) * 1.5 + float3(0.03, 0.24, 1.0) * exp(-off * 3.5) * 0.65) * there;
          return Solid(c * _Power * lerp(0.8, 0.45, saturate(z / 22)) * smoothstep(-4, -2, z));
      }
      ENDHLSL }
  }
}
