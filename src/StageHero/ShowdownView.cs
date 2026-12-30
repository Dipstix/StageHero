using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws a boss battle of The Last Signal over the game's two note highways: at the top the crowd, which goes to one side or the other,
/// with how well both play, and below that the attacks. The player is blue and the boss orange.
/// </summary>
internal sealed class ShowdownView
{
    private const float MeterWidth = 900f;
    private const float MeterHeight = 34f;
    private const float Top = 18f;
    private const float PlateHeight = 118f;
    private const float Margin = 18f;
    private const float SignTop = 330f;
    private const float CallTop = 214f;
    private const float CallSeconds = 1.8f;
    private const float DetailSeconds = 4f;
    private const float MoveSeconds = 0.35f;
    private const float SlotTop = 139f;
    private const float SlotPitch = 76f;
    private const float FlySeconds = 0.35f;
    private const float LeadSeconds = 1f;
    private const float FollowPerSecond = 0.6f;

    private readonly Sheet _sheet = new("boss battle", 28990); // under the boss's own signs
    private readonly AttackPicture _attacks;
    private readonly bool _pulses;
    private ShowdownBattle? _battle;
    private float _shown = 0.5f;
    private Shot? _shot;
    private int _sentFrom;

    /// <param name="pulses">False for a clock and a bar that do not beat.</param>
    public ShowdownView(bool pulses)
    {
        _attacks = new AttackPicture(_sheet, SignTop, isShowdown: true);
        _pulses = pulses;
    }

    public void Update(SongPlayer player)
    {
        var battle = player.Active && GameScenes.InSong && !player.IsPaused && player.IntroAge is null ? player.Guitars.Battle as ShowdownBattle : null;
        if (battle is not { Rules: { } rules } || battle.Sides is not var (you, boss) || you.Highway == null || boss.Highway == null)
        {
            _sheet.Hide();
            return;
        }

        if (_battle != battle)
        {
            _battle = battle;
            _shown = (float)rules.Crowd;
        }

        _shown = Mathf.MoveTowards(_shown, (float)rules.Crowd, FollowPerSecond * Time.unscaledDeltaTime); // the eye can follow it

        _sheet.Begin();
        var time = battle.Time;
        DrawCrowd(battle, rules, you, boss, time);
        if (rules.Call is { } call) Draw(call, time);
        var middles = (You: MiddleOf(you), Boss: MiddleOf(boss));
        _attacks.Draw(you, middles.You, time, isPlayer: true, battle.NameOf);
        _attacks.Draw(boss, middles.Boss, time, isPlayer: false, Showdown.NameAtBoss);
        DrawLoaded(you, middles.You, time);
        LightLead(rules.LastLead, you, time);
        if (rules.LastShot is { } shot)
        {
            if (shot != _shot) (_shot, _sentFrom) = (shot, Math.Min(you.State.Held.Count, Duellist.MostHeld - 1)); // the box that has just become empty
            _attacks.DrawBolt(shot, shot.ByPlayer ? new Vector2(middles.You + (_sentFrom - (Duellist.MostHeld - 1) / 2f) * SlotPitch, SlotTop + SlotPitch) : new Vector2(middles.Boss, SignTop - 40f), shot.ByPlayer ? boss : you, (float)(time - shot.At));
        }

        _sheet.End();
    }

    public void Hide() => _sheet.Hide();

    private float MiddleOf(DuelSide side) => HighwayPicture.PlaceOf(_sheet, side.Highway, 0f, 6f).x;

