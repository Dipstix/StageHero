using StageHero.Look;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws a guitar battle over the game's two note highways: above each one a rock meter with the attacks that wait below it,
/// and what is hitting that side now. A bolt of lightning goes from the one who sends an attack to the other. Blue is good for the player
/// and orange is trouble, and every sign also says in words what it is.
/// </summary>
internal sealed class DuelView
{
    private const float PanelWidth = 560f;
    private const float PanelHeight = 146f;
    private const float PanelMargin = 14f;
    private const float PanelTop = 20f;
    private const float MeterHeight = 30f;
    private const int MeterLights = 28;
    private const float SignTop = 300f;
    private const float SlotsTop = PanelTop + 86f;
    private const float SlotHeight = 50f;
    private const float SmallSlot = 88f;
    private const float CallSeconds = 1.8f;
    private const float DetailSeconds = 4f;
    private const float PrizeSeconds = 0.3f;

    private static readonly Color Backing = new(0.005f, 0.008f, 0.02f, 0.9f);
    private static readonly Color Metal = new(0.13f, 0.14f, 0.165f, 1f);

    private readonly Sheet _sheet = new("guitar battle", 29000);
    private readonly AttackPicture _attacks;
    private readonly bool _pulses;

    /// <param name="pulses">False for a clock that does not beat.</param>
    public DuelView(bool pulses)
    {
        _attacks = new AttackPicture(_sheet, SignTop);
        _pulses = pulses;
    }

    public void Update(SongPlayer player)
    {
        var battle = player.Active && GameScenes.InSong && !player.IsPaused && player.IntroAge is null ? player.Guitars.Battle as DuelBattle : null;
        if (battle?.LastPart is { } words)
        {
            _sheet.Begin();
            Draw(words, battle.Time);
            _sheet.End();
            return;
        }

        if (battle?.Sides is not var (you, boss) || you.Highway == null || boss.Highway == null)
        {
            _sheet.Hide();
            return;
        }

        _sheet.Begin();
        var middles = (You: MiddleOf(you), Boss: MiddleOf(boss));
        DrawPanel(middles.You, you, "You", battle.Time, isPlayer: true, battle.Duel.IsDraining, battle.Duel.Stand);
        DrawPanel(middles.Boss, boss, battle.BossName, battle.Time, isPlayer: false, isDraining: false);
        DrawTimeLeft(battle, (middles.You + middles.Boss) / 2f);
        if (battle.Duel.Call is { } call) Draw(call, battle.Time);
        _attacks.Draw(you, middles.You, battle.Time, isPlayer: true);
        _attacks.Draw(boss, middles.Boss, battle.Time, isPlayer: false);
        if (battle.Duel.LastShot is { } shot) _attacks.DrawBolt(shot, new Vector2(shot.ByPlayer ? middles.You : middles.Boss, SlotsTop + SlotHeight), shot.ByPlayer ? boss : you, (float)(battle.Time - shot.At));
        _sheet.End();
    }

    public void Hide() => _sheet.Hide();

    private float MiddleOf(DuelSide side) => HighwayPicture.PlaceOf(_sheet, side.Highway, 0f, 6f).x;

