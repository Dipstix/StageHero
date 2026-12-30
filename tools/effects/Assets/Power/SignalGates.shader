// The answers of the tower: arches in the shape of a sound that come down the lane, one for every second beat.
Shader "StageHero/Power/Signal/Gates" {
  SubShader { Tags { "Queue" = "Geometry+793" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Stand
      #pragma fragment Arch
      #pragma target 4.5
      #include "../Shared/Signal.hlsl"

      struct OnGate { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float2 how : TEXCOORD1; };

      OnGate Stand(Point i)
      {
          OnGate o; float2 answer = Answer((int)i.extra.y);
          float bright = answer.y * smoothstep(-2, 3, answer.x);
          o.p = float2(i.at.x * 3.7, (i.at.y + 1) * 1.7); o.how = float2(bright, saturate(answer.x / FAR_END));
          o.at = bright > 0.001 ? UnityObjectToClipPos(float4(o.p, answer.x, 1)) : float4(0, 0, -10, 1);
          return o;
      }

      float4 Arch(OnGate i) : SV_Target
      {
          float2 p = float2(i.p.x / 2.85, i.p.y / 2.2); float turn = atan2(p.y, p.x), far = length(p);
          float swing = 0.09 * sin(turn * 34 + _Clock * 9) * pow(0.5 + 0.5 * sin(turn * 5 - 0.6), 2) * smoothstep(0.1, 0.7, sin(turn));
          float off = abs(far - 1 - swing), slope = 1 + 14 * abs(swing);
          float3 c = SignalColor(i.how.y) * (exp(-off * 60 / slope) * 1.1 + exp(-off * 11) * 0.22) + 0.4 * exp(-off * 110 / slope);
          return Shine(c * i.how.x * 0.48 * smoothstep(0, 0.06, p.y) * smoothstep(3.7, 3.2, abs(i.p.x)) * smoothstep(3.4, 3.0, i.p.y));
      }
      ENDHLSL }
  }
}