    /// <summary>One bar for both. Each has their own side of it, the same as their highway.</summary>
    private void DrawCrowd(ShowdownBattle battle, Showdown rules, DuelSide you, DuelSide boss, double time)
    {
        var plate = new Rect((_sheet.Width - MeterWidth) / 2f - Margin, Top, MeterWidth + 2f * Margin, PlateHeight);
        _sheet.Fill(plate, new Color(0.005f, 0.008f, 0.02f, 0.94f));
        var meter = new Rect(plate.x + Margin, plate.yMax - Margin - MeterHeight, MeterWidth, MeterHeight);
        DrawName(you, "You", Colors.Blue, meter);
        DrawName(boss, battle.BossName, Colors.Orange, meter);

        var isAhead = rules.Crowd > 0.5;
        var left = (int)Math.Ceiling(rules.RemainingAt(time));
        var isClose = LastSeconds.IsClose(rules.Crowd);
        var pulse = _pulses && rules.Result == DuelResult.None ? LastSeconds.Pulse(rules.RemainingAt(time), isClose) : 0f;
        _sheet.Text(new Rect(meter.center.x - 90f, plate.y + 8f, 180f, 50f), $"{left / 60}:{left % 60:00}", Typeface.Title, 46 + (int)(12f * pulse), left <= 30 ? Color.Lerp(Colors.Orange, Color.white, 0.7f * pulse) : Color.white, TextAnchor.MiddleCenter);

        var part = you.IsLeft ? _shown : 1f - _shown;
        var edge = meter.x + meter.width * part;
        var (leftColor, rightColor) = you.IsLeft ? (Colors.Blue, Colors.Orange) : (Colors.Orange, Colors.Blue);
        _sheet.Fill(new Rect(meter.x, meter.y, edge - meter.x, meter.height), leftColor);
        _sheet.Fill(new Rect(edge, meter.y, meter.xMax - edge, meter.height), rightColor);
        _sheet.Fill(new Rect(meter.x, meter.y + 3f, meter.width, 7f), new Color(1f, 1f, 1f, 0.22f)); // shines like glass

        // The side that a mistake has just helped lights up.
        var age = (float)(time - rules.LastMove.At);
        if (age is >= 0f and < MoveSeconds)
        {
            var toLeft = rules.LastMove.ToPlayer == you.IsLeft;
            var lit = toLeft ? new Rect(meter.x, meter.y, edge - meter.x, meter.height) : new Rect(edge, meter.y, meter.xMax - edge, meter.height);
            _sheet.Fill(lit, new Color(1f, 1f, 1f, 0.35f * (1f - age / MoveSeconds)));
        }

        if (rules.Stand is { } stand) DuelView.DrawStand(_sheet, meter, stand, you.IsLeft);

        // Nearly out: the whole plate beats red.
        if (rules.Crowd < 0.2)
        {
            var beat = _pulses ? 0.5f + 0.5f * Mathf.Sin((float)(time % 0.8 / 0.8) * 2f * Mathf.PI) : 0.5f;
            _sheet.Box(plate, Color.clear, PageParts.Faded(Colors.Red, 0.4f + 0.6f * beat));
            HighwayPicture.LightEdges(_sheet, you.Highway, PageParts.Faded(Colors.Red, 0.15f + 0.5f * beat));
        }

        // The middle, which the player has to be past at the end. It is only marked above and below, so that it is not taken for the edge.
        foreach (var y in new[] { meter.y - 9f, meter.yMax + 1f }) _sheet.Fill(new Rect(meter.center.x - 6f, y, 12f, 8f), isAhead ? Colors.Blue : Colors.Orange);

        // While both can still win, the place where they meet beats like a heart. All of it stays on the plate.
        var push = isClose ? pulse : 0f;
        if (push > 0f)
        {
            _sheet.Fill(new Rect(meter.x, meter.y, meter.width, meter.height), new Color(1f, 1f, 1f, 0.16f * push));
            _sheet.Fill(new Rect(edge - 5f - 22f * push, meter.y, 10f + 44f * push, meter.height), new Color(1f, 1f, 1f, 0.5f * push));
        }

        var (thick, high) = (3f + 3f * push, 5f + 7f * push);
        _sheet.Fill(new Rect(edge - thick - 2f, meter.y - high, 2f * thick + 4f, meter.height + 2f * high), Color.black);
        _sheet.Fill(new Rect(edge - thick, meter.y - high, 2f * thick, meter.height + 2f * high), Color.white);
    }

