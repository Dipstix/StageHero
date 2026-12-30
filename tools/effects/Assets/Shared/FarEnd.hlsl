// What stands over the far end of the lane. The game cuts off its picture of the highway there, so in a song this is not in that picture, but
// on the page right behind it (ON_PAGE), and the mod puts it in the right place.
#define FAR_END 21.0 // the mod has the same number in FarThing

struct FarPoint { float4 at : POSITION; float4 extra : TANGENT; float2 uv : TEXCOORD0; };
struct OnCard { float4 at : SV_POSITION; float2 p : TEXCOORD0; };

// "size" is how far it goes to each side, and how high. "foot" is how far it goes below the lane.
OnCard Far(FarPoint i, float2 size, float foot)
{
    OnCard o;
#ifdef ON_PAGE
    o.p = float2((i.uv.x * 2 - 1) * size.x, lerp(-foot, size.y, i.uv.y));
    o.at = UnityObjectToClipPos(i.at);
#else
    o.p = float2(i.at.x * size.x, lerp(-foot, size.y, (i.at.y + 1) * 0.5));
    o.at = _Power > 0.001 ? UnityObjectToClipPos(float4(o.p, FAR_END, 1)) : float4(0, 0, -10, 1);
#endif
    return o;
}
