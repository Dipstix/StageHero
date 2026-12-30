// The highway in the test pictures. It is not a part of the mod.
Shader "Preview/Things" {
  Properties { _MainTex("Picture", 2D) = "white" {} _Tint("Tint", Color) = (1,1,1,1) _Shade("Shade", Float) = 1 _Mark("Mark", Float) = 0 _Comp("Comp", Float) = 8 _Op("Op", Float) = 0 _Mask("Mask", Float) = 15 _Write("Write", Float) = 1 }
  SubShader { Pass { ZWrite [_Write] ColorMask [_Mask] Cull Back
      Stencil { Ref [_Mark] Comp [_Comp] Pass [_Op] }
      HLSLPROGRAM
      #pragma vertex v
      #pragma fragment f
      #include "UnityCG.cginc"
      sampler2D _MainTex; float4 _Tint; float _Shade;
      struct i { float4 p : POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; };
      struct o { float4 p : SV_POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; };
      o v(i a) { o r; r.p = UnityObjectToClipPos(a.p); r.n = UnityObjectToWorldNormal(a.n); r.u = a.u; return r; }
      float4 f(o a) : SV_Target { float l = lerp(1, 0.35 + 0.65 * saturate(dot(normalize(a.n), normalize(float3(-.4, 1, -.5)))), _Shade); return float4(tex2D(_MainTex, a.u).rgb * _Tint.rgb * l, 1); }
      ENDHLSL } }
}
