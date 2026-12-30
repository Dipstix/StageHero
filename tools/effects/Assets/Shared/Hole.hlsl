// Where the black hole of the lane "Event horizon" is. Stage Power has to know it too, because no light of ours may lie on the hole.
float _StageHeroHole; // 1 while that lane is on

float HoleSize() { return 1.0 + 0.05 * _Pulse + 0.22 * _Power; }
float3 HolePlace() { return float3(0.4 * sin(_Clock * 0.23), -7.2 + 0.3 * sin(_Clock * 0.31), 26 + 0.8 * sin(_Clock * 0.17)); }

// 0 where the player looks into the hole, and 1 beside it. Light that comes nearer than 2.6 times its size falls in.
float BesideHole(OnLane i)
{
    float3 d = normalize(i.place - i.eye), p = (float3(i.place.x, 0, i.place.z) - HolePlace()) / HoleSize();
    return dot(p, d) > 0 ? 1 : lerp(1, smoothstep(2.62, 3.0, length(cross(p, d))), _StageHeroHole);
}
