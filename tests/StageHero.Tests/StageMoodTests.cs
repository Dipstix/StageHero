using StageHero.Figures;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

public class StageMoodTests
{
    private const double Frame = 1 / 60.0;

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.1)]
    [InlineData(4.4)]
    public void There_are_never_more_than_two_pulses_a_second(double beatsASecond)
    {
        var mood = new StageMood(pulses: true);
        var (last, pulses) = (0.0, 0);
        for (var time = 0.0; time < 20; time += Frame)
        {
            Run(mood, time, beatsASecond, isPowerOn: time > 10);
            if (mood.Pulse > last + 0.3) pulses++;
            last = mood.Pulse;
        }

        Assert.InRange(pulses, 5, 40);
    }

    [Fact]
    public void Calm_has_no_pulse_no_wave_and_moves_slowly()
    {
        var (mood, usual) = (new StageMood(pulses: false), new StageMood(pulses: true));
        for (var time = 0.0; time < 5; time += Frame)
        {
            Run(mood, time, 2, isPowerOn: time > 1);
            Run(usual, time, 2, isPowerOn: time > 1);
            Assert.Equal(0, mood.Pulse);
            Assert.True(mood.Since >= 60);
        }

        Assert.True(mood.IsCalm);
        Assert.Equal(usual.Clock / 2, mood.Clock, 6);
        Assert.Equal(1, mood.Power);
    }

    [Fact]
    public void A_streak_grows_and_ends_softly()
    {
        var mood = new StageMood(pulses: true);
        Run(mood, 0, 2, streak: StageMood.LongStreak);
        Assert.InRange(mood.Streak, 0.001, 0.1);
        for (var time = 0.0; time < 6; time += Frame) Run(mood, time, 2, streak: 500);
        Assert.InRange(mood.Streak, 0.98, 1);
        Run(mood, 6, 2, streak: 0);
        Assert.InRange(mood.Streak, 0.8, 0.999);
        for (var time = 6.0; time < 8; time += Frame) Run(mood, time, 2, streak: 0);
        Assert.InRange(mood.Streak, 0, 0.01);
    }

    [Theory]
    [InlineData(1, new int[0])] // an open note
    [InlineData(2, new[] { 0 })]
    [InlineData(4, new[] { 1 })]
    [InlineData(32, new[] { 4 })]
    [InlineData(2 | 8 | 32, new[] { 0, 2, 4 })]
    public void A_hit_shows_on_the_frets_that_were_played(int lanes, int[] frets) => Assert.Equal(frets, StageMood.FretsOf(lanes));

    [Fact]
    public void The_last_hits_are_known_with_their_place_age_and_color()
    {
        var mood = new StageMood(pulses: true);
        Assert.All(mood.Hits, value => Assert.Equal(0, value));
        mood.Hit(0);
        Run(mood, 0, 2);
        mood.Hit(4);
        Assert.Equal(new[] { -2, (float)Frame, 0, 1, 2, 0, 4, 1 }, mood.Hits.Take(8));
        for (var i = 0; i < EffectShape.Hits; i++) mood.Hit(2);
        Assert.All(Enumerable.Range(0, EffectShape.Hits), i => Assert.Equal((0, 2), (mood.Hits[i * 4], mood.Hits[i * 4 + 2])));
    }

    [Fact]
    public void Every_hit_remembers_how_far_the_notes_had_come()
    {
        var mood = new StageMood(pulses: true);
        mood.Update(false, 0, 2, 0, 12.5, Frame);
        mood.Hit(0);
        mood.Update(false, 0, 2, 0, 14, Frame);
        mood.Hit(3);
        mood.Update(false, 0, 2, 0, 20, Frame);
        Assert.Equal(new[] { 12.5f, 14, 0 }, mood.HitScrolls.Take(3));
        mood.Reset();
        Assert.All(mood.HitScrolls, value => Assert.Equal(0, value));
    }

    [Fact]
    public void In_Stage_Power_all_hits_have_its_color()
    {
        var mood = new StageMood(pulses: true);
        for (var time = 0.0; time < 1; time += Frame) Run(mood, time, 2, isPowerOn: true);
        mood.Hit(1);
        Assert.Equal((-1, StageMood.PowerColor), (mood.Hits[0], mood.Hits[2]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_the_player_chose_stays_however_slow_it_is(bool isSimple)
    {
        var mood = new StageMood(pulses: true, isSimple);
        for (var i = 0; i < 300; i++) mood.Update(false, i * 0.05, 1, 0, 0, 0.05);
        Assert.Equal(isSimple, mood.IsSimple);
    }

    [Fact]
    public void A_slow_computer_gets_simple_effects_for_good_and_one_long_wait_does_not_count()
    {
        var mood = new StageMood(pulses: true);
        for (var i = 0; i < 600; i++) mood.Update(false, 0, 2, 0, 0, i == 300 ? 2.5 : Frame);
        Assert.False(mood.IsSimple);
        for (var i = 0; i < 200; i++) mood.Update(false, 0, 2, 0, 0, 1 / 30.0);
        Assert.True(mood.IsSimple);
        mood.Reset();
        for (var i = 0; i < 600; i++) mood.Update(false, 0, 2, 0, 0, Frame);
        Assert.True(mood.IsSimple);
    }

    [Fact]
    public void The_next_song_begins_with_nothing()
    {
        var mood = new StageMood(pulses: true);
        for (var time = 0.0; time < 2; time += Frame) Run(mood, time, 2, isPowerOn: true, streak: 90);
        mood.Hit(3);
        mood.Reset();
        Assert.Equal((0, 0, 0, 0, 0), (mood.Clock, mood.Scroll, mood.Pulse, mood.Streak, mood.Power));
        Assert.All(mood.Hits, value => Assert.Equal(0, value));
    }

    private static void Run(StageMood mood, double time, double beatsASecond, bool isPowerOn = false, int streak = 0) =>
        mood.Update(isPowerOn, time * beatsASecond, beatsASecond, streak, time * 15, Frame);
}

public class EffectShapeTests
{
    public static IEnumerable<object[]> Effects => LookCatalogue.All.SelectMany(look => look.Effects)
        .Concat(new[] { "Shop/Note", "Shop/Highway", "Shop/Backdrop", "Guitars/Air" }).Select(effect => new object[] { effect });

    [Theory]
    [MemberData(nameof(Effects))]
    public void A_shape_is_whole(string effect)
    {
        var shape = EffectShape.For(effect);
        var points = shape.Places.Length / 3;
        Assert.InRange(points, 4, 65535); // more would need another kind of list on the graphics card
        Assert.Equal((points * 3, points * 3, points * 4), (shape.Places.Length, shape.Normals.Length, shape.Extras.Length));
        Assert.Equal(0, shape.Corners.Length % 3);
        Assert.All(shape.Corners, corner => Assert.InRange(corner, 0, points - 1));
        Assert.All(shape.Places.Concat(shape.Normals).Concat(shape.Extras), value => Assert.True(float.IsFinite(value)));
    }

    /// <summary>The player knows the size of a note, so ours has it too. Only its light goes further, and two have a shape that needs more in one direction: a pick has a long point, and a bottle has a neck.</summary>
    [Theory]
    [InlineData("Shop/Note", 0.43, 0.18)]
    [InlineData("Notes/Storm", 0.43, 0.24)]
    [InlineData("Notes/Vinyl", 0.43, 0.18)]
    [InlineData("Notes/Picks", 0.545, 0.21)]
    public void A_note_is_as_large_as_the_games_own(string effect, double longest, double highest)
    {
        var shape = EffectShape.For(effect);
        var solid = Enumerable.Range(0, shape.Places.Length / 3).Where(i => shape.Extras[i * 4] < 3).ToList();
        Assert.InRange(solid.Max(i => shape.Places[i * 3]), 0.38, 0.43);
        Assert.InRange(solid.Max(i => Math.Abs(shape.Places[i * 3 + 2])), 0.34, longest);
        Assert.InRange(solid.Max(i => shape.Places[i * 3 + 1]), 0.09, highest + 1e-6);
        Assert.Equal(4, shape.Extras.Where((_, i) => i % 4 == 0).Distinct().Count());
    }

    [Fact]
    public void Each_hit_has_its_own_part()
    {
        var shape = EffectShape.For("Hits/Storm");
        Assert.Equal(Enumerable.Range(0, EffectShape.Hits).Select(hit => (float)hit), shape.Extras.Where((_, i) => i % 4 == 1).Distinct().OrderBy(hit => hit));
    }

    [Fact]
    public void Every_guitar_has_a_number_of_its_own() =>
        Assert.Equal(Enumerable.Range(0, GuitarFit.All.Count), GuitarFit.All.Select(fit => EffectShape.GuitarNumber(fit.Boss)));

    [Fact]
    public void Each_kind_of_note_says_what_to_do()
    {
        Assert.Equal((0, 0), NoteShapes.MeaningOf("Green_Default"));
        Assert.Equal((4, 1), NoteShapes.MeaningOf("Orange_HOPO"));
        Assert.Equal((StageMood.PowerColor, 2), NoteShapes.MeaningOf("Octane_Tap_Default"));
        Assert.Equal(NoteShapes.Count, NoteShapes.Names.Select(NoteShapes.MeaningOf).Distinct().Count());
        Assert.All(NoteShapes.Names.Select(NoteShapes.MeaningOf), meaning => Assert.True(meaning is { Color: >= 0, Kind: >= 0 }));
    }
}
