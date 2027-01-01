// Fire from an old arcade: hundreds of small pixels that all lie on one raster, in a few colours, and a coin now and then.
Shader "StageHero/Fire/Pixel"
{
  Properties { _SaysWhere ("Only says where it is", Float) = 0 }
  SubShader { Tags { "Queue" = "Geometry+794" }
    HLSLINCLUDE
    #include "../Shared/Fire.hlsl"

    // How large a pixel is.
    #ifdef ON_STAGE
    float Cell() { return 0.0052 * Measure(); }
    #else
    float Cell() { return 0.034; }
    #endif

    bool IsCoin(float4 dice) { return frac(dice.x * 9.1) < 0.08; }

    OnPiece Place(Piece i)
    {
        bool isSpark = i.extra.x == SPARK;
        Born b = BeginPiece(i, isSpark ? 0.6 : 0.25, isSpark ? lerp(0.62, 1.0, step(1, HIGH)) : 0.62); if (!b.is || !isSpark && b.id % 4 == 3) return Nothing();
        float age = floor(b.age * 15 + b.dice.w) / 15; // as many pictures a second as an old machine has
        float3 at = Rises(b, age, isSpark ? lerp(0.26, 0.36, step(1, HIGH)) : 0.20, 0.10), look = normalize(_WorldSpaceCameraPos - at);
        float3 up = normalize(UP - look * dot(UP, look)), right = cross(up, look);
        float cell = Cell(), cells = isSpark ? (IsCoin(b.dice) ? 5 : 1) : b.over < 0.25 ? 2 : b.dice.w < 0.35 ? 2 : 1;
        float2 raster = float2(dot(at - _WorldSpaceCameraPos, right), dot(at - _WorldSpaceCameraPos, up));
        at += right * (round(raster.x / cell) * cell - raster.x) + up * (round(raster.y / cell) * cell - raster.y);
        OnPiece o = Card(b, at, at + up, cells * cell * 0.5, cells * cell * 0.5);
        o.q = b.corner; return o;
    }

    // The pixels change their colour one by one, not all at once.
    float3 Palette(float n, float turn)
    {
        float3 first = n < 1 ? float3(0.50, 0.03, 0.00) : n < 2 ? float3(1.05, 0.20, 0.00) : n < 3 ? float3(1.15, 0.60, 0.02) : float3(1.5, 1.25, 0.50);
        float3 second = n < 1 ? float3(0.25, 0.00, 0.45) : n < 2 ? float3(0.85, 0.01, 0.60) : n < 3 ? float3(1.15, 0.15, 0.50) : float3(1.5, 0.95, 1.10);
        float3 third = n < 1 ? float3(0.00, 0.08, 0.55) : n < 2 ? float3(0.00, 0.40, 1.10) : n < 3 ? float3(0.05, 1.05, 0.90) : float3(1.0, 1.5, 1.20);
        return turn < Third() ? third : turn < Second() ? second : first;
    }

    bool IsSoft(OnPiece i) { return false; }

    float4 Seen(OnPiece i) : SV_Target
    {
        float over = i.life.x;
        if (i.life.w == SPARK && IsCoin(i.dice)) // it turns in four pictures
        {
            float2 cell = floor((i.q * 0.5 + 0.5) * 10) - 4.5; float turn = fmod(floor(over * 14), 4), wide = turn == 0 ? 4.6 : turn == 2 ? 1.1 : 3.1;
            float far = dot(cell / float2(wide, 4.9), cell / float2(wide, 4.9)); if (far > 1.05) discard;
            float3 c = far > 0.62 ? float3(0.75, 0.25, 0.00) : cell.x < -wide * 0.25 ? float3(1.7, 1.4, 0.60) : float3(1.25, 0.72, 0.03);
            return float4(c, 1) * step(over, 0.8);
        }

        float n = i.life.w == SPARK ? 3 : 3.6 - 3.6 * over + (i.dice.z - 0.5) * 1.1;
        float2 edge = abs(i.q);
        return float4(Palette(n, frac(i.dice.y * 5.3 + i.dice.x)) * (max(edge.x, edge.y) > 0.82 ? 0.72 : 1), 0.85) * step(over, 0.93);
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