    /// <summary>The right panel is the left one in a mirror, so that both point outwards from the clock.</summary>
    private void DrawPanel(float middle, DuelSide side, string name, double time, bool isPlayer, bool isDraining, LastStand? stand = null)
    {
        var state = side.State;
        var box = new Rect(middle - PanelWidth / 2f, PanelTop, PanelWidth, PanelHeight);
        var health = (float)state.Health;
        DrawPlate(box);
        if (health < 1 / 3f) // nearly out
        {
            var pulse = _pulses ? 0.5f + 0.5f * Mathf.Sin((float)(time % 0.8 / 0.8) * 2f * Mathf.PI) : 0.5f;
            _sheet.Box(box, new Color(Colors.Red.r, Colors.Red.g, Colors.Red.b, 0.12f + 0.3f * pulse), new Color(Colors.Red.r, Colors.Red.g, Colors.Red.b, 0.5f + 0.5f * pulse));
            if (isPlayer && !isDraining) HighwayPicture.LightEdges(_sheet, side.Highway, new Color(Colors.Red.r, Colors.Red.g, Colors.Red.b, 0.15f + 0.5f * pulse));
        }

        var meter = new Rect(box.x + PanelMargin, box.y + 48f, box.width - 2f * PanelMargin, MeterHeight);
        _sheet.Text(new Rect(meter.x, box.y + 5f, meter.width, 42f), name.ToUpperInvariant(), Typeface.Title, 42, Color.white, side.IsLeft ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

        // Red, yellow and green, and in little lights like the game's own rock meter.
        _sheet.Fill(meter, new Color(1f, 1f, 1f, 0.10f));
        var lights = health > 0f ? Math.Max(1f, Mathf.Round(health * MeterLights)) : 0f;
        var lit = meter.width * lights / MeterLights;
        _sheet.Fill(new Rect(side.IsLeft ? meter.x : meter.xMax - lit, meter.y, lit, meter.height), health < 1 / 3f ? Colors.Red : health < 2 / 3f ? Colors.Yellow : Colors.Green);
        _sheet.Fill(new Rect(side.IsLeft ? meter.x : meter.xMax - lit, meter.y + 3f, lit, 7f), new Color(1f, 1f, 1f, 0.28f)); // shines like glass
        for (var i = 1; i < MeterLights; i++) _sheet.Fill(new Rect(meter.x + i * meter.width / MeterLights - 1.5f, meter.y, 3f, meter.height), Color.black);

        if (stand is not null) DrawStand(_sheet, meter, stand, side.IsLeft);

        // The newest one is next, so it is the big one with its name.
        const float Gap = 6f;
        var bigWidth = meter.width - 2f * SmallSlot;
        for (var i = 0; i < Duellist.MostHeld; i++)
        {
            var width = i == 0 ? bigWidth : SmallSlot - Gap;
            var from = i == 0 ? 0f : bigWidth + Gap + (i - 1) * SmallSlot;
            var area = new Rect(side.IsLeft ? meter.x + from : meter.xMax - from - width, SlotsTop, width, SlotHeight);
            if (i >= state.Held.Count) _sheet.Box(area, Color.clear, new Color(1f, 1f, 1f, 0.15f));
            else DrawHeld(state.Held[state.Held.Count - 1 - i], area, side, time, isPlayer, isNext: i == 0, isDraining);
        }
    }

    /// <summary>In place of an empty meter: one light for each note that it takes to get back up.</summary>
    public static void DrawStand(Sheet sheet, Rect meter, LastStand stand, bool fromLeft)
    {
        sheet.Fill(meter, Color.black);
        var width = meter.width / stand.Needed;
        for (var i = 0; i < stand.Needed; i++)
            sheet.Fill(new Rect((fromLeft ? meter.x + i * width : meter.xMax - (i + 1) * width) + 2f, meter.y, width - 4f, meter.height), i < stand.Done ? Colors.Blue : new Color(1f, 1f, 1f, 0.2f));
    }

    private void DrawHeld(Attack attack, Rect area, DuelSide side, double time, bool isPlayer, bool isNext, bool isTooLate)
    {
        var strength = isTooLate ? 0.35f : 1f;
        if (!isNext)
        {
            _sheet.Fill(area, new Color(1f, 1f, 1f, 0.12f * strength));
            _sheet.Icon(area.center.x - 21f, area.center.y - 21f, 42f, attack, new Color(1f, 1f, 1f, 0.9f * strength));
            return;
        }

        // It has just been won, so it comes up from the line on which the notes are played.
        var flown = Mathf.Clamp01((float)(time - side.State.WonAt) / PrizeSeconds);
        var icon = new Vector2(side.IsLeft ? area.x + 28f : area.xMax - 28f, area.center.y);
        if (flown < 1f)
        {
            var (place, size) = (Vector2.Lerp(HighwayPicture.PlaceOf(_sheet, side.Highway, 0f, 0f), icon, flown), Mathf.Lerp(120f, 44f, flown));
            _sheet.Icon(place.x - size / 2f, place.y - size / 2f, size, attack, Color.white);
            return;
        }

        var color = isPlayer ? Colors.Blue : Colors.Orange;
        _sheet.Fill(area, new Color(color.r, color.g, color.b, strength));
        _sheet.Icon(icon.x - 22f, icon.y - 22f, 44f, attack, Color.black);
        _sheet.Text(new Rect(side.IsLeft ? area.x + 58f : area.x, area.y, area.width - 58f, area.height), Duel.NameOf(attack).ToUpperInvariant(), Typeface.Title, 40, Color.black, side.IsLeft ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
    }

    /// <summary>A black screen in a metal frame that catches the light at the top, like the plates of the game's own highway.</summary>
    private void DrawPlate(Rect area)
    {
        _sheet.Box(new Rect(area.x - 5f, area.y - 5f, area.width + 10f, area.height + 10f), Metal, new Color(0f, 0f, 0f, 0.8f));
        _sheet.Fill(new Rect(area.x, area.y - 4f, area.width, 2f), new Color(1f, 1f, 1f, 0.35f));
        _sheet.Box(area, new Color(Backing.r, Backing.g, Backing.b, 1f), new Color(0f, 0f, 0f, 1f));
    }

    /// <summary>How long the player has to win. After that comes Death Drain.</summary>
    private void DrawTimeLeft(DuelBattle battle, float middle)
    {
        var isDraining = battle.Duel.IsDraining;
        var whole = (int)Math.Ceiling(battle.Remaining);
        var pulse = _pulses ? LastSeconds.Pulse(battle.Remaining, isClose: false) : 0f;
        var box = new Rect(middle - 90f, PanelTop, 180f, PanelHeight);
        DrawPlate(box);
        _sheet.Text(new Rect(box.x, box.y + 14f, box.width, 70f), $"{whole / 60}:{whole % 60:00}", Typeface.Title, 70 + (int)(14f * pulse), isDraining ? Colors.Red : whole <= 30 ? Color.Lerp(Colors.Orange, Color.white, 0.7f * pulse) : Color.white, TextAnchor.MiddleCenter);
        _sheet.Text(new Rect(box.x, box.y + 92f, box.width, 34f), isDraining ? "TIME'S UP" : "TIME LEFT", Typeface.Title, 32, isDraining ? Colors.Red : Colors.Dim, TextAnchor.MiddleCenter);
    }

    /// <summary>Between the two highways, because it is about both.</summary>
    private void Draw(Call call, double time)
    {
        var seconds = call.Detail is null ? CallSeconds : DetailSeconds;
        var age = (float)(time - call.At);
        if (age < 0f || age >= seconds) return;
        var strength = Math.Clamp(Math.Min(age / 0.12f, (seconds - age) / 0.3f), 0f, 1f);
        var text = call.Text.ToUpperInvariant();
        var width = Math.Max(_sheet.Measure(text, Typeface.Title, 72).x, call.Detail is { } more ? _sheet.Measure(more, Typeface.Body, 32).x : 0f) + 60f;
        var box = new Rect((_sheet.Width - width) / 2f, 186f, width, call.Detail is null ? 84f : 132f);
        var color = call.IsGood ? Colors.Blue : Colors.Orange;
        _sheet.Fill(box, new Color(Backing.r, Backing.g, Backing.b, 0.96f * strength));
        _sheet.Text(new Rect(box.x, box.y, box.width, 84f), text, Typeface.Title, 72, new Color(color.r, color.g, color.b, strength), TextAnchor.MiddleCenter);
        if (call.Detail is { } detail) _sheet.Text(new Rect(box.x, box.y + 78f, box.width, 44f), detail, Typeface.Body, 32, new Color(1f, 1f, 1f, strength), TextAnchor.MiddleCenter);
    }
}
