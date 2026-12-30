using static StageHero.Audio.Shape;

namespace StageHero.Audio;

/// <summary>What is heard when something big happens to the player, on stage and on the pages after it.</summary>
public enum MomentEffect { LastCall, Surge, Loaded, Heartbeat, Star, LastStar, Coins, Light, Trophy, Row }

/// <summary>
/// Makes those of them that are not recordings, see <see cref="StoryEffects.Of"/>. A song may be playing, so the ones in a battle
/// have no pitch that could clash with it, and none is as loud as the music.
/// </summary>
public static class MomentSynth
{
    /// <summary>The sound as a .wav file in stereo.</summary>
    public static byte[] Wav(MomentEffect effect) => Of(effect).Wav();

    public static Tape Of(MomentEffect effect) => effect switch
    {
        MomentEffect.LastCall => Boom().Finish(-20),
        MomentEffect.Surge => CrowdSurges().Finish(-19),
        MomentEffect.Loaded => Loading().Finish(-21),
        MomentEffect.Heartbeat => Heart().Finish(-26),
        MomentEffect.Light => LampGoesOn().Finish(-26),
        MomentEffect.Row => Row().Finish(-26),
        _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, "This one is a recording."),
    };

    /// <summary>Two big drums, and air that is pulled away after them: now it counts.</summary>
    private static Tape Boom()
    {
        var tape = new Tape(2.2);
        foreach (var (at, volume) in new[] { (0.0, 0.7), (0.26, 1.0) }) tape.Add(Drum(74, 0.9), volume, at).AddWide(seed => Noise(0.12, seed).Low(1700).Times(time => Math.Exp(-time * 40)), 0.35 * volume, at);
        return tape.AddWide(seed => Noise(1.7, seed + 5).Around(time => 500 + 1500 * time, 0.8).Times(time => Swell(time, 1.0, 0.45)), 0.10, 0.4).Room(1.3, 0.25, 2600);
    }

    /// <summary>Everybody in the hall gets on their feet: a roar that comes up, with some who shout, and goes back to where it was.</summary>
    private static Tape CrowdSurges()
    {
        var tape = new Tape(4.2);
        foreach (var (pitch, volume) in new[] { (420, 0.34), (900, 0.42), (1750, 0.20) })
            tape.AddWide(seed => Noise(4.2, seed + pitch).Around(pitch, 0.9).Times(time => Swell(time, 1.1, 1.0) * (0.85 + 0.15 * Sine(time * 5.3 + seed * 0.2))), volume, 0);
        var random = new Random(31);
        for (var i = 0; i < 9; i++)
        {
            var (high, long_) = (300 + 260 * random.NextDouble(), 0.7 + 0.6 * random.NextDouble());
            var shout = Tone(long_, time => high * (0.8 + 0.35 * Math.Sin(Math.PI * Math.Min(1, time / long_))), turn => 2 * turn - 1).Around(1000, 1.4).Plus(Noise(long_, i + 70).Around(1500, 1.2), 0.25);
            tape.Add(shout.Times(time => Swell(time, 0.18, long_ * 0.4)), 0.10, 0.25 + 1.9 * random.NextDouble(), random.NextDouble() * 1.6 - 0.8);
        }

        return tape.Room(1.6, 0.35, 3000);
    }

    /// <summary>Something clicks into its place and is ready.</summary>
    private static Tape Loading()
    {
        var tape = new Tape(0.6);
        foreach (var (at, pitch, volume) in new[] { (0.0, 1500, 0.5), (0.11, 2300, 0.9) })
            tape.AddWide(seed => Noise(0.09, seed + pitch).Around(pitch, 3).Times(time => Math.Exp(-time * 70)), volume, at).Add(Drum(130, 0.16), 0.35 * volume, at);
        return tape.AddWide(seed => Noise(0.3, seed + 9).Around(time => 1200 + 9000 * time, 2).Times(time => Swell(time, 0.16, 0.12)), 0.16, 0.12).Room(0.4, 0.15);
    }

    /// <summary>One beat of a heart, both halves of it, felt more than heard. The edges are soft, because a drum would be something to play to.</summary>
    private static Tape Heart()
    {
        var tape = new Tape(0.62);
        foreach (var (at, volume) in new[] { (0.0, 1.0), (0.2, 0.6) })
            tape.Add(Tone(0.3, time => 46 + 16 * Math.Exp(-time * 18), Sine).Times(time => Swell(time, 0.05, 0.22)), volume, at).Add(Tone(0.24, _ => 96, Sine).Times(time => Swell(time, 0.05, 0.16)), 0.45 * volume, at);
        return tape;
    }

    /// <summary>A big switch far up in a quiet hall, and the hum of the lamp after it.</summary>
    private static Tape LampGoesOn()
    {
        var tape = new Tape(2.4);
        foreach (var (at, volume) in new[] { (0.0, 1.0), (0.07, 0.5) }) tape.Add(Noise(0.08, 61).Around(1100, 2).Times(time => Math.Exp(-time * 60)), volume, at).Add(Drum(95, 0.3), 0.5 * volume, at);
        tape.Add(Tone(2.2, _ => 100, turn => Sine(turn) + 0.4 * Sine(2 * turn) + 0.2 * Sine(3 * turn)).Times(time => Swell(time, 0.25, 0.7)), 0.05, 0.1);
        return tape.Room(1.8, 0.4, 2600);
    }

    /// <summary>One more thing is put on the table.</summary>
    private static Tape Row()
    {
        var tape = new Tape(0.45);
        tape.Add(Drum(170, 0.16), 0.6).AddWide(seed => Noise(0.05, seed + 25).Around(1900, 1.5).Times(time => Math.Exp(-time * 90)), 0.5);
        return tape.Room(0.4, 0.18);
    }

    private static double[] Drum(double pitch, double seconds) => Tone(seconds, time => pitch * (0.55 + 0.45 * Math.Exp(-time * 14)), Sine).Times(time => Math.Exp(-time * 5 / seconds));
}
