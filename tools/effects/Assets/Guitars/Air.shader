// What flies around the guitars of the bosses: sparks, embers, bats and light. Most of it goes up, whichever way the guitar is held.
Shader "StageHero/Guitars/Air" {
  Properties { _Boss ("Number of the guitar", Float) = 0 }
  SubShader { Tags { "Queue" = "Transparent+21" }
    Pass { ZWrite Off ZTest LEqual Cull Off Blend One One
      HLSLPROGRAM
      #pragma vertex Fly
      #pragma fragment Seen
      #pragma target 4.5
      #include "../Shared/Guitar.hlsl"

      struct Part { float4 at : POSITION; float4 extra : TANGENT; };
      struct InAir { float4 at : SV_POSITION; float2 p : TEXCOORD0; nointerpolation float4 how : TEXCOORD1; }; // the part, its number, how bright, and something of its own

      InAir Fly(Part i)
      {
          InAir o; int boss = (int)round(_Boss), part = (int)i.extra.x, n = (int)i.extra.y;
          o.p = i.extra.zw; o.how = float4(part, n, 0, 0); o.at = float4(0, 0, -10, 1);
          if (part < 2)
          {
              // two sheets on which light is drawn, one before the guitar and one behind it
              bool front = boss == CHOIRMASTER || boss == HEADLINER, back = boss == KEITH || boss == GOLDIE || boss == FYRE || boss == CHOIRMASTER || boss == FOREMAN || boss == KICKFLIP || boss == PROTELLO;
              if ((part == 0 && !front) || (part == 1 && !back)) return o;
              o.p = float2(i.at.x * 0.66, i.at.y * 0.55); o.how.z = 1;
              o.at = UnityObjectToClipPos(float4(-o.p.x, o.p.y, part == 0 ? 0.13 : boss == KICKFLIP ? WHEELS : 0.0, 1));
              return o;
          }

          float2 r = Random2(int2(n, boss + 11)); float lives = 0.7 + 0.9 * r.x, turn = _Clock / lives + r.y * 7; int life = (int)floor(turn);
          float2 u = Random2(int2(n * 3 + 1, life + boss * 100)), v = Random2(int2(n * 3 + 2, life + boss * 100)); float age = (turn - life) * lives, left = 1 - age / lives;
          float3 from = 0, way = 0; float size = 0.006, bright = left * smoothstep(0, 0.1, age); float3 long0 = 0;
          bool lively = n < 48 * (0.25 + 0.75 * Lively());
          if (boss == FYRE)
          {
              float a = u.x * 2 * PI; from = float3(0.02 - 0.23 * cos(a) * sqrt(u.y), 0.23 * sin(a) * sqrt(u.y), 0.10);
              way = float3(0.12 * sin(age * 6 + n) * age, (0.28 + 0.3 * v.x) * age + 0.1 * age * age, 0); size = 0.0035 + 0.004 * v.y; long0 = float3(0, 0.6, 0);
          }
          else if (boss == FOREMAN)
          {
              // some fall off all the time, and every hit strikes more from its point
              float a = 1.1 + 1.9 * u.x, fast = 0.5 + 0.9 * u.y;
              if (n >= 8)
              {
                  uint hit = (uint)n % 8u; age = _Hits[hit].y; lives = 0.75; left = 1 - age / lives;
                  lively = _Hits[hit].w > 0 && age < lives; bright = left; v = Random2(int2(n, (int)(_Hits[hit].x * 7) + 60)); u = Random2(int2(n + 90, (int)(_Hits[hit].x * 7)));
                  a = 0.7 + 2.5 * u.x; fast = 0.9 + 1.1 * u.y; size = 0.004;
              }

              from = float3(-(-0.27 + 0.10 * v.x), (n % 2 == 0 ? 1 : -1) * 0.13 * v.x, 0.08);
              way = float3(cos(a) * fast * age, sin(a) * fast * age - 2.2 * age * age, 0.2 * age); long0 = float3(cos(a) * fast, sin(a) * fast - 4.4 * age, 0) * 1.6; size = 0.0032; bright *= left;
          }
          else if (boss == LORRAINE)
          {
              lively = lively && n < 22; float t = _Clock * 0.45 + n * 2.4; // fireflies stay
              from = float3(-0.16, 0, 0.12); way = float3(0.30 * sin(t * 0.7 + n), 0.10 + 0.22 * sin(t + n * 1.7), 0.06 * sin(t * 1.3)); size = 0.021; bright = pow(0.5 + 0.5 * sin(t * 3.1 + n), 3);
          }
          else if (boss == CHOIRMASTER)
          {
              from = float3(0.22 - 0.34 * u.x, (u.y - 0.5) * 0.44, 0.11); way = float3(0.03 * sin(age * 3 + n), 0.20 * age, 0); size = 0.0055 + 0.003 * v.x; bright *= 0.9;
          }
          else if (boss == GOLDIE)
          {
              // the big stones, and some of the small ones on the edge
              float a = PI + (n % 5) * 2 * PI / 5, along = u.x; float2 tip = float2(cos(a), sin(a)) * 0.27, next = float2(cos(a + PI / 5), sin(a + PI / 5)) * 0.13;
              float2 at = n < 16 ? tip : lerp(tip, next * float2(1, 1), along); from = float3(-(at.x + 0.015), at.y, 0.10);
              bright = pow(saturate(sin(age / lives * PI)), 2); size = n < 16 ? 0.085 : 0.045; lively = lively && n < 36;
          }
          else if (boss == CHOPULA)
          {
              lively = n < (_Simple > 0 ? 3 : 7); float t = _Clock * (0.55 + 0.25 * r.x) + n * 0.9; // bats
              from = float3(-0.05, 0, 0.12); way = float3(0.42 * sin(t), 0.10 + 0.20 * sin(t * 1.7 + n) , 0.16 * cos(t)); size = 0.045 + 0.018 * r.y; bright = 0.9; o.how.w = _Clock * 13 + n * 2;
          }
          else if (boss == KICKFLIP)
          {
              from = float3(0.02 + 0.40 * (u.x - 0.5) * 1.6, (n % 2 == 0 ? 1 : -1) * 0.125, 0.06); way = float3(0.5 * age, (n % 2 == 0 ? 1 : -1) * 0.03 * age, 0); long0 = float3(1.6, 0, 0); size = 0.0025; bright *= 0.9;
          }
          else if (boss == PROTELLO)
          {
              // every eighth hit is one too many, and a lamp throws sparks
              age = _Hits[0].y; lives = 0.7; left = 1 - age / lives; bright = left; lively = _Hits[0].w > 0 && age < lives; v = Random2(int2(n, (int)(_Hits[0].x * 7) + 60));
              from = float3(0.159 - ((_Hits[0].x + 2) * 1.75 + 0.5) * 0.0378, 0.12, 0.11); float a = PI * v.x, fast = 0.15 + 0.6 * v.y; way = float3(cos(a) * fast * age, fast * sin(a) * age - 1.0 * age * age, 0); long0 = float3(cos(a) * fast, sin(a) * fast - 2 * age, 0) * 1.8; size = 0.0038;
          }
          else lively = false;

          if (!lively || bright <= 0.001) return o;
          // sparks fall and embers rise in the world, not on the guitar
          bool inWorld = boss == FYRE || boss == FOREMAN || boss == CHOIRMASTER || boss == PROTELLO || boss == LORRAINE;
          float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, at = mul(unity_ObjectToWorld, float4(from, 1)).xyz;
          at += inWorld ? right * way.x + float3(0, way.y, 0) : mul((float3x3)unity_ObjectToWorld, way);
          float3 pull = inWorld ? right * long0.x + float3(0, long0.y, 0) : mul((float3x3)unity_ObjectToWorld, long0);
          float3 thin = right, tall = up;
          if (dot(pull, pull) > 1e-4) { tall = normalize(pull); thin = normalize(cross(tall, UNITY_MATRIX_V[2].xyz)); tall *= 1 + 2.4 * length(pull); }
          at += (thin * i.at.x + tall * i.at.y) * size;
          o.at = mul(UNITY_MATRIX_VP, float4(at, 1)); o.how.z = bright;
          return o;
      }

      float4 Seen(InAir i) : SV_Target
      {
          int boss = (int)round(_Boss); float2 p = i.p; float3 c = 0; float r = length(p), glow = saturate(1 - r); glow *= glow;
          if (i.how.x < 1.5)
          {
              float fade = smoothstep(0.55, 0.40, abs(p.y)) * smoothstep(0.66, 0.50, abs(p.x));
              if (boss == CHOIRMASTER && i.how.x > 0.5)
              {
                  // a soft light behind the frame, that swells with the strings
                  float far = length((p - float2(-0.08, 0)) * float2(1.15, 0.85)), beam = 0.75 + 0.25 * sin(atan2(p.y, p.x + 0.08) * 9 + _Clock * 0.4);
                  c = float3(0.95, 0.46, 0.07) * (exp(-far * far * 22) * 0.19 + exp(-abs(far - 0.235) * 34) * 0.14 * beam) * (0.55 + 0.5 * Lively() + 0.35 * Struck()) * smoothstep(0.35, 0.1, p.x);
              }
              else if (boss == FOREMAN)
              {
                  // the air around the hot point
                  float far = length((p - float2(-0.20, 0)) * float2(1.2, 1)), lick = Noise(float2(p.x * 9, p.y * 9 - _Clock * 1.3));
                  c = float3(1.5, 0.34, 0.03) * exp(-far * far * 30) * (0.18 + 0.4 * lick) * (0.5 + 0.35 * Lively() + 0.5 * Struck());
              }
              else if (boss == PROTELLO)
              {
                  // the row of lamps shines over its upper edge, and the current jumps around the box
                  float2 q = p - float2(-0.03, 0); float off = max(abs(q.x) - 0.155, abs(q.y) - 0.160), around = atan2(q.y, q.x);
                  float jump = (Noise(float2(around * 9, Jump(14))) - 0.5) * 0.035 + (Noise(float2(around * 31, Jump(14) + 9)) - 0.5) * 0.014;
                  float where0 = smoothstep(0.45, 0.8, Noise(float2(around * 1.6, Jump(5) + 30)));
                  for (int n = 0; n < 8; n++)
                  {
                      float2 lamp = p - float2(-0.159 + (n + 0.5) * 0.0378, 0.120); float lit = 0.16 + 0.10 * _Pulse;
                      for (int k = 0; k < 8; k++) if (_Hits[k].w > 0) lit += 0.9 * exp(-abs(n - (_Hits[k].x + 2) * 1.75) * 1.6) * saturate(1 - _Hits[k].y / 0.5);
                      c += float3(1.5, 0.42, 0.05) * lit * exp(-dot(lamp, lamp) * 700) * step(0, lamp.y);
                  }
                  c += float3(0.35, 0.85, 1.9) * (exp(-abs(off - 0.022 - jump) * 420) + 0.25 * exp(-abs(off - 0.022 - jump) * 70)) * where0 * (0.55 * Lively() + 1.2 * Struck());
              }
              else if (boss == KICKFLIP)
              {
                  // each wheel leaves a line of light, as in a photograph of a road at night
                  for (int k = 0; k < 2; k++)
                  {
                      float2 q = float2((k == 0 ? -0.275 : 0.222) - p.x, abs(p.y) - 0.107); float back = saturate(q.x / (k == 0 ? 0.25 : 0.42)), sway = 0.012 * sin(q.x * 13 - _Clock * 5 + (p.y > 0 ? 2 : 0)) * back;
                      float3 own = k == 0 ? float3(0.1, 1.0, 1.5) : float3(1.8, 0.2, 0.75);
                      float off = abs(q.y - sway - 0.012 * k);
                      c += own * (exp(-off * 330) * 1.6 * smoothstep(0, 0.02, q.x) + exp(-off * 60) * 0.30 * smoothstep(0, 0.16, q.x)) * pow(1 - back, 1.3) * (0.4 + 0.6 * Lively() + 0.3 * Struck());
                  }
              }
              else if (boss == CHOIRMASTER)
              {
                  // the strings of light between the horns, and a hit plucks the one of its colour
                  for (int n = 0; n < 7; n++)
                  {
                      float x = -0.125 + n * 0.031, high = lerp(0.150, 0.190, n / 6.0), pluck = 0; float3 own = float3(1.1, 0.75, 0.30);
                      for (int k = 0; k < 8; k++) if (_Hits[k].w > 0 && (int)(_Hits[k].x + 3) == n) { float now = exp(-max(_Hits[k].y, 0) * 4); pluck = max(pluck, now); own = lerp(own, FretColor(_Hits[k].z) * 1.6, now); }
                      float belly = cos(clamp(p.y / high, -1, 1) * PI * 0.5), swing = 0.008 * pluck * belly * sin(_Clock * 41 + n);
                      float off = abs(p.x - x - swing), there = step(abs(p.y), high);
                      c += own * (exp(-off * 520) * (1.1 + 2.6 * pluck) + exp(-off * 90) * (0.16 + 0.7 * pluck)) * there;
                  }
              }
              else if (boss == HEADLINER)
              {
                  float2 q = p - float2(-0.03, 0); float far = length(q); // rings that it sends out
                  for (int n = 0; n < 3; n++) { float age = frac(_Clock * 0.45 + n / 3.0); c += float3(0.10, 0.85, 1.5) * exp(-abs(far - 0.12 - 0.42 * age) * lerp(300, 150, age)) * pow(1 - age, 1.4) * smoothstep(0, 0.2, age); }
                  c *= (0.45 + 0.6 * Lively()) * smoothstep(0.35, 0.8, abs(q.y) / max(far, 1e-3)); // the neck stays free
              }
              else if (boss == KEITH)
              {
                  float2 q = float2(p.x, abs(p.y) - 0.183); float far = length(q);
                  float loud = 88 + 32 * _Streak + 12 * _Power + 9 * Struck(), reach = lerp(0.13, 0.34, saturate((loud - 90) / 45)); // the same as on its meter
                  for (int n = 0; n < 3; n++) { float age = frac(_Clock * 0.6 + n / 3.0); c += float3(1.4, 0.45, 0.07) * exp(-abs(far - 0.12 - reach * age) * 130) * (1 - age) * (1 - age); }
                  c *= (0.35 + 0.8 * Struck()) * step(0.03, abs(p.y));
              }
              else if (boss == GOLDIE)
              {
                  float2 q = p - float2(-0.015, 0); float turn = atan2(q.y, q.x) + _Clock * 0.12, far = length(q); // light falls out behind it
                  c = float3(1.2, 0.80, 0.28) * pow(0.5 + 0.5 * cos(turn * 10), 5) * exp(-far * 6.5) * (0.55 + 0.6 * Lively());
              }
              else
              {
                  // the fire behind the coals
                  float2 q = p - float2(0.0, 0); float turn = atan2(q.y, q.x), far = length(q * float2(1, 1.05));
                  float n = Noise(float3(cos(turn) * 4, sin(turn) * 4, 0) + float3(0, 0, _Clock * 0.7)) * 0.4 + Noise(float3(cos(turn) * 7, sin(turn) * 7, far * 16 - _Clock * 3.2)) * 0.6;
                  float heat = saturate(n * 1.5 - (far - 0.20) * 4.6) * smoothstep(0.10, 0.2, far);
                  c = lerp(float3(1.3, 0.16, 0.02), float3(2.0, 1.1, 0.3), heat) * heat * heat * (0.5 + 0.6 * Lively()) * smoothstep(0.30, 0.14, p.x);
              }

              return float4(c * fade, 0);
          }

          if (boss == FYRE) c = lerp(float3(1.6, 0.25, 0.03), float3(2.4, 1.6, 0.6), glow) * glow * 1.6;
          else if (boss == FOREMAN) c = lerp(float3(1.8, 0.5, 0.08), float3(2.6, 2.1, 1.3), glow) * glow * 2.2;
          else if (boss == LORRAINE) c = lerp(float3(0.5, 0.9, 0.12), float3(1.8, 2.0, 0.9), glow * glow) * glow * glow * 1.5;
          else if (boss == CHOIRMASTER) c = float3(1.7, 1.15, 0.45) * glow * 1.3;
          else if (boss == GOLDIE) { float2 a = abs(p); c = (exp(-a.x * 28) * exp(-a.y * 4.5) + exp(-a.y * 28) * exp(-a.x * 4.5)) * smoothstep(1, 0.5, r) * float3(2.0, 1.9, 1.7) + glow * glow * 0.3; }
          else if (boss == KICKFLIP) c = float3(1.9, 0.15, 0.7) * glow * 1.8;
          else if (boss == PROTELLO) c = float3(0.6, 1.2, 2.2) * glow * 2;
          else if (boss == CHOPULA)
          {
              // a bat from the front: two wings that beat, a body and two ears
              float beat = sin(i.how.w), x = abs(p.x), bend = p.y - beat * 0.55 * x + 0.05;
              float tip = sqrt(saturate((0.86 - x) / 0.45)); // both edges of a wing end in one point
              float top = lerp(0.15, 0.26 - 0.55 * (x - 0.45) * (x - 0.45), tip) - bend, low = bend + lerp(-0.15, 0.10 + 0.13 * abs(sin(x * 8.5)) * step(0.12, x), tip);
              float wing = min(min(top, low), 0.86 - x), body = 0.16 - length(p * float2(1.3, 0.75)), ear = 0.07 - length(float2(x - 0.075, (p.y - 0.22) * 0.55));
              float shape = max(wing, max(body, ear)), full = smoothstep(0, 0.05, shape), line0 = exp(-abs(shape) * 26);
              c = float3(0.35, 0.03, 0.60) * full * 0.5 + float3(1.0, 0.15, 1.5) * line0 * 0.7 * smoothstep(0.98, 0.72, max(x, abs(p.y)));
              c += float3(2.6, 0.2, 0.1) * exp(-length(float2(x - 0.05, p.y - 0.08)) * 45);
          }

          return float4(c * i.how.z, 0);
      }
      ENDHLSL }
  }
}
