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

    // The colours of the game's own notes, from green to orange, as the player sees them from the front.
    private static readonly Dictionary<NoteKind, Paint[]> Usual = new()
    {
        [NoteKind.Strum] = new Paint[] { new(20, 182, 57), new(172, 20, 38), new(199, 191, 23), new(22, 121, 192), new(191, 79, 22) },
        [NoteKind.Hopo] = new Paint[] { new(19, 187, 59), new(178, 20, 39), new(205, 196, 23), new(22, 126, 198), new(197, 83, 22) },
        [NoteKind.Tap] = new Paint[] { new(19, 81, 39), new(81, 2, 15), new(95, 94, 9), new(5, 76, 86), new(88, 49, 3) },
    };

    // What is left of red, green and blue light for people who cannot see one of them (Machado and others, 2009).
    private static readonly Dictionary<string, double[]> ColourBlind = new()
    {
        ["protanopia"] = new[] { 0.152286, 1.052583, -0.204868, 0.114503, 0.786281, 0.099216, -0.003882, -0.048116, 1.051998 },
        ["deuteranopia"] = new[] { 0.367322, 0.860646, -0.227968, 0.280085, 0.672501, 0.047413, -0.011820, 0.042940, 0.968881 },
        ["tritanopia"] = new[] { 1.255528, -0.076749, -0.178779, -0.078411, 0.930809, 0.147602, 0.004733, 0.691367, 0.303900 },
    };

    // The pieces of the picture that are the side of a body: the kind, the colour, and where the middle is.
    private static readonly (NoteKind Kind, int Color, double X, double Y)[] Bodies = Enumerable.Range(0, 5)
        .SelectMany(fret => new[] { (NoteKind.Strum, fret, (fret + 0.5) * 204.8, 831.4), (NoteKind.Tap, fret, (fret + 0.5) * 204.8, 626.4) })
        .Append((NoteKind.Strum, NoteArt.PowerColor, 921.6, 421.6)) // for all notes with a black ring while Stage Power is on
        .Append((NoteKind.Tap, NoteArt.PowerColor, 921.6, 216)).ToArray();

    private static readonly ConcurrentDictionary<string, Lazy<PicturePixels>> Drawn = new();

    public static IEnumerable<object[]> Looks => NoteArt.Ids.Select(id => new object[] { id });

    [Fact]
    public void Every_look_for_notes_that_has_no_effects_can_be_drawn() =>
        Assert.Equal(Array.Empty<string>(), LookCatalogue.Ready.Where(look => look.Kind == LookKind.Notes && look.Effects.Count == 0).Select(look => look.Id).Except(NoteArt.Ids));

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

    /// <summary>Nobody should find our notes harder to read than the game's own.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void They_are_as_easy_to_tell_apart_for_people_who_are_colour_blind(string id)
    {
        var worse = new List<string>();
        foreach (var kind in Enum.GetValues<NoteKind>()) foreach (var (name, sight) in ColourBlind)
        {
            var (ours, usual) = (Enumerable.Range(0, 5).Select(fret => Through(sight, BodyOf(id, fret, kind))).ToList(), Usual[kind].Select(paint => Through(sight, paint)).ToList());
            for (var a = 0; a < 5; a++) for (var b = a + 1; b < 5; b++)
            {
                var (now, before) = (Distance(ours[a], ours[b]), Distance(usual[a], usual[b]));
                if (now < before - 0.5) worse.Add($"{kind} with {name}: frets {a} and {b} are {now:0.0} apart, and {before:0.0} in the game."); // nobody sees a step of less than 1
            }
        }

        Assert.True(worse.Count == 0, string.Join("\n", worse));
    }

    /// <summary>A strum has a grey cap in a black ring, a note without one a white cap in a black ring, and a tap a dark cap in a white ring.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void The_three_kinds_differ_as_in_the_game(string id)
    {
        double Cap(NoteKind kind) => Light(Average(id, Green, kind, 0, 0.5));
        double Ring(NoteKind kind) => Light(Average(id, Green, kind, 0.5, 0.7));
        Assert.InRange(Cap(NoteKind.Strum), 45, 62); // the game's own are 80, 100 and 23. A strum is darker here, so that it is far from white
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
    [InlineData(74, 60, 130)] // the cap of a strum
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

    /// <summary>Each body in the picture has the colour that it should, and is the right way round.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void Each_body_is_drawn_in_its_own_piece(string id) => Assert.All(Bodies, body =>
    {
        var turns = Enumerable.Range(0, 120).Select(step => (step + 0.5) * Math.PI / 60).ToList();
        var drawn = turns.Select(turn => Mix(Parts.Select(part => OnSide(id, body.X, body.Y, turn, part)))).ToList();
        var meant = turns.Select(turn => Mix(Parts.Select(part => NoteArt.FromAbove(id, body.Color, (0.7 + 0.24 * part) * Math.Sin(turn), -(0.7 + 0.24 * part) * Math.Cos(turn), body.Kind)))).ToList();
        Assert.InRange(Distance(Mix(drawn), Mix(meant)), 0, 13); // the closest two frets are twice as far from each other
        if (meant.Max(Light) - meant.Min(Light) > 4) Assert.InRange(AreAlike(drawn, meant), 0.5, 1); // some look the same from all sides
    });

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_black_ring_is_the_right_way_round(string id)
    {
        var turns = Enumerable.Range(0, 120).Select(step => (step + 0.5) * Math.PI / 60).ToList();
        var drawn = turns.Select(turn => Mix(Parts.Select(part => Pixel(id, 307.2 - 196 * (0.24 + 0.07 * part) * Math.Cos(turn), 626.4 + 196 * (0.24 + 0.07 * part) * Math.Sin(turn))))).ToList();
        var meant = turns.Select(turn => Mix(Parts.Select(part => NoteArt.FromAbove(id, Green, (0.5 + 0.2 * part) * Math.Sin(turn), -(0.5 + 0.2 * part) * Math.Cos(turn))))).ToList();
        Assert.InRange(AreAlike(drawn, meant), 0.5, 1);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void Caps_point_to_the_player(string id)
    {
        foreach (var (kind, x, y, size) in new[] { (NoteKind.Strum, 74, 100.5, 221.7), (NoteKind.Tap, 74, 246.7, 221.7) })
        {
            var (sin, cos) = Math.SinCos(0.0886); // the game's caps are turned by a quarter and about 5 degrees in the picture
            var off = Around(0, 0.48).Average(place =>
            {
                var (right, away) = (place.X * 0.4, place.Y * 0.4); // the top of a cap is 0.2 wide on the highway, and half of the note from above
                var drawn = Pixel(id, x + size * (right * sin - away * cos), y - size * (right * cos + away * sin));
                return Math.Abs(Middle(drawn) - Middle(NoteArt.FromAbove(id, Green, place.X, place.Y, kind)));
            });
            Assert.InRange(off, 0, 3);
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_edge_at_the_bottom_is_bright(string id)
    {
        var edge = Mix(Enumerable.Range(6, 1014).SelectMany(x => new[] { 955, 963, 971, 979, 987 }.Select(y => Pixel(id, x, y))));
        Assert.InRange(Light(edge), 60, 90);
        Assert.InRange(Strength(edge), 0, 8); // the same for all frets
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
        var plan = LanePlan.For(new Worn(null, "notes.vinyl", null), "foreman", isOnline: false, burns: false);
        Assert.Equal(("notes.vinyl", null, "lane.site"), (plan.Notes?.Id, plan.Player?.Id, plan.Boss?.Id));
        Assert.Equal(new[] { "lane.site", "notes.vinyl" }, plan.Pictures);
        Assert.True(LanePlan.For(new Worn(null, "notes.vinyl", null), null, isOnline: true, burns: false).IsEmpty);
    }

    [Fact]
    public void Open_and_missed_notes_and_the_glow_of_Stage_Power_stay_as_they_are() =>
        Assert.All(new[] { "Kick_Default", "Kick_SP", "Kick_Octane", "Missed_Default", "Octane_Border", "Notewrapmesh_UVed", "Red_Drum" }, name => Assert.False(NoteShapes.IsOurs(name, 1090)));

    /// <summary>All shapes that the game has for notes on the five frets, counted in the game. With one too few or a wrong number, nobody would see our notes.</summary>
    [Fact]
    public void Our_picture_is_for_these_shapes_and_no_others()
    {
        var shapes = new Dictionary<string, int>
        {
            ["Green_Default"] = 1086, ["Red_Default"] = 1090, ["Yellow_Default"] = 1086, ["Blue_Default"] = 1082, ["Orange_Default"] = 1082, ["Octane_Default"] = 1082,
            ["Green_HOPO"] = 1114, ["Red_HOPO"] = 1114, ["Yellow_HOPO"] = 1114, ["Blue_HOPO"] = 1114, ["Orange_HOPO"] = 1114, ["Octane_HOPO"] = 1114,
            ["Green_Tap"] = 1086, ["Red_Tap"] = 1094, ["Yellow_Tap"] = 1086, ["Blue_Tap"] = 1086, ["Orange_Tap"] = 1086, ["Octane_Tap_Default"] = 1086,
        };
        Assert.Equal(shapes.Count, NoteShapes.Count);
        Assert.All(shapes, shape => Assert.True(NoteShapes.IsOurs(shape.Key, shape.Value)));
        Assert.All(shapes, shape => Assert.Throws<InvalidOperationException>(() => NoteShapes.IsOurs(shape.Key, shape.Value + 1)));
    }

    /// <summary>The picture has millions of places, so what one of them leaves behind in memory adds up while a song loads.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void Drawing_leaves_little_behind(string id)
    {
        var places = Around(0, 1).ToList();
        var kinds = Enum.GetValues<NoteKind>();
        void DrawAll() { foreach (var place in places) foreach (var kind in kinds) NoteArt.FromAbove(id, Red, place.X, place.Y, kind); }
        DrawAll();
        var before = GC.GetAllocatedBytesForCurrentThread();
        DrawAll();
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, places.Count);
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

    /// <summary>One place of the picture, in the measure of the game's own.</summary>
    private static Paint Pixel(string id, double x, double y)
    {
        var (bytes, scale) = (Picture(id).Bytes, NoteArt.Size / 1024);
        var at = ((NoteArt.Size - 1 - (int)(y * scale)) * NoteArt.Size + (int)(x * scale)) * 4;
        return new Paint(bytes[at], bytes[at + 1], bytes[at + 2]);
    }

    private static readonly double[] Parts = Enumerable.Range(0, 12).Select(step => (step + 0.5) / 12).ToArray();

    /// <summary>A place on the side of a body in the picture. It goes from an oval at the top to nearly a square at the bottom, and its front is on the left.</summary>
    /// <param name="turn">From the front.</param>
    /// <param name="part">0 is the top and 1 the bottom.</param>
    private static Paint OnSide(string id, double x, double y, double turn, double part)
    {
        var (across, along) = (Math.Sin(turn), -Math.Cos(turn));
        var top = 1 / Math.Sqrt(Math.Pow(across / 0.358, 2) + Math.Pow(along / 0.316, 2));
        var bottom = 1 / Math.Cbrt(Math.Pow(Math.Abs(across) / 0.386, 3) + Math.Pow(Math.Abs(along) / 0.347, 3));
        var away = 240 * (top + part * (bottom - top));
        return Pixel(id, x + away * along, y + away * across);
    }

    /// <summary>1 if two rows get lighter and darker at the same places, and about 0 if they have nothing to do with each other.</summary>
    private static double AreAlike(IReadOnlyCollection<Paint> one, IReadOnlyCollection<Paint> other)
    {
        var (a, b) = (one.Select(Light).ToList(), other.Select(Light).ToList());
        var (middleA, middleB) = (a.Average(), b.Average());
        return a.Zip(b, (x, y) => (x - middleA) * (y - middleB)).Sum() / Math.Sqrt(a.Sum(x => (x - middleA) * (x - middleA)) * b.Sum(y => (y - middleB) * (y - middleB)));
    }

    /// <summary>A colour as somebody sees it who is colour-blind.</summary>
    private static Paint Through(double[] sight, Paint paint)
    {
        var light = new[] { paint.Red, paint.Green, paint.Blue }.Select(LaneArt.ToLight).ToArray();
        double Part(int row) => LaneArt.FromLight(Math.Clamp(Enumerable.Range(0, 3).Sum(i => sight[row * 3 + i] * light[i]), 0, 1));
        return new Paint(Part(0), Part(1), Part(2));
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