    /// <summary>The attacks that wait. The one that goes next is lit. A new one flies up along the edge of the highway, clear of the notes.</summary>
    private void DrawLoaded(DuelSide you, float middle, double time)
    {
        var held = you.State.Held;
        var beat = 0.75f + 0.25f * Mathf.Sin((float)(time % 0.6 / 0.6) * 2f * Mathf.PI);
        for (var i = 0; i < Duellist.MostHeld; i++)
        {
            var box = new Rect(middle + (i - Duellist.MostHeld / 2f) * SlotPitch + 3f, SlotTop, SlotPitch - 6f, SlotPitch - 6f);
            if (i >= held.Count)
            {
                _sheet.Box(box, new Color(0.005f, 0.008f, 0.02f, 0.75f), new Color(1f, 1f, 1f, 0.55f)); // also seen in front of a bright stage
                continue;
            }

            var isNext = i == held.Count - 1;
            var flown = isNext ? Mathf.Clamp01((float)(time - you.State.WonAt) / FlySeconds) : 1f;
            var (from, size) = (HighwayPicture.PlaceOf(_sheet, you.Highway, -HighwayPicture.HalfWidth, 0f), Mathf.Lerp(110f, 56f, flown));
            var place = Vector2.Lerp(from, box.center, flown);
            if (flown >= 1f) _sheet.Box(box, isNext ? PageParts.Faded(Colors.Blue, beat) : new Color(0.005f, 0.008f, 0.02f, 0.94f), Colors.Blue);
            _attacks.DrawIcon(held[i], place.x - size / 2f, place.y - size / 2f, size, flown < 1f ? Colors.Blue : isNext ? Color.black : Color.white); // white on the highway would be a dead fret
        }
    }

    /// <summary>The edges of the player's highway say who has taken the lead, because that is where they look.</summary>
    private void LightLead(LeadChange? lead, DuelSide you, double time)
    {
        var age = lead is null ? -1f : (float)(time - lead.At);
        if (age is >= 0f and < LeadSeconds) HighwayPicture.LightEdges(_sheet, you.Highway, PageParts.Faded(lead!.ToPlayer ? Colors.Blue : Colors.Orange, 0.9f * (1f - age / LeadSeconds)));
    }

    /// <summary>With how many of their notes they have hit, so that it can be seen who plays better. It is small and grey, or it would look like their part of the crowd.</summary>
    private void DrawName(DuelSide side, string name, Color color, Rect meter)
    {
        var (hit, missed) = side.Count();
        var share = hit + missed == 0 ? "" : $"{100 * hit / (hit + missed)}% hit";
        var text = name.ToUpperInvariant();
        var width = _sheet.Measure(text, Typeface.Title, 40).x;
        var (area, anchor) = side.IsLeft ? (new Rect(meter.x, Top + 10f, 400f, 48f), TextAnchor.MiddleLeft) : (new Rect(meter.xMax - 400f, Top + 10f, 400f, 48f), TextAnchor.MiddleRight);
        _sheet.Text(area, text, Typeface.Title, 40, color, anchor);
        var next = side.IsLeft ? new Rect(area.x + width + 16f, area.y, 120f, area.height) : new Rect(area.xMax - width - 136f, area.y, 120f, area.height);
        _sheet.Text(next, share, Typeface.Title, 28, Colors.Dim, anchor);
    }

    /// <summary>Between the two highways, because it is about both.</summary>
    private void Draw(Call call, double time)
    {
        var seconds = call.Detail is null ? CallSeconds : DetailSeconds;
        var age = (float)(time - call.At);
        if (age < 0f || age >= seconds) return;
        var strength = Math.Clamp(Math.Min(age / 0.12f, (seconds - age) / 0.3f), 0f, 1f);
        var text = call.Text.ToUpperInvariant();
        var width = Math.Max(_sheet.Measure(text, Typeface.Title, 64).x, call.Detail is { } more ? _sheet.Measure(more, Typeface.Body, 30).x : 0f) + 60f;
        var box = new Rect((_sheet.Width - width) / 2f, CallTop, width, call.Detail is null ? 76f : 122f);
        _sheet.Fill(box, new Color(0.005f, 0.008f, 0.02f, 0.95f * strength));
        _sheet.Text(new Rect(box.x, box.y, box.width, 76f), text, Typeface.Title, 64, PageParts.Faded(call.IsGood ? Colors.Blue : Colors.Orange, strength), TextAnchor.MiddleCenter);
        if (call.Detail is { } detail) _sheet.Text(new Rect(box.x, box.y + 70f, box.width, 42f), detail, Typeface.Body, 30, PageParts.Faded(Color.white, strength), TextAnchor.MiddleCenter);
    }
}
