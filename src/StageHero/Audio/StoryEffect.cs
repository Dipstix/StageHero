namespace StageHero.Audio;

/// <summary>
/// The sounds of the story and of rewards. Each is a file in <c>Audio/Story</c>, made by <c>tools/sounds</c>, where the recipe of
/// each has the same name.
/// </summary>
public enum StoryEffect
{
    // What a place sounds like. These go on and on, so their end fits their beginning.

    /// <summary>Rain on a roof, a gutter, and an amplifier that hums.</summary>
    Garage,

    /// <summary>A night with crickets, and skateboards somewhere.</summary>
    Skatepark,

    /// <summary>A bar from outside: people talk behind the wall, a neon sign buzzes and a van waits.</summary>
    Bar,

    /// <summary>Water against a quay, a bell on a buoy, and gulls.</summary>
    Docks,

    /// <summary>A stone room as high as a tower, the bell in it, and somebody's steps.</summary>
    Cathedral,

    /// <summary>A long road, from inside of a bus.</summary>
    Bus,

    /// <summary>A field full of people, and wind.</summary>
    Festival,

    /// <summary>The old amplifier hums in the night.</summary>
    Everywhere,

    /// <summary>What that hum is these days: ten thousand people.</summary>
    Ovation,

    // What happens in the lines.

    Mower, Switch, Plug, Spark, Knock, Frame, Skateboard, SmallCheer, HumWithBeat, Van, Indicator, Tyres, Coins, Nachos, Radio, HandBell, Onions, Sniff, Container, ShipHorns,
    HardHat, Hammers, Chimney, Telephone, StaticTune, ChoirAndBrakes, Billboard, Reply, FarReply, Helicopter, Pen, Till, CrowdRises, Silence, Arrival, LastChord, TuningUp, Stamp, Applause,

    // What every scene has.

    /// <summary>The title comes up.</summary>
    Title,

    /// <summary>A line comes. It is hardly there.</summary>
    Line,

    /// <summary>The fans are counted, like coins into a jar.</summary>
    Count,

    /// <summary>Who waits next steps out of the dark.</summary>
    Next,

    // Rewards.

    /// <summary>A star lands. Each of a row is a little higher, see <see cref="StoryEffects.PitchOf"/>.</summary>
    Star,

    /// <summary>The fifth star: the highest of the row, and bigger.</summary>
    LastStar,

    /// <summary>A trophy comes out into the light.</summary>
    Trophy,

    /// <summary>A cash register, and then a stamp.</summary>
    Sold,

    /// <summary>The tips of a song fall into the jar.</summary>
    Tips,

    /// <summary>Coins go into the jar or out of it. This one goes on until it is stopped.</summary>
    CoinCount,
}

public static class StoryEffects
{
    /// <summary>How many half notes higher each star of a row is: the first notes of a happy scale without the two that could sound wrong over a song.</summary>
    private static readonly int[] Steps = { 0, 2, 4, 7, 9 };

    public static readonly IReadOnlyList<StoryEffect> Rewards = new[] { StoryEffect.Star, StoryEffect.LastStar, StoryEffect.Trophy, StoryEffect.Sold, StoryEffect.Tips, StoryEffect.CoinCount };

    /// <summary>What is heard at a big moment, or null if <see cref="MomentSynth"/> makes that sound.</summary>
    public static StoryEffect? Of(MomentEffect effect) => effect switch
    {
        MomentEffect.Star => StoryEffect.Star,
        MomentEffect.LastStar => StoryEffect.LastStar,
        MomentEffect.Coins => StoryEffect.Tips,
        MomentEffect.Trophy => StoryEffect.Trophy,
        _ => null,
    };

    /// <summary>It goes on for as long as the scene does.</summary>
    public static bool IsPlace(StoryEffect effect) => effect <= StoryEffect.Ovation;

    /// <summary>It starts again at its end.</summary>
    public static bool Loops(StoryEffect effect) => IsPlace(effect) || effect == StoryEffect.CoinCount;

    /// <summary>How much faster, and so higher, a sound is played that comes several times in a row.</summary>
    /// <param name="nth">0 for the first.</param>
    public static float PitchOf(StoryEffect effect, int nth) => effect switch
    {
        StoryEffect.Star => (float)Math.Pow(2, Steps[Math.Clamp(nth, 0, Steps.Length - 1)] / 12.0),
        StoryEffect.Line => 1f + 0.03f * (nth * 2 % 5 - 2), // the same one again and again would sound like a machine
        _ => 1f,
    };

    /// <summary>The sound as an .ogg file, out of the mod.</summary>
    public static Stream Open(StoryEffect effect) =>
        typeof(StoryEffects).Assembly.GetManifestResourceStream($"StageHero.Story.{effect}.ogg") ?? throw new InvalidOperationException($"The mod was built without the sound '{effect}'.");
}
