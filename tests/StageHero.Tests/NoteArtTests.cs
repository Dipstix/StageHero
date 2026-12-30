using System.Collections.Concurrent;
using StageHero.Look;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

/// <summary>Our notes may look like anything, but the player has to read them as quickly as the game's own.</summary>
public class NoteArtTests
{
    private const int Green = 0, Red = 1, Orange = 4;

    // How strong the game's own five colours are on the front of a note, and how far the two that are most alike are from each other.
    private static readonly double[] UsualStrength = { 80, 66, 75, 44, 66 };
    private const double UsualDistance = 27;

    private static readonly ConcurrentDictionary<string, Lazy<PicturePixels>> Drawn = new();

    public static IEnumerable<object[]> Looks => NoteArt.Ids.Select(id => new object[] { id });

    [Fact]
    public void Every_look_for_notes_that_is_ready_can_be_drawn() =>
        Assert.Equal(LookCatalogue.Ready.Where(look => look.Kind == LookKind.Notes).Select(look => look.Id).OrderBy(id => id), NoteArt.Ids.OrderBy(id => id));

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_five_colours_are_as_strong_as_the_games_own(string id) =>
        Assert.All(Enumerable.Range(0, 5), fret => Assert.InRange(Strength(BodyOf(id, fret, NoteKind.Strum)), UsualStrength[fret] - 2, 120));

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_five_colours_are_as_easy_to_tell_apart(string id)
    {
        foreach (var kind in Enum.GetValues<NoteKind>())
        {
            var frets = Enumerable.Range(0, 5).Select(fret => BodyOf(id, fret, kind)).ToList();
            for (var a = 0; a < 5; a++) for (var b = a + 1; b < 5; b++) Assert.True(Distance(frets[a], frets[b]) >= UsualDistance, $"{kind}: frets {a} and {b} are only {Distance(frets[a], frets[b]):0} apart.");
        }
    }

