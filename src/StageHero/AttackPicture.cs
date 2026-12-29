using StageHero.Look;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws the attacks of a battle over the game's two note highways: the sign of what is hitting a side, what is broken there, and
/// the bolt of lightning from the one who sends it. Blue is good for the player and orange is trouble.
/// </summary>
internal sealed class AttackPicture
{
    private const float SignHeight = 70f;
    private const float HighwayTop = 520f;
    private const float BoltSeconds = 0.4f;
    private const float BurstSeconds = 0.45f;

    private static readonly Color Backing = new(0.005f, 0.008f, 0.02f, 1f);

    private readonly Sheet _sheet;
    private readonly float _signTop;
    private readonly bool _isShowdown;

    /// <param name="signTop">Where the first sign is.</param>
    /// <param name="isShowdown">The boss has one big sign and small pictures, and a dead whammy bar is dead frets.</param>
    public AttackPicture(Sheet sheet, float signTop, bool isShowdown = false)
    {
        _sheet = sheet;
        _signTop = signTop;
        _isShowdown = isShowdown;
    }

    /// <param name="name">What the attacks are called in this battle, if they do not have their usual names.</param>
    public void Draw(DuelSide side, float middle, double time, bool isPlayer, Func<Attack, string>? name = null)
    {
        // Against Death Drain nothing helps, so nothing else matters any more.
        if (side.State.Strikes.FirstOrDefault(strike => strike.Attack == Attack.DeathDrain) is { } drain)
        {
            var beat = 0.5f + 0.5f * Mathf.Sin((float)(time % 0.7 / 0.7) * 2f * Mathf.PI); // with the heart that can be heard
            HighwayPicture.LightEdges(_sheet, side.Highway, new Color(Colors.Red.r, Colors.Red.g, Colors.Red.b, 0.3f + 0.6f * beat));
            var box = DrawSign(Attack.DeathDrain, "DEATH DRAIN", middle, _signTop, Color.Lerp(Colors.Red, Color.white, 0.35f * beat), Colors.Red, 1.45f);
            if (time - drain.HitAt < BurstSeconds) DrawBurst(box, Colors.Red, (float)(time - drain.HitAt) / BurstSeconds);
            return;
        }

        var strikes = side.State.Strikes.Where(strike => time >= Math.Min(strike.HitAt, strike.Start)).ToList(); // or the bolt is still on its way
        foreach (var strike in strikes) DrawOnHighway(side, strike, time);

        // What the player has to do something about comes first and is the biggest. All broken strings share a sign.
        var signs = strikes.Where(strike => strike.Attack == Attack.BrokenString).GroupBy(_ => 0).Select(strings => strings.ToArray())
            .Concat(strikes.Where(strike => strike.Attack != Attack.BrokenString).OrderBy(strike => strike.Attack == Attack.WhammyBar ? 0 : strike.IsOn(time) ? 1 : 2).Select(strike => new[] { strike })).ToList();
        if (_isShowdown && !isPlayer)
        {
            DrawHits(signs, middle, time, name);
            return;
        }

        var pitch = signs.Count <= 3 ? 60f : 48f;
        var top = Math.Min(_signTop, HighwayTop - 78f - (signs.Count - 1) * pitch); // never over the notes
        for (var i = 0; i < signs.Count; i++)
        {
            DrawStrike(signs[i], middle, top, i == 0 ? 1f : (pitch - 8f) / SignHeight, time, isPlayer, name);
            top += i == 0 ? 78f : pitch;
        }
    }

    /// <summary>The player has other things to read than what the boss suffers from: one word, and a picture with a line that runs out for each of the others.</summary>
    private void DrawHits(List<Strike[]> signs, float middle, double time, Func<Attack, string>? name)
    {
        const float Size = 64f, Gap = 10f;
        if (signs.Count > 1) signs = signs.OrderBy(sign => sign[0].Attack == Attack.WhammyBar ? 0 : 1).Where(sign => sign[0].Attack != Attack.AmpOverload).ToList();
        if (signs.Count == 0) return;
        DrawStrike(signs[0], middle, _signTop, 1f, time, isPlayer: false, name);
        var others = signs.Skip(1).ToList();
        var x = middle - (others.Count * (Size + Gap) - Gap) / 2f;
        foreach (var strike in others.Select(sign => sign[0]))
        {
            var box = new Rect(x, _signTop + SignHeight + Gap, Size, Size);
            _sheet.Box(box, Backing, PageParts.Faded(Colors.Blue, 0.6f));
            DrawIcon(strike.Attack, box.x + 8f, box.y + 5f, Size - 16f, Colors.Blue);
            _sheet.Fill(new Rect(box.x, box.yMax - 6f, box.width * Mathf.Clamp01((float)((strike.End - time) / (strike.End - strike.Start))), 6f), Colors.Blue);
            x += Size + Gap;
        }
    }

