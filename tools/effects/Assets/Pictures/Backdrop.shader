// A painting that lives: the camera moves through it by its depth, haze drifts, lamps flicker, dust floats and the signal pulses.
// Backdrop.cs in the mod gives it everything that begins with an underscore.
Shader "StageHero/Picture/Backdrop" {
  Properties {
    _MainTex("Painting", 2D) = "black" {}
    _Behind("The same without what is near, at its edges", 2D) = "black" {}
    _Cut("How much of what is near there is", 2D) = "white" {}
    _Depth("Red: depth in front, white is near. Green: depth behind. Blue: where the second picture is needed", 2D) = "gray" {}
    _Mask("Red lamps, green haze, blue signal", 2D) = "black" {}
  }
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
    Pass {
      Cull Off ZWrite Off ZTest Always
      Blend SrcAlpha OneMinusSrcAlpha
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 4.0
      #include "UnityCG.cginc"

      sampler2D _MainTex, _Behind, _Cut, _Depth, _Mask;
      float4 _MainTex_TexelSize;
      float4 _Far, _Near;       // the middle (xy) and the size (zw) of what the screen shows of the farthest and of the nearest things
      float4 _Clock;            // seconds, and how strong lamps flicker, haze drifts and dust floats
      float4 _Signal;           // how strong it is, how bright its glow is, how far the grain goes, and its age for the pulse
      float4 _ShadeA, _ShadeB, _ShadeC;  // a calm place for text: left, top, right and bottom, as parts of the screen
      float4 _SoftA, _SoftB, _SoftC;    // how wide its edge is, how dark it is (0 to 1), and how blurred (in halvings)
      float4 _Look;             // brightness, width divided by height, darkness of the corners, colour

      struct Point { float4 place : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

      Point vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, fixed4 color : COLOR) {
        Point o;
        o.place = UnityObjectToClipPos(vertex);
        o.uv = uv;
        o.color = color;
        return o;
      }

      float hash(float2 p) {
        float3 q = frac(float3(p.xyx) * 0.1031);
        q += dot(q, q.yzx + 33.33);
        return frac((q.x + q.y) * q.z);
      }

      float noise(float2 p) {
        float2 i = floor(p), f = frac(p);
        f = f * f * (3 - 2 * f);
        return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
      }

      float clouds(float2 p) { return 0.55 * noise(p) + 0.3 * noise(p * 2.1 + 7.3) + 0.15 * noise(p * 4.3 + 19.1); }

      // There are two layers, as in a theatre: in front what is near, cut out softly, and behind it the painting without that.
      // The depth of each changes slowly from place to place, so nothing tears: at the edge of a near thing its own layer goes on
      // with its depth, and the one behind with the depth of the background. Here a look finds its place in one of them. It goes
      // from the farthest plane to the nearest, and somewhere on the way the depth is just that of the plane.
      float2 find(float2 far, float2 way, float4 layer) {
        float low = 0, high = 1, at = 0.5;
        [loop] for (int i = 0; i < 4; i++) {
          at = (low + high) * 0.5;
          if (dot(tex2Dlod(_Depth, float4(far + way * at, 0, 0)), layer) > at) low = at; else high = at;
        }
        [loop] for (int j = 0; j < 3; j++) at = lerp(at, clamp(dot(tex2Dlod(_Depth, float4(far + way * at, 0, 0)), layer), low, high), 0.8);
        return far + way * at;
      }

      // Light of the painting around a place, without anything small in it.
      float3 around(float2 uv, float level) {
        float2 o = exp2(level) * 0.6 * _MainTex_TexelSize.xy;
        return 0.25 * (tex2Dlod(_MainTex, float4(uv + o, 0, level)).rgb + tex2Dlod(_MainTex, float4(uv - o, 0, level)).rgb
          + tex2Dlod(_MainTex, float4(uv + float2(o.x, -o.y), 0, level)).rgb + tex2Dlod(_MainTex, float4(uv + float2(-o.x, o.y), 0, level)).rgb);
      }

      float3 maskAround(float2 uv, float2 o) {
        return 0.25 * (tex2Dlod(_Mask, float4(uv + o, 0, 4)).rgb + tex2Dlod(_Mask, float4(uv - o, 0, 4)).rgb
          + tex2Dlod(_Mask, float4(uv + float2(o.x, -o.y), 0, 4)).rgb + tex2Dlod(_Mask, float4(uv + float2(-o.x, o.y), 0, 4)).rgb);
      }

      // Bits of dust at one distance. Each has a cell of its own and wanders in it.
      float dust(float2 p, float cells, float seed, float time) {
        float2 q = p * cells + float2(time * 0.11 + seed * 3.7, time * 0.05 * (1 + seed)), cell = floor(q), f = frac(q) - 0.5;
        float a = hash(cell + seed * 17.0), b = hash(cell * 1.7 + seed * 31.0);
        float2 wander = 0.28 * float2(sin(time * (0.3 + a * 0.4) + a * 40), cos(time * (0.25 + b * 0.4) + b * 40));
        float size = 0.018 + 0.05 * a * a;
        float twinkle = 0.55 + 0.45 * sin(time * (0.7 + b) + a * 60);
        return step(0.55, b) * twinkle * smoothstep(size, size * 0.25, length(f - wander));
      }

      // From 0 outside to 1 in the calm place.
      float calm(float2 p, float4 area, float soft) {
        float2 inside = min(p - area.xy, area.zw - p) / max(soft, 1e-4) + 0.5;
        inside = smoothstep(0, 1, saturate(inside));
        return inside.x * inside.y;
      }

      fixed4 frag(Point i) : SV_Target {
        float time = _Clock.x;
        float2 p = i.uv, far = _Far.xy + (p - 0.5) * _Far.zw, way = _Near.xy + (p - 0.5) * _Near.zw - far;
        float2 uv = find(far, way, float4(1, 0, 0, 0)), back = find(far, way, float4(0, 1, 0, 0));
        float2 top = float2(p.x, 1 - p.y); // text is placed from the top
        float a = calm(top, _ShadeA, _SoftA.x), b = calm(top, _ShadeB, _SoftB.x), c = calm(top, _ShadeC, _SoftC.x);

        // The size of a pixel comes from the screen and not from the place that was found, because that jumps at edges.
        float blur = exp2(max(max(a * _SoftA.z, b * _SoftB.z), c * _SoftC.z));
        float2 sizeX = ddx(p) * _Far.zw * blur, sizeY = ddy(p) * _Far.zw * blur;
        float front = tex2Dgrad(_Cut, uv, sizeX, sizeY).r, bare = tex2Dlod(_Depth, float4(back, 0, 0)).b; // where nothing was taken away, the painting itself is sharper
        float3 color = lerp(tex2Dgrad(_MainTex, back, sizeX, sizeY).rgb, tex2Dgrad(_Behind, back, sizeX, sizeY).rgb, bare);
        color = lerp(color, tex2Dgrad(_MainTex, uv, sizeX, sizeY).rgb, front);
        float3 mask = lerp(tex2Dgrad(_Mask, back, sizeX, sizeY).rgb * (1 - bare * float3(1, 0, 1)), tex2Dgrad(_Mask, uv, sizeX, sizeY).rgb, front);
        uv = lerp(back, uv, front); // light around it has no edges
        float2 wide = 14 * _MainTex_TexelSize.xy;
        float3 near = maskAround(uv, wide), soft = around(uv, 5);

        // Lamps. The flicker changes slowly from place to place, so each lamp has one of its own.
        float2 lamp = uv * float2(5.3, 3.1);
        float flicker = 0.6 * noise(lamp + float2(time * 1.1, 3.7)) + 0.4 * noise(lamp * 1.7 + float2(time * 6.3, 11.9)) - 0.5;
        flicker -= 0.5 * smoothstep(0.80, 0.92, noise(lamp * 1.3 + float2(time * 2.3, 41)));
        flicker *= _Clock.y;
        color *= 1 + mask.r * flicker * 0.9;
        color += soft * near.r * (0.35 + flicker * 0.7) * saturate(_Clock.y * 4);

        // The signal: waves that run through its light, and a glow around it.
        float run = uv.x * 34 + uv.y * 9;
        float wave = 0.5 + 0.5 * (0.5 * sin(run - _Signal.w * 7) + 0.3 * sin(run * 2.3 + _Signal.w * 11) + 0.2 * sin(run * 3.9 - _Signal.w * 17));
        float beat = 0.75 + 0.25 * sin(_Signal.w * 2.6);
        color *= 1 + mask.b * (lerp(0.12, 0.75 + 0.75 * wave * beat, _Signal.x) - 1);
        float3 tint = lerp(float3(0.22, 0.52, 0.88), float3(1.0, 0.34, 0.02), smoothstep(0.35, 0.9, uv.x));
        color += tint * near.b * _Signal.x * _Signal.y * (0.35 + 0.65 * wave) * beat;

        // Haze that drifts, in the colour of the light around it.
        float2 drift = float2(p.x * _Look.y, p.y) * 2.4 + (uv - p) * 3;
        float fog = clouds(drift + float2(time * 0.045, -time * 0.017)) + 0.5 * clouds(drift * 1.9 - float2(time * 0.07, time * 0.02)) - 0.75;
        color += (color * 0.6 + around(uv, 6) * 0.9) * mask.g * fog * _Clock.z;

        // Dust, brighter where there is light. The nearest is big and out of focus.
        float2 air = float2(p.x * _Look.y, p.y);
        float2 shift = (_Near.xy - _Far.xy) * float2(_Look.y, 1);
        float bits = dust(air + shift * 0.6, 11, 1, time) + 0.7 * dust(air + shift * 1.1, 7, 2, time) + 0.35 * dust(air + shift * 2.2, 3.2, 3, time * 1.3);
        color += bits * _Clock.w * (soft * 1.6 + 0.004);

        // Room for text, corners, and a little grain against bands in the dark.
        float dark = (1 - a * _SoftA.y) * (1 - b * _SoftB.y) * (1 - c * _SoftC.y);
        float2 out2 = (p - 0.5) * float2(1.05, 1.0);
        dark *= 1 - _Look.z * smoothstep(0.2, 0.75, dot(out2, out2) * 2);
        color = lerp(dot(color, float3(0.2126, 0.7152, 0.0722)).xxx, color, _Look.w) * dark * _Look.x;
        float grain = hash(i.place.xy + frac(_Signal.z) * 311.7) + hash(i.place.yx * 1.3 + 71.3 + frac(_Signal.z) * 173.1) - 1;
        color = sqrt(saturate(color)) + grain * (1.0 / 255.0 + 0.006 * step(0.001, _Signal.z));
        color = saturate(color);
        return fixed4(color * color, i.color.a);
      }
      ENDHLSL
    }
  }
}
