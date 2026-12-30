// Air that the speakers push down the lane: soft double arches.
Shader "StageHero/Power/Feedback/Gates" {
  SubShader { Tags { "Queue" = "Geometry+793" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Stand
      #pragma fragment Arch
      #pragma target 4.5
      #include "../Shared/Feedback.hlsl"

      struct OnGate { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float bright : TEXCOORD1; };

      OnGate Stand(Point i)
      {
          OnGate o; float2 boom = Boom((int)i.extra.y);
          o.bright = boom.y * smoothstep(-2, 3, boom.x); o.p = float2(i.at.x * 3.7, (i.at.y + 1) * 1.7);
          o.at = o.bright > 0.001 ? UnityObjectToClipPos(float4(o.p, boom.x, 1)) : float4(0, 0, -10, 1);
          return o;
      }

      float4 Arch(OnGate i) : SV_Target
      {
          float2 p = float2(i.p.x / 2.8, i.p.y / 2.1); float far = length(p), turn = atan2(p.y, p.x);
          far += 0.03 * (Noise(float2(turn * 9, _Clock * 6)) - 0.5);
          float c = exp(-pow((far - 1) * 26, 2)) + 0.45 * exp(-pow((far - 0.90) * 32, 2)) + 0.22 * exp(-abs(far - 0.97) * 9);
          return Shine(HOWL * c * i.bright * 0.42 * smoothstep(0, 0.1, p.y) * smoothstep(3.7, 3.2, abs(i.p.x)) * smoothstep(3.4, 3.0, i.p.y));
      }
      ENDHLSL }
  }
}