    public void DrawIcon(Attack attack, float x, float y, float size, Color color)
    {
        if (!_isShowdown || attack != Attack.WhammyBar)
        {
            _sheet.Icon(x, y, size, attack, color);
            return;
        }

        var (near, far) = (size * 0.2f, size * 0.8f); // the same cross as on the frets
        _sheet.Line(new Vector2(x + near, y + near), new Vector2(x + far, y + far), size * 0.17f, color);
        _sheet.Line(new Vector2(x + near, y + far), new Vector2(x + far, y + near), size * 0.17f, color);
    }

    private void DrawOnHighway(DuelSide side, Strike strike, double time)
    {
        if (strike.Attack == Attack.WhammyBar && strike.IsOn(time)) for (var lane = 0; lane < Duel.FretsOn(Level.Expert); lane++) DrawDeadFret(side, lane);
        if (strike.Attack != Attack.BrokenString) return;
        if (time < strike.Start)
        {
            if (time % 0.3 < 0.2) DrawRing(side, strike.Lane); // it still works
            return;
        }

        HighwayPicture.BreakString(_sheet, side.Highway, strike.Lane, Mathf.Clamp01((float)(time - strike.Start) / 0.15f));
        DrawDeadFret(side, strike.Lane);
    }

    /// <summary>The sign of an attack stays over the highway until it is over.</summary>
    /// <param name="strikes">One attack, or all broken strings.</param>
    private void DrawStrike(Strike[] strikes, float middle, float top, float scale, double time, bool isPlayer, Func<Attack, string>? name)
    {
        var strike = strikes[0];
        var isOn = strikes.Any(each => each.IsOn(time));
        var color = isPlayer ? Colors.Orange : Colors.Blue;
        var text = DuelWords.Sign(strikes, isPlayer, isOn, name?.Invoke(strike.Attack)).ToUpperInvariant();
        var box = DrawSign(strike.Attack, text, middle, top, isOn ? color : Color.Lerp(color, Color.black, 0.35f), isOn ? color : Color.clear, scale);

        // An attack that can be seen coming only hits when its first notes are there.
        var hitAt = (float)(time - strikes.Max(each => Math.Max(each.Start, each.HitAt)));
        if (hitAt is >= 0f and < BurstSeconds) DrawBurst(box, color, hitAt / BurstSeconds);

        // The line fills up until it hits, and what only time helps against runs out again.
        var part = !isOn ? (time - strike.HitAt) / (strike.Start - strike.HitAt) : double.IsInfinity(strike.End) ? 1 : (strike.End - time) / (strike.End - strike.Start);
        _sheet.Fill(new Rect(box.x, box.yMax - 6f * scale, box.width * Mathf.Clamp01((float)part), 6f * scale), color);
    }

    /// <summary>The sign lights up once and rings go out from it, because the attack has hit.</summary>
    private void DrawBurst(Rect sign, Color color, float part)
    {
        _sheet.Fill(sign, new Color(color.r, color.g, color.b, 0.5f * (1f - part)));
        for (var ring = 1; ring <= 3; ring++)
        {
            var reach = 34f * ring * Mathf.Sqrt(part);
            var strength = (1f - part) * (1f - 0.2f * ring);
            for (var line = 0f; line < 6f; line += 2f) _sheet.Box(new Rect(sign.x - reach - line, sign.y - reach * 0.6f - line, sign.width + 2f * (reach + line), sign.height + 2f * (reach * 0.6f + line)), Color.clear, new Color(color.r, color.g, color.b, strength));
        }
    }

