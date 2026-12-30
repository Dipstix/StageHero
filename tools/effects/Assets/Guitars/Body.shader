// The guitar of a boss in the window of the shop. On stage the game itself lights it, but in the window there are no lamps, so this one brings its own.
Shader "StageHero/Guitars/Body" {
  Properties { _Main ("Colours", 2D) = "white" {} _Glow ("What shines by itself", 2D) = "black" {} }
  SubShader { Tags { "Queue" = "Geometry" }
    Pass { ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Whole
      #pragma fragment Lit
      #pragma target 4.5
      #include "UnityCG.cginc"
      sampler2D _Main, _Glow;

      struct OnBody { float4 at : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float3 eye : TEXCOORD2; };

      OnBody Whole(float4 at : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
      {
          OnBody o; o.at = UnityObjectToClipPos(at); o.uv = uv; o.normal = mul((float3x3)unity_ObjectToWorld, normal);
          o.eye = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, at).xyz; return o;
      }

      float4 Lit(OnBody i, bool front : SV_IsFrontFace) : SV_Target
      {
          float3 n = normalize(i.normal), eye = normalize(i.eye); n = dot(n, eye) < 0 ? -n : n;
          float3 paint = tex2D(_Main, i.uv).rgb, glow = tex2D(_Glow, i.uv).rgb;
          float3 key = normalize(float3(-0.45, 0.65, 0.6)), r = reflect(-eye, n);
          float light = saturate(dot(n, key) * 0.75 + 0.25);
          // two long lamps that the lacquer mirrors, and light from behind on the edges
          float lamp = smoothstep(0.10, 0.0, abs(r.y - 0.52)) * 0.20 + smoothstep(0.05, 0.0, abs(r.y + 0.35)) * 0.07 + pow(saturate(dot(r, key)), 50) * 0.7;
          float rim = pow(1 - saturate(dot(n, eye)), 3);
          float3 c = paint * (0.10 + 1.05 * light * light) + lamp * (0.05 + 0.5 * paint) + rim * float3(0.10, 0.20, 0.42) * (0.5 + 0.5 * n.y) + glow * 1.3;
          return float4(c, 1);
      }
      ENDHLSL }
  }
}
