using RebirthClient.Common.Visuals.Highway;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>Draws on top of a note highway or behind it, wherever the game and the player's settings put it on the screen.</summary>
internal static class HighwayPicture
{
    // In the game's own measures of the highway, where 0 is the line on which the notes are played.
    public const float HalfWidth = 2.65f;
    private const float BeforeFrets = -1.5f;
    private const float FarEnd = 26f;
    private const float FretWidth = 1f;
    private const int Frets = 5;

    /// <summary>How long a note can still be seen in the dark before it has to be played, in seconds.</summary>
    private const float SeenFor = 0.7f;

    /// <summary>Makes the far part of the highway black.</summary>
    public static void Darken(Sheet sheet, Highway highway, float darkness)
    {
        var strip = Math.Max(2f, Mathf.Round(Screen.height / 540f)) * sheet.Height / Screen.height; // whole pixels, or there are lines between the strips
        var near = Edges(SeenFor * (float)highway.EffectiveTrackSpeed);
        var far = Edges(FarEnd);
        for (var y = Mathf.Ceil(far.Y / strip) * strip; y < near.Y; y += strip)
        {
            // The highway has straight sides on screen, so its edges at any height are on a line through these two.
            var part = Math.Max(0f, (near.Y - y - strip / 2f) / (near.Y - far.Y));
            var left = near.Left + (far.Left - near.Left) * part;
            var right = near.Right + (far.Right - near.Right) * part;
            var dark = darkness * Math.Min(1f, Math.Min(part * 4f, (1f - part) * 12f)); // soft at both ends
            sheet.Fill(new Rect(left, y, right - left, strip), new Color(0f, 0f, 0f, 1f - Mathf.Pow(1f - dark, 2.2f))); // the game mixes light, and to the eye a tenth of the light is still a third
        }

        (float Left, float Right, float Y) Edges(float distance)
        {
            var a = PlaceOf(sheet, highway, -HalfWidth, distance);
            var b = PlaceOf(sheet, highway, HalfWidth, distance);
            return (Math.Min(a.x, b.x), Math.Max(a.x, b.x), a.y);
        }
    }

    /// <summary>Where the middle of a fret is on the line on which the notes are played.</summary>
    /// <param name="lane">Green is 0.</param>
    public static Vector2 FretPlace(Sheet sheet, Highway highway, int lane)
    {
        return PlaceOf(sheet, highway, LaneAt(highway, lane), 0f);
    }

    private static float LaneAt(Highway highway, int lane)
    {
        var x = (lane - (Frets - 1) / 2f) * FretWidth;
        return highway.LeftyFlip ? -x : x;
    }

    /// <summary>Darkens one string from the frets to the far end, and draws it as snapped.</summary>
    public static void BreakString(Sheet sheet, Highway highway, int lane, float strength)
    {
        const float Step = 6f, LaneEnd = 20f;
        var near = (Left: Place(-0.46f, 0.6f), Right: Place(0.46f, 0.6f));
        var far = (Left: Place(-0.46f, LaneEnd), Right: Place(0.46f, LaneEnd));
        for (var y = far.Left.y; y < near.Left.y; y += Step)
        {
            var part = (near.Left.y - y - Step / 2f) / (near.Left.y - far.Left.y);
            var (a, b) = (Mathf.Lerp(near.Left.x, far.Left.x, part), Mathf.Lerp(near.Right.x, far.Right.x, part));
            sheet.Fill(new Rect(Math.Min(a, b), y, Math.Abs(b - a), Step), new Color(0f, 0f, 0f, 0.6f * strength * Math.Min(1f, (1f - part) * 5f)));
        }

        // The two ends hang loose and curl up. The one further away is smaller.
        var color = new Color(0.72f, 0.74f, 0.78f, 0.75f * strength); // and it must not look like a note
        var (below, above) = (Place(0f, 3.6f), Place(0f, 7f));
        sheet.Line(Place(0f, 0.9f), below, 4f, color);
        Curl(below, 11f, 4f, up: 1f);
        sheet.Line(above, Place(0f, LaneEnd - 4f), 2f, color);
        Curl(above, -8f, 3f, up: -1f);

        void Curl(Vector2 end, float radius, float thickness, float up)
        {
            const int Parts = 12;
            var last = end;
            for (var i = 1; i <= Parts; i++)
            {
                var (angle, size) = (4.4f * i / Parts, radius * (1f - 0.45f * i / Parts)); // it winds inwards
                var next = end + new Vector2(radius - size * Mathf.Cos(angle), -up * Math.Abs(size) * Mathf.Sin(angle));
                sheet.Line(last, next, thickness, color);
                last = next;
            }
        }

        Vector2 Place(float x, float distance) => PlaceOf(sheet, highway, LaneAt(highway, lane) + x, distance);
    }

    /// <summary>Makes both edges of the highway glow.</summary>
    public static void LightEdges(Sheet sheet, Highway highway, Color color)
    {
        foreach (var x in new[] { -HalfWidth, HalfWidth })
        {
            Glow(sheet, highway, x, BeforeFrets, 22f, 60f, PageParts.Faded(color, 0.5f));
            Glow(sheet, highway, x, BeforeFrets, 22f, 18f, color);
        }
    }

    /// <summary>The same from behind the highway, on a sheet that is under it. One side only lights up the meter that is there.</summary>
    public static void LightFromBehind(Sheet sheet, Highway highway, Side side, Color color)
    {
        var (edge, start, end, width) = side == Side.Both ? (HalfWidth + 0.1f, BeforeFrets, 22f, 220f) : (HalfWidth + 0.3f, 0f, 9f, 140f); // the meters are outside the edges
        foreach (var x in new[] { -edge, edge })
        {
            if (side == (x < 0f ? Side.Power : Side.Crowd)) continue;
            Glow(sheet, highway, x, start, end, width, PageParts.Faded(color, 0.4f));
            Glow(sheet, highway, x, start, end, width * 0.4f, color);
        }
    }

    /// <summary>A soft line along the highway.</summary>
    private static void Glow(Sheet sheet, Highway highway, float x, float start, float end, float thickness, Color color) =>
        sheet.SoftLine(PlaceOf(sheet, highway, x, start), PlaceOf(sheet, highway, x, end), thickness, color);

    /// <summary>The game draws the highway into a picture of its own that fills the screen.</summary>
    public static Vector2 PlaceOf(Sheet sheet, Highway highway, float x, float distance)
    {
        var camera = highway.Camera.Camera;
        var point = camera.WorldToScreenPoint(highway.transform.TransformPoint(new Vector3(x, 0f, distance)));
        var picture = camera.targetTexture;
        var (width, height) = picture != null ? (picture.width, picture.height) : (Screen.width, Screen.height);
        return new Vector2(point.x / width * sheet.Width, (1f - point.y / height) * sheet.Height);
    }
}