    /// <summary>A strum has a grey cap in a black ring, a note without one a white cap in a black ring, and a tap a dark cap in a white ring.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void The_three_kinds_differ_as_in_the_game(string id)
    {
        double Cap(NoteKind kind) => Light(Average(id, Green, kind, 0, 0.5));
        double Ring(NoteKind kind) => Light(Average(id, Green, kind, 0.5, 0.7));
        Assert.InRange(Cap(NoteKind.Strum), 70, 86); // the game's own are 80, 100 and 23
        Assert.InRange(Cap(NoteKind.Hopo), 96, 100);
        Assert.InRange(Cap(NoteKind.Tap), 0, 34);
        Assert.InRange(Ring(NoteKind.Strum), 0, 26);
        Assert.InRange(Ring(NoteKind.Hopo), 0, 26);
        Assert.InRange(Ring(NoteKind.Tap), 98, 100);
        Assert.All(Enumerable.Range(0, 5), fret => Assert.True(Darkest(id, fret, NoteKind.Tap) < 8 && Darkest(id, fret, NoteKind.Strum) > 15));
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void Notes_glow_like_embers_while_Stage_Power_is_on(string id)
    {
        var embers = Around(0.72, 0.92).Select(place => NoteArt.FromAbove(id, NoteArt.PowerColor, place.X, place.Y)).ToList();
        var greens = embers.Select(paint => paint.Green).OrderBy(green => green).ToList();
        Assert.True(greens[greens.Count * 9 / 10] - greens[greens.Count / 10] > 60); // from orange to yellow, which no fret has
        Assert.All(new[] { Red, Orange }, fret => Assert.True(Distance(BodyOf(id, NoteArt.PowerColor, NoteKind.Strum), BodyOf(id, fret, NoteKind.Strum)) > 12));
    }

    /// <summary>The game shows a piece of the picture for each part of a note. Those are where they are in the game's own.</summary>
    [Theory]
    [InlineData(74, 60, 186)] // the cap of a strum
    [InlineData(74, 200, 50)] // of a tap
    [InlineData(103, 634, 255)] // of a note without a strum
    [InlineData(118, 627, 255)] // the ring of a tap
    [InlineData(360, 627, 30)] // the black ring
    [InlineData(500, 12, 8)] // the gap above the edge
    public void Each_piece_is_where_the_game_looks_for_it(int x, int y, int light)
    {
        foreach (var id in NoteArt.Ids) Assert.InRange(Middle(PixelsAt(id, x, y, 3)), light - 45, light + 45);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_front_of_each_body_has_the_colour_of_its_fret(string id)
    {
        for (var fret = 0; fret < 5; fret++)
        {
            var middle = (fret + 0.5) * 204.8;
            var strum = PixelsAt(id, (int)(middle - 80), 831, 2);
            var others = Enumerable.Range(0, 5).OrderBy(other => Distance(strum, BodyOf(id, other, NoteKind.Strum))).ToList();
            Assert.Equal(fret, others[0]);
            Assert.InRange(Middle(PixelsAt(id, (int)middle, (int)(831.4 - 73), 0)), 130, 255); // the white line on top of it
        }
    }

    /// <summary>The game blends notes with what is behind them, so a hole in the alpha would be a hole in the note.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void Notes_are_solid(string id)
    {
        var bytes = Picture(id).Bytes;
        for (var at = 3; at < bytes.Length; at += 4) if (bytes[at] != 255) Assert.Fail($"There is a hole at {at / 4}.");
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void A_shop_gets_colours_that_fit_in_a_picture(string id) => Assert.All(
        Enumerable.Range(0, 5).SelectMany(fret => Around(0, 1).Select(place => NoteArt.FromAbove(id, fret, place.X, place.Y))),
        paint => Assert.True(new[] { paint.Red, paint.Green, paint.Blue }.All(part => part is >= 0 and <= 255)));

    [Fact]
    public void The_player_wears_them_and_the_boss_does_not()
    {
        var plan = LanePlan.For(new Worn(null, "notes.vinyl", null), "foreman", isOnline: false);
        Assert.Equal(("notes.vinyl", null, "lane.site"), (plan.Notes?.Id, plan.Player?.Id, plan.Boss?.Id));
        Assert.Equal(new[] { "lane.site", "notes.vinyl" }, plan.Pictures);
        Assert.True(LanePlan.For(new Worn(null, "notes.vinyl", null), null, isOnline: true).IsEmpty);
    }

    [Fact]
    public void Open_and_missed_notes_and_the_glow_of_Stage_Power_stay_as_they_are() =>
        Assert.All(new[] { "Kick_Default", "Kick_SP", "Kick_Octane", "Missed_Default", "Octane_Border", "Notewrapmesh_UVed", "Red_Drum" }, name => Assert.False(NoteShapes.IsOurs(name, 1090)));

    [Fact]
    public void A_note_with_another_shape_is_left_alone()
    {
        Assert.True(NoteShapes.IsOurs("Red_Default", 1090));
        Assert.Throws<InvalidOperationException>(() => NoteShapes.IsOurs("Red_Default", 1200));
    }

    private static PicturePixels Picture(string id) => Drawn.GetOrAdd(id, _ => new Lazy<PicturePixels>(() => NoteArt.Draw(id))).Value;

    /// <summary>The average around a place, in the measure of the game's own picture, from its top left.</summary>
    private static Paint PixelsAt(string id, int x, int y, int around)
    {
        var picture = Picture(id);
        var scale = NoteArt.Size / 1024;
        return Mix(from down in Enumerable.Range((y - around) * scale, (2 * around + 1) * scale)
                   from right in Enumerable.Range((x - around) * scale, (2 * around + 1) * scale)
                   let at = ((NoteArt.Size - 1 - down) * NoteArt.Size + right) * 4
                   select new Paint(picture.Bytes[at], picture.Bytes[at + 1], picture.Bytes[at + 2]));
    }

    /// <summary>What the player sees of the body: its side to the front.</summary>
    private static Paint BodyOf(string id, int fret, NoteKind kind) =>
        Mix(Around(0.7, 0.94).Where(place => place.Y < 0 && Math.Abs(place.X) < -place.Y).Select(place => NoteArt.FromAbove(id, fret, place.X, place.Y, kind)));

    private static double Darkest(string id, int fret, NoteKind kind) => Around(0.72, 0.92).Min(place => Light(NoteArt.FromAbove(id, fret, place.X, place.Y, kind)));

    private static Paint Average(string id, int fret, NoteKind kind, double from, double to) => Mix(Around(from, to).Select(place => NoteArt.FromAbove(id, fret, place.X, place.Y, kind)));

    private static IEnumerable<(double X, double Y)> Around(double inner, double outer) =>
        from x in Enumerable.Range(-60, 121) from y in Enumerable.Range(-60, 121) let away = Math.Sqrt(x * x + y * y) / 60 where away >= inner && away < outer select (x / 60.0, y / 60.0);

    /// <summary>What is left of many small colours far away.</summary>
    private static Paint Mix(IEnumerable<Paint> paints)
    {
        var all = paints.ToList();
        double Part(Func<Paint, double> part) => LaneArt.FromLight(all.Average(paint => LaneArt.ToLight(Math.Clamp(part(paint), 0, 255))));
        return new Paint(Part(paint => paint.Red), Part(paint => paint.Green), Part(paint => paint.Blue));
    }

    private static double Middle(Paint paint) => (paint.Red + paint.Green + paint.Blue) / 3;

    private static double Distance(Paint a, Paint b)
    {
        var ((l1, a1, b1), (l2, a2, b2)) = (Seen(a), Seen(b));
        return Math.Sqrt((l1 - l2) * (l1 - l2) + (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2));
    }

    private static double Strength(Paint paint) => Seen(paint) is var (_, a, b) ? Math.Sqrt(a * a + b * b) : 0;

    private static double Light(Paint paint) => Seen(paint).Light;

    /// <summary>A colour as people see it (CIE Lab): how light it is, and two parts for its tone, with the same steps everywhere.</summary>
    private static (double Light, double A, double B) Seen(Paint paint)
    {
        var (r, g, b) = (LaneArt.ToLight(Math.Clamp(paint.Red, 0, 255)), LaneArt.ToLight(Math.Clamp(paint.Green, 0, 255)), LaneArt.ToLight(Math.Clamp(paint.Blue, 0, 255)));
        var (x, y, z) = (Part((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.9505), Part(0.2126 * r + 0.7152 * g + 0.0722 * b), Part((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.089));
        return (116 * y - 16, 500 * (x - y), 200 * (y - z));

        static double Part(double value) => value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16 / 116.0;
    }
}
