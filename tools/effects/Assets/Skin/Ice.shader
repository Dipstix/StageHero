// A hand that freezes over: white frost in the pattern of ferns, clear ice in between, and glitter.
Shader "StageHero/Skin/Ice"
{
  SubShader { Tags { "Queue" = "Transparent+11" }
    Pass { ZWrite Off ZTest LEqual Offset -1, -1 Cull Back Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Skin.hlsl"

      OnSkin Place(Skin i) { return OnHand(i, 0.0022); }

      float4 Seen(OnSkin i) : SV_Target
      {
          float3 place = OnFinger(i);
          float rim = Rim(i); float2 f = Cells(place * 130), g = Cells(place * 330);
          float seams = smoothstep(0.16, 0.02, f.y - f.x), fine = smoothstep(0.22, 0.04, g.y - g.x);
          float3 deep = Step3(float3(0.06, 0.24, 0.48), float3(0.00, 0.28, 0.36), float3(0.18, 0.06, 0.55)), clear = Step3(float3(0.60, 0.95, 1.25), float3(0.20, 1.05, 0.95), float3(0.80, 0.50, 1.45));
          float glitter = step(0.985, Random(int3(floor(place * 700)))) * pow(saturate(sin(_Clock * 3 + Random(int3(floor(place.zxy * 700))) * 40)), 6);
          float white = saturate(seams * 0.75 + fine * 0.35 + pow(rim, 2) * 0.9);
          float3 c = deep * 0.55 + clear * white * 0.75 + (clear + 0.5) * glitter * 1.5;
          float on = smoothstep(0.05, 0.45, i.near_.x - 0.35 * Noise(place * 60));
          return float4(c, 0.60 + 0.3 * white) * on;
      }
      ENDHLSL }
  }
}
