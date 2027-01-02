// The fire that everyone has: orange, then red, then blue.
Shader "StageHero/Fire/Own"
{
  Properties { _SaysWhere ("Only says where it is", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+794" }
    HLSLINCLUDE
    #include "../Shared/Fire.hlsl"

    bool IsBody(float4 dice) { return frac(dice.z * 7.3) < 0.22; }

    OnPiece Place(Piece i)
    {
        bool isSpark = i.extra.x == SPARK;
        Born b = BeginPiece(i, isSpark ? 0.45 : 0.22, isSpark ? 1.1 : 0.66); if (!b.is) return Nothing();
        float quick = isSpark ? 0.34 : 0.20, wild = isSpark ? 0.16 : 0.08;
        bool isBody = !isSpark && IsBody(b.dice); // some are wide and soft, stay low, and fill the room between the others
        float age = b.age * (isBody ? 0.55 : 1);
        float3 at = Rises(b, age, quick, wild), to = Rises(b, age + 0.02, quick, wild);
        float grows = smoothstep(0, 0.14, b.over) * (1 - 0.55 * b.over);
        float wide = (isSpark ? 0.0011 : isBody ? 0.027 : lerp(0.008, 0.021, b.dice.w * b.dice.w)) * b.size * grows;
        return Card(b, at, to, wide, wide * (isSpark ? 2.2 : isBody ? 1.7 : lerp(2.0, 3.6, b.dice.z)));
    }

    // From smoke to the heart of a flame.
    float3 Ramp(float h)
    {
        float3 orange = lerp(lerp(float3(0.35, 0.03, 0.00), float3(1.10, 0.22, 0.00), smoothstep(0.0, 0.40, h)), float3(1.7, 0.95, 0.20), smoothstep(0.55, 1.0, h));
        float3 red = lerp(lerp(float3(0.22, 0.00, 0.01), float3(1.00, 0.05, 0.01), smoothstep(0.0, 0.40, h)), float3(1.7, 0.50, 0.10), smoothstep(0.55, 1.0, h));
        float3 blue = lerp(lerp(float3(0.01, 0.02, 0.38), float3(0.03, 0.24, 1.25), smoothstep(0.0, 0.35, h)), float3(0.85, 1.40, 1.90), smoothstep(0.35, 0.95, h));
        return Step3(orange, red, blue);
    }

    bool IsSoft(OnPiece i) { return i.life.w == LICK && IsBody(i.dice); }

    float4 Seen(OnPiece i) : SV_Target
    {
        float over = i.life.x;
        if (i.life.w == SPARK) return float4(Ramp(1 - 0.6 * over) * saturate(1.2 - dot(i.q, i.q)) * smoothstep(1, 0.7, over) * 1.4, 0);
        if (IsBody(i.dice))
        {
            float soft = saturate(1 - dot(i.q, i.q)) * (0.45 + 0.75 * Noise(float2(i.q.x * 2.5 + i.dice.y * 30, i.q.y * 2.5 - _Clock * 4)));
            return float4(Ramp(soft * (0.75 - 0.5 * over)) * soft * soft * 0.50 * smoothstep(1, 0.5, over), 0);
        }

        float h = Lick(i.q, i.dice, over); if (h <= 0) discard;
        float seen = smoothstep(0, 0.45, h) * smoothstep(1, 0.45, over) * (1 - 0.45 * smoothstep(-0.2, 1, i.q.y)); // its tip is thin
        return float4(Ramp(h * (1.15 - 0.80 * over)) * seen * 0.85, seen * 0.45);
    }
    ENDHLSL

    Pass { Tags { "LightMode" = "UniversalForward" } ZWrite Off ZTest LEqual Cull Off Blend One OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Seen
      #pragma target 4.5
      #pragma multi_compile_local _ ON_STAGE
      ENDHLSL }

    Pass { Tags { "LightMode" = "DepthNormalsOnly" } ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma vertex Place
      #pragma fragment Here
      #pragma target 4.5
      #pragma multi_compile_local _ ON_STAGE
      float4 Here(OnPiece i) : SV_Target { float4 c = Seen(i); return IsHere(i, IsSoft(i) ? 0 : max(c.r, max(c.g, c.b))); }
      ENDHLSL }
  }
}
