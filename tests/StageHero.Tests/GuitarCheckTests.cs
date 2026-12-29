using StageHero.Guitar;
using Xunit;

namespace StageHero.Tests;

public class GuitarCheckTests
{
    private static readonly GuitarReading Idle = new(GuitarControls.None, 0f, 0f);

    [Fact]
    public void Fret_bits_match_the_games_fret_mask()
    {
        // PlasticBand.Devices.FiveFret in the game. GuitarReader converts by casting.
        Assert.Equal(1, (int)GuitarControls.Green);
        Assert.Equal(2, (int)GuitarControls.Red);
        Assert.Equal(4, (int)GuitarControls.Yellow);
        Assert.Equal(8, (int)GuitarControls.Blue);
        Assert.Equal(16, (int)GuitarControls.Orange);
    }

    [Fact]
    public void An_idle_guitar_shows_nothing()
    {
        var check = new GuitarCheck();
        check.Add(Idle);

        Assert.Equal(GuitarControls.None, check.Add(Idle));
        Assert.Equal(GuitarControls.None, check.Seen);
    }

    [Theory]
    [InlineData(GuitarControls.Green)]
    [InlineData(GuitarControls.Orange)]
    [InlineData(GuitarControls.StrumUp)]
    [InlineData(GuitarControls.StrumDown)]
    [InlineData(GuitarControls.Whammy)]
    [InlineData(GuitarControls.Tilt)]
    public void A_control_is_reported_once_and_remembered_after_release(GuitarControls control)
    {
        var check = new GuitarCheck();
        check.Add(Idle);

        Assert.Equal(control, check.Add(Using(control)));
        Assert.Equal(GuitarControls.None, check.Add(Idle));
        Assert.Equal(GuitarControls.None, check.Add(Using(control)));
        Assert.Equal(control, check.Seen);
    }

    [Theory]
    [InlineData(0f, 0.49f, false)]
    [InlineData(0f, 0.5f, true)]
    [InlineData(-1f, -0.6f, false)] // rests at one end
    [InlineData(-1f, 0f, true)]
    [InlineData(1f, 0.4f, true)]
    public void Whammy_and_tilt_count_by_distance_moved(float rest, float moved, bool counts)
    {
        var check = new GuitarCheck();
        check.Add(Idle with { Whammy = rest, Tilt = rest });
        check.Add(Idle with { Whammy = moved, Tilt = moved });

        Assert.Equal(counts ? GuitarControls.Whammy | GuitarControls.Tilt : GuitarControls.None, check.Seen);
    }

    [Fact]
    public void Invalid_axis_readings_are_ignored()
    {
        var check = new GuitarCheck();
        check.Add(Idle with { Whammy = float.NaN, Tilt = float.PositiveInfinity });
        check.Add(Idle);

        Assert.Equal(GuitarControls.None, check.Seen);
    }

    [Fact]
    public void Held_bits_that_are_not_buttons_are_ignored()
    {
        var check = new GuitarCheck();

        Assert.Equal(GuitarControls.None, check.Add(Idle with { Held = GuitarControls.Whammy | GuitarControls.Tilt | (GuitarControls)1024 }));
    }

    [Fact]
    public void Names_are_listed_in_order() =>
        Assert.Equal("Orange, Strum up, Tilt", GuitarControlNames.List(GuitarControls.Tilt | GuitarControls.Orange | GuitarControls.StrumUp));

    internal static GuitarReading Using(GuitarControls controls) => new(
        controls & ~(GuitarControls.Whammy | GuitarControls.Tilt),
        controls.HasFlag(GuitarControls.Whammy) ? 1f : 0f,
        controls.HasFlag(GuitarControls.Tilt) ? 1f : 0f);
}
