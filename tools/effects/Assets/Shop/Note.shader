// A plain note for the window of the shop, for a player who has none of ours on. It is not the game's own, but as clear.
Shader "StageHero/Shop/Note" {
  Properties { _Color ("Number of the colour", Float) = 0 _Kind ("How it is played", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+795" }
    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma target 4.5
      #pragma multi_compile_local __ ONE_BY_ONE
      #pragma vertex Whole
      #pragma fragment Plain
      #include "../Shared/Note.hlsl"
      OnNote Whole(NoteCorner corner) { return Placed(corner, false); }

      float4 Plain(OnNote i) : SV_Target
      {
          float3 n = normalize(i.normal), own = NoteColor(_Color);
          float lamp = pow(saturate(dot(reflect(-normalize(i.eye), n), normalize(float3(-0.35, 0.85, 0.25)))), 18);
          float3 body = i.part < 0.5 ? own * (0.45 + 0.4 * saturate(n.y)) : own * 0.85;
          if (_Kind == 1 && i.part < 0.5) body = lerp(body, 0.9, smoothstep(0.02, 0.034, i.place.y));
          if (_Kind == 2 && i.part > 0.5 && i.part < 1.5) body = 0.75;
          if (i.part > 1.5) body = (_Kind == 0 ? 0.26 : _Kind == 1 ? 0.85 : 0.012) * (0.6 + 0.5 * saturate(n.y + n.z * 0.3));
          return float4(body + lamp * 0.25, 1);
      }
      ENDHLSL }
  }
}
