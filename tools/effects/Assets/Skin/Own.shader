// The skin of a hand that burns: embers that crawl over it, and a hot edge.
Shader "StageHero/Skin/Own"
{
  SubShader { Tags { "Queue" = "Transparent+11" }
    Pass { ZWrite Off ZTest LEqual Offset -1, -1 Cull Back Blend One One
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Skin.hlsl"

      OnSkin Place(Skin i) { return OnHand(i, 0.0012); }

      float4 Seen(OnSkin i) : SV_Target
      {
          float3 place = OnFinger(i);
          float rim = Rim(i), a = Over3(place, 95, 0.05), b = Over3(place + 3, 210, 0.11);
          float cracks = pow(saturate(1 - abs(a * 2 - 1) * 2.4), 2) * (0.35 + 0.9 * b), heat = i.near_.x * (0.45 + 0.55 * i.near_.y);
          float3 deep = Step3(float3(1.0, 0.16, 0.01), float3(0.9, 0.02, 0.01), float3(0.02, 0.16, 1.0)), hot = Step3(float3(1.9, 1.0, 0.30), float3(1.8, 0.45, 0.15), float3(0.7, 1.3, 1.9));
          float3 c = deep * (0.22 + 1.1 * pow(rim, 1.6)) + hot * (cracks * 0.9 + pow(rim, 5) * 0.8);
          return float4(c * heat * (1.5 + 0.7 * b), 0);
      }
      ENDHLSL }
  }
}
