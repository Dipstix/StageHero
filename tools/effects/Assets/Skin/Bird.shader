// A hand of molten gold under small feathers, whose edges glow.
Shader "StageHero/Skin/Bird"
{
  SubShader { Tags { "Queue" = "Transparent+11" }
    Pass { ZWrite Off ZTest LEqual Offset -1, -1 Cull Back Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Skin.hlsl"

      OnSkin Place(Skin i) { return OnHand(i, 0.0016); }

      float4 Seen(OnSkin i) : SV_Target
      {
          float3 place = OnFinger(i);
          float rim = Rim(i); float2 f = Cells(place * float3(170, 75, 170)); // small feathers that lie over each other, longer than wide
          float edge = smoothstep(0.20, 0.03, f.y - f.x), shaft = smoothstep(0.30, 0.05, f.x) * 0.7;
          float glow = Over3(place, 70, 0.06);
          float3 deep = Step3(float3(0.75, 0.16, 0.01), float3(0.75, 0.02, 0.01), float3(0.45, 0.03, 0.70)), hot = Step3(float3(1.9, 1.15, 0.35), float3(1.9, 0.65, 0.12), float3(1.9, 1.05, 1.0));
          float3 c = deep * (0.35 + 0.8 * glow + pow(rim, 1.5)) + hot * (edge * (0.35 + 0.9 * glow) + shaft * 0.35 + pow(rim, 4) * 0.8);
          return float4(c, 0.55) * i.near_.x * (0.55 + 0.45 * i.near_.y);
      }
      ENDHLSL }
  }
}
