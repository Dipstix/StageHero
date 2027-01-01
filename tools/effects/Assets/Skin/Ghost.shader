// A hand of mist, with threads of light that drift through it.
Shader "StageHero/Skin/Ghost"
{
  SubShader { Tags { "Queue" = "Transparent+11" }
    Pass { ZWrite Off ZTest LEqual Offset -1, -1 Cull Back Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Skin.hlsl"

      OnSkin Place(Skin i) { return OnHand(i, 0.0010); }

      float4 Seen(OnSkin i) : SV_Target
      {
          float3 place = OnFinger(i);
          float rim = Rim(i);
          float a = Over3(place, 75, 0.045), b = Over3(place + 7, 150, 0.08), threads = pow(saturate(1 - abs(a * 2 - 1) * 3.2), 2) + 0.6 * pow(saturate(1 - abs(b * 2 - 1) * 3.0), 2);
          float3 mist = Step3(float3(0.03, 0.42, 0.14), float3(0.28, 0.05, 0.70), float3(0.10, 0.45, 0.60)), light = Step3(float3(0.80, 1.60, 0.85), float3(1.25, 0.90, 1.65), float3(1.00, 1.45, 1.55));
          float3 c = mist * (0.15 + 0.5 * a) + light * (pow(rim, 3) * 0.8 + threads * 0.55 * i.near_.x);
          return float4(c, 0.78) * smoothstep(0.03, 0.5, i.near_.x);
      }
      ENDHLSL }
  }
}
