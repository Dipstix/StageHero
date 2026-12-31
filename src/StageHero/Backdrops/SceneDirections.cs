using StageHero.Audio;
using StageHero.Careers;
using static StageHero.Audio.StoryEffect;

namespace StageHero.Backdrops;

/// <summary>How each scene of The Last Signal is staged. The words are in <see cref="LastSignalScenes"/>, in the same order.</summary>
public static class SceneDirections
{
    private const int Band = 6, Next = 7; // all scenes have five lines

    public static readonly IReadOnlyList<SceneDirection> All = new SceneDirection[]
    {
        new(Scene(0, ToTheSide), new[] { Shot(0, (0.505, 0.5, 0.96), (0.5, 0.49, 0.92)), Shot(1, (0.455, 0.47, 0.88), (0.475, 0.46, 0.84)), Shot(2, (0.52, 0.47, 0.86), (0.565, 0.46, 0.8)), Shot(Band, (0.52, 0.5, 0.92), (0.5, 0.5, 0.95)) },
            Garage, new[] { new SoundCue(1, 1, 0.2, Mower), new(2, 0, 1.5, Switch), new(3, 0, 0.9, Plug), new(3, 0, 2.1, Spark) }), // a moment of nothing before the spark, as if someone answers
        new(Scene(1, ToTheSide), new[] { Shot(0, (0.5, 0.5, 0.96), (0.495, 0.48, 0.92)), Shot(3, (0.45, 0.46, 0.86), (0.52, 0.46, 0.84)), Shot(5, (0.55, 0.46, 0.86), (0.57, 0.45, 0.82)), Shot(Band, (0.525, 0.5, 0.92), (0.5, 0.5, 0.95)) },
            Skatepark, new[] { new SoundCue(1, 0, 0.0, Knock), new(2, 0, 0.25, Frame), new(3, 0, 0.3, Skateboard), new(4, 0, 0.3, SmallCheer), new(5, 0, 0.6, HumWithBeat) }),
        new(Scene(2), new[] { Shot(0, (0.5, 0.485, 0.94), (0.525, 0.475, 0.92)), Shot(3, (0.525, 0.475, 0.92), (0.545, 0.465, 0.9)), Shot(Band, (0.525, 0.475, 0.92), (0.5, 0.485, 0.94)) }, // closer or lower, the black bar cuts the name of the bar
            Bar, new[] { new SoundCue(2, 0, 0.7, StoryEffect.Van), new(3, 0, 0.6, Indicator), new(3, 1, 0.3, Tyres), new(4, 0, 1.3, Coins), new(4, 0, 2.0, Nachos), new(5, 0, 0.6, Radio) }),
        new(Scene(3, ToTheSide), new[] { Shot(0, (0.5, 0.49, 0.96), (0.505, 0.48, 0.92)), Shot(1, (0.46, 0.46, 0.88), (0.48, 0.45, 0.85)), Shot(3, (0.525, 0.45, 0.86), (0.57, 0.44, 0.82)), Shot(Band, (0.525, 0.48, 0.92), (0.5, 0.49, 0.95)) },
            Docks, new[] { new SoundCue(1, 0, 0.6, HandBell), new(2, 1, 0.0, Onions), new(2, 1, 0.9, Sniff), new(4, 1, 0.3, Container), new(5, 0, 0.7, ShipHorns) }),
        new(Scene(4), new[] { Shot(0, (0.5, 0.52, 0.94), (0.5, 0.5, 0.9)), Shot(2, (0.51, 0.47, 0.88), (0.52, 0.46, 0.86)), Shot(4, (0.5, 0.5, 0.86), (0.5, 0.49, 0.83)), Shot(Band, (0.5, 0.5, 0.92), (0.5, 0.5, 0.95)) },
            Cathedral, new[] { new SoundCue(1, 0, 0.4, HardHat), new(1, 0, 1.1, Hammers), new(2, 0, 1.1, Chimney), new(3, 0, 0.2, Telephone), new(5, 0, 0.4, StaticTune) }), // its last note is "In tune."
        new(Scene(5, ToTheSide), new[] { Shot(0, (0.5, 0.5, 0.96), (0.485, 0.48, 0.92)), Shot(2, (0.53, 0.46, 0.88), (0.56, 0.45, 0.84)), Shot(4, (0.515, 0.47, 0.87), (0.46, 0.46, 0.85)), Shot(Band, (0.5, 0.5, 0.92), (0.5, 0.5, 0.95)) },
            StoryEffect.Bus, new[] { new SoundCue(1, 1, 0.3, ChoirAndBrakes), new(2, 0, 0.6, Billboard), new(4, 0, 0.2, Reply), new(4, 1, 0.8, FarReply), new(5, 1, 0.3, Till) }),
        new(Scene(6), new[] { Shot(0, (0.5, 0.525, 0.95), (0.5, 0.52, 0.92)), Shot(2, (0.5, 0.5, 0.9), (0.5, 0.49, 0.88)), Shot(4, (0.5, 0.46, 0.86), (0.5, 0.45, 0.8)), Shot(Band, (0.5, 0.45, 0.8), (0.5, 0.45, 0.78)) },
            Festival, new[] { new SoundCue(0, 0, 0.3, Helicopter), new(1, 0, 0.6, Till), new(1, 1, 0.55, Pen), new(2, 1, 0.1, CrowdRises), new(4, 0, 0.0, Silence), new(5, 1, 0.3, Arrival) }, new PlaceChange(4, 0, 0.0, null)),
        new(Scene(7, ToTheSide), new[] { Shot(0, (0.5, 0.5, 0.98), (0.5, 0.49, 0.95)), Shot(3, (0.505, 0.485, 0.95), (0.51, 0.47, 0.92)), Shot(5, (0.505, 0.48, 0.93), (0.5, 0.5, 0.96)) }, // any closer, and the guitar is behind the title or the sign is cut
            Everywhere, new[] { new SoundCue(0, 0, 0.3, LastChord), new(2, 1, 0.1, TuningUp), new(3, 0, 1.0, Stamp), new(3, 1, 0.25, Frame), new(4, 1, 0.5, Mower), new(5, 0, 1.0, Applause), new(Next, 0, 1.6, FarReply, Volume: 0.8f) }, new PlaceChange(5, 0, 2.2, Ovation)) { MusicFrom = 2 }, // the last chord rings first
    };

    /// <summary>What every scene has besides its own sounds.</summary>
    public static readonly IReadOnlyList<SoundCue> Always = new SoundCue[]
    {
        new(0, 0, 0.1, Title), LineSound(1), LineSound(2), LineSound(3), LineSound(4), LineSound(5), new(Band, 0, 0, Count), new(Next, 0, 0, StoryEffect.Next),
    };

    /// <summary>Null for a scene of another story, which then looks and sounds plain.</summary>
    public static SceneDirection? Of(Scene scene)
    {
        for (var i = 0; i < All.Count; i++) if (ReferenceEquals(LastSignalScenes.All[i], scene)) return All[i];
        return null;
    }

    private const double ToTheSide = 0.58; // less depth, because these cameras go close and to the side at once

    private static SoundCue LineSound(int line) => new(line, 0, 0, Line, Pitch: StoryEffects.PitchOf(Line, line));

    private static Painting Scene(int number, double depth = 0.7) => new($"story-{number}", View.Whole, View.Whole) { Parallax = depth };

    private static Shot Shot(int moment, (double X, double Y, double Size) from, (double X, double Y, double Size) to) => new(moment, new View(from.X, from.Y, from.Size), new View(to.X, to.Y, to.Size));
}
