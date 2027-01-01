// A hand that is made of light from an old screen: pixels that switch on and off.
Shader "StageHero/Skin/Pixel"
{
  SubShader { Tags { "Queue" = "Transparent+11" }
    Pass { ZWrite Off ZTest LEqual Offset -1, -1 Cull Back Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Skin.hlsl"

      OnSkin Place(Skin i) { return OnHand(i, 0.0015); }

      float4 Seen(OnSkin i) : SV_Target
      {
          float3 place = OnFinger(i);
          float3 cell = floor(place / 0.0045); float n = Random(int3(cell) + int3(0, 0, floor(_Clock * 9 + Random(int3(cell.zyx)) * 5))), rim = Rim(i);
          float3 in_ = abs(frac(place / 0.0045) - 0.5) * 2; float edge = smoothstep(1.0, 0.8, max(min(in_.x, in_.y), min(max(in_.x, in_.y), in_.z)));
          float level = floor(saturate(n * 0.75 + rim * 0.6) * 4);
          float3 dark = Step3(float3(0.55, 0.04, 0.00), float3(0.30, 0.00, 0.45), float3(0.00, 0.10, 0.60)), mid = Step3(float3(1.1, 0.30, 0.00), float3(1.0, 0.05, 0.55), float3(0.00, 0.60, 1.1)), hot = Step3(float3(1.5, 1.1, 0.30), float3(1.5, 0.80, 1.0), float3(0.7, 1.5, 1.2));
          float3 c = level < 1 ? 0 : level < 2 ? dark : level < 3 ? mid : hot; float on = step(0.3, i.near_.x);
          return float4(c * lerp(0.55, 1, edge), level < 1 ? 0.15 : 0.75) * on;
      }
      ENDHLSL }
  }
}
