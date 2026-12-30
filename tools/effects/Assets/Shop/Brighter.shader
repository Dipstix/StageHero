// For the small pictures in the list of the shop: the same picture, with more light in its dark parts, so that it can be seen when it is small.
Shader "StageHero/Shop/Brighter" {
  Properties { _MainTex ("The picture", 2D) = "black" {} }
  SubShader {
    Pass { ZWrite Off ZTest Always Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Light
      #pragma target 4.5
      Texture2D _MainTex; SamplerState sampler_MainTex;
      struct Seen { float4 at : SV_POSITION; float2 p : TEXCOORD0; };

      Seen Whole(float4 at : POSITION, float2 p : TEXCOORD0)
      {
          Seen o; o.p = p; o.at = float4(p.x * 2 - 1, 1 - p.y * 2, 0.5, 1);
          return o;
      }

      float4 Light(Seen i) : SV_Target
      {
          float3 c = _MainTex.SampleLevel(sampler_MainTex, i.p, 0).rgb;
          float most = max(max(c.r, c.g), c.b);
          return float4(c * lerp(2.1, 1, saturate(most)), 1); // the brightest stays as it is, and no colour changes
      }
      ENDHLSL }
  }
}