    /// <summary>From the one who sends an attack to the highway of the other. It jumps about while it fades.</summary>
    public void DrawBolt(Shot shot, Vector2 from, DuelSide target, float age)
    {
        if (age is < 0f or >= BoltSeconds) return;
        const int Bends = 16;
        var random = new System.Random((int)(age * 20f) + (int)(shot.At * 100));
        var to = HighwayPicture.PlaceOf(_sheet, target.Highway, 0f, 4f);
        var across = new Vector2(to.y - from.y, from.x - to.x).normalized;
        var reach = Mathf.Clamp01(age / (float)Duel.BoltSeconds);
        var strength = Mathf.Clamp01((BoltSeconds - age) / (BoltSeconds - (float)Duel.BoltSeconds));
        var color = shot.ByPlayer ? Colors.Blue : Colors.Orange;
        var last = from;
        for (var i = 1; i <= Bends && i <= reach * Bends + 1f; i++)
        {
            var next = Vector2.Lerp(from, to, i / (float)Bends) + across * (i == Bends ? 0f : Swing(i % 2 == 0 ? 18f : 48f) * (i % 2 == 0 ? 1f : -1f));
            Draw(last, next, 1f);
            if (i % 5 == 3) Draw(next, next + (next - last) * 1.4f + across * Swing(60f), 0.45f); // a side branch
            last = next;
        }

        float Swing(float most) => ((float)random.NextDouble() * 1.4f - 0.4f) * most;

        void Draw(Vector2 start, Vector2 end, float size)
        {
            _sheet.Line(start, end, 30f * size, new Color(color.r, color.g, color.b, 0.22f * strength));
            _sheet.Line(start, end, 13f * size, new Color(color.r, color.g, color.b, 0.9f * strength));
            _sheet.Line(start, end, 5f * size, new Color(1f, 1f, 1f, strength));
        }
    }

    private Rect DrawSign(Attack attack, string text, float middle, float top, Color color, Color edge, float scale)
    {
        var (size, picture) = ((int)(56f * scale), 52f * scale);
        var width = _sheet.Measure(text, Typeface.Title, size).x + picture + 54f * scale;
        var box = new Rect(middle - width / 2f, top, width, SignHeight * scale);
        _sheet.Box(box, new Color(Backing.r, Backing.g, Backing.b, 1f), new Color(edge.r, edge.g, edge.b, edge.a * 0.6f)); // it flies over other words
        DrawIcon(attack, box.x + 18f * scale, box.y + 7f * scale, picture, color);
        _sheet.Text(new Rect(box.x + picture + 32f * scale, box.y, box.width - picture - 32f * scale, box.height - 4f), text, Typeface.Title, size, color);
        return box;
    }

    /// <summary>Around the fret that is about to break.</summary>
    private void DrawRing(DuelSide side, int lane)
    {
        var place = HighwayPicture.FretPlace(_sheet, side.Highway, lane);
        var width = Math.Abs(HighwayPicture.FretPlace(_sheet, side.Highway, 1).x - HighwayPicture.FretPlace(_sheet, side.Highway, 0).x);
        const int Sides = 20;
        var last = At(0);
        for (var i = 1; i <= Sides; i++)
        {
            var next = At(i);
            _sheet.Line(last, next, 9f, Colors.Orange);
            last = next;
        }

        Vector2 At(int side) => place + new Vector2(Mathf.Cos(side * 2f * Mathf.PI / Sides) * width * 0.56f, Mathf.Sin(side * 2f * Mathf.PI / Sides) * width * 0.3f);
    }

    /// <summary>A cross over the whole fret, lying flat like the highway.</summary>
    private void DrawDeadFret(DuelSide side, int lane)
    {
        var place = HighwayPicture.FretPlace(_sheet, side.Highway, lane);
        var width = Math.Abs(HighwayPicture.FretPlace(_sheet, side.Highway, 1).x - HighwayPicture.FretPlace(_sheet, side.Highway, 0).x);
        _sheet.Box(new Rect(place.x - width * 0.44f, place.y - width * 0.19f, width * 0.88f, width * 0.38f), new Color(0f, 0f, 0f, 0.7f), Color.clear);
        var reach = new Vector2(width * 0.36f, width * 0.2f);
        foreach (var (thickness, color) in new[] { (18f, Color.black), (10f, Color.white) })
        {
            _sheet.Line(place - reach, place + reach, thickness, color);
            _sheet.Line(place + new Vector2(-reach.x, reach.y), place + new Vector2(reach.x, -reach.y), thickness, color);
        }
    }
}
