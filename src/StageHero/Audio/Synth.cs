using System.Text;
using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Audio;

public enum Effect
{
    /// <summary>The words land after a pass.</summary>
    Hit,

    /// <summary>The words land after a boss, and then the line below them.</summary>
    BossHit,

    /// <summary>The same for the end of the career.</summary>
    CareerHit,

    /// <summary>The signal dies away after a fail.</summary>
    SignalLost,

    /// <summary>The power goes off with a clunk.</summary>
    PowerCut,

    /// <summary>A hand bell above a bar, rung three times.</summary>
    Bell,

    /// <summary>The whistle of a factory that calls everyone back to work.</summary>
    Whistle,

    /// <summary>An amplifier that is turned up too far.</summary>
    AmpOverload,

    /// <summary>Three steps up.</summary>
    DifficultyUp,

    /// <summary>The same stroke twice.</summary>
    DoubleNotes,

    /// <summary>Something big swings around.</summary>
    LeftyFlip,

    /// <summary>A string snaps.</summary>
    BrokenString,

    /// <summary>The pitch dives as when the whammy bar is pushed all the way.</summary>
    WhammyBar,

    /// <summary>A heart that beats loudly.</summary>
    DeathDrain,
}

/// <summary>Makes the mod's own sounds, so that there are no recordings to ship. They have no clear pitch, because the song may still be playing.</summary>
public static class Synth
{
    public const int Rate = 44100;

    /// <summary>How strong a signal is that dies away and comes back for an instant, from 1 down to 0. The picture of it uses this too.</summary>
    public static double Dying(double age) => Math.Exp(-3.2 * age) + 0.35 * Math.Exp(-60 * (age - 1.7) * (age - 1.7));

    /// <summary>What an attack in a guitar battle sounds like when it is sent off.</summary>
    public static Effect Of(Attack attack) => attack switch
    {
        Attack.AmpOverload => Effect.AmpOverload,
        Attack.DifficultyUp => Effect.DifficultyUp,
        Attack.DoubleNotes => Effect.DoubleNotes,
        Attack.LeftyFlip => Effect.LeftyFlip,
        Attack.BrokenString => Effect.BrokenString,
        Attack.WhammyBar => Effect.WhammyBar,
        _ => Effect.DeathDrain,
    };

    /// <summary>The sound as a .wav file.</summary>
    public static byte[] Wav(Effect effect)
    {
        var samples = effect switch
        {
            Effect.Hit => Mix(1.8, (0, 0.8)),
            Effect.BossHit => Mix(EndMoment.DetailAfter(MomentSize.Boss) + 2.4, (0, 1), (EndMoment.DetailAfter(MomentSize.Boss), 0.7)),
            Effect.CareerHit => Mix(EndMoment.DetailAfter(MomentSize.Career) + 3.5, (0, 1), (EndMoment.DetailAfter(MomentSize.Career), 1)),
            Effect.PowerCut => PowerCut(),
            Effect.Bell => Bell(),
            Effect.Whistle => Whistle(),
            Effect.AmpOverload => Overload(),
            Effect.DifficultyUp => Strokes(0.55, (0, 110), (0.11, 165), (0.22, 247)),
            Effect.DoubleNotes => Strokes(0.5, (0, 147), (0.12, 147)),
            Effect.LeftyFlip => Swing(),
            Effect.BrokenString => Snap(),
            Effect.WhammyBar => Dive(),
            Effect.DeathDrain => Heart(),
            _ => Lost(),
        };

        var volume = effect switch { Effect.Hit or Effect.BossHit or Effect.CareerHit => 0.65, Effect.Bell or Effect.Whistle => 0.4, >= Effect.AmpOverload and < Effect.DeathDrain => 0.5, _ => 0.9 } / samples.Max(Math.Abs); // all sound about as loud like this
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + samples.Length * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1); // plain samples
        writer.Write((short)1); // mono
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(samples.Length * 2);
        foreach (var sample in samples) writer.Write((short)(sample * volume * short.MaxValue));
        writer.Flush();
        return file.ToArray();
    }

    private static double[] Mix(double seconds, params (double At, double Strength)[] hits)
    {
        var samples = new double[(int)(seconds * Rate)];
        foreach (var (at, strength) in hits)
        {
            if (at > 0) AddScrape(samples, (int)(at * Rate));
            AddHit(samples, (int)(at * Rate), strength);
        }

        for (var i = 0; i < samples.Length; i++) samples[i] = Math.Tanh(1.6 * samples[i]); // like an amplifier at its limit
        FadeOut(samples);
        return samples;
    }

    /// <summary>A deep drum that drops in pitch, with a cymbal crash over it.</summary>
    private static void AddHit(double[] samples, int start, double strength)
    {
        var random = new Random(7);
        double phase = 0, before = 0, smooth = 0;
        for (var i = 0; start + i < samples.Length; i++)
        {
            var time = i / (double)Rate;
            phase += 2 * Math.PI * (42 + 110 * Math.Exp(-time * 22)) / Rate;
            var drum = Math.Tanh(2.2 * Math.Sin(phase)) * Math.Exp(-time * 5.5);

            var noise = random.NextDouble() * 2 - 1;
            var bright = noise - before; // the change from sample to sample has the high part of the noise
            before = noise;
            smooth += (noise - smooth) * 0.25;
            var crash = (bright * 0.30 + smooth * 0.25) * Math.Exp(-time * 2.6) + noise * 0.6 * Math.Exp(-time * 90);
            samples[start + i] += strength * (drum * 0.75 + crash * 1.6);
        }
    }

    /// <summary>A pick that is dragged up the strings of a guitar, ending where the next hit starts.</summary>
    private static void AddScrape(double[] samples, int end)
    {
        var random = new Random(5);
        var length = Math.Min(end, (int)(0.45 * Rate));
        double winding = 0, low = 0, band = 0;
        for (var i = 0; i < length; i++)
        {
            var part = i / (double)length;
            winding += (70 + 170 * part) / Rate; // the pick clicks over each winding of the string
            var click = Math.Exp(-9 * (winding % 1));

            // A filter that only lets the sound around one pitch through, which goes up.
            var width = 2 * Math.Sin(Math.PI * (900 + 2600 * part * part) / Rate);
            low += width * band;
            band += width * ((random.NextDouble() * 2 - 1) * click - low - 0.35 * band);
            samples[end - length + i] += Math.Tanh(9 * band) * 0.4 * part;
        }
    }

    /// <summary>Radio static that fades with the signal, over a tone that sinks like a machine losing its power.</summary>
    private static double[] Lost()
    {
        var random = new Random(11);
        var samples = new double[(int)(2.4 * Rate)];
        double phase = 0, smooth = 0, crackle = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = i / (double)Rate;
            smooth += (random.NextDouble() * 2 - 1 - smooth) * 0.45;
            if (random.NextDouble() < 0.004) crackle = random.NextDouble() * 2 - 1;
            crackle *= 0.96;
            phase += 2 * Math.PI * (45 + 300 * Math.Exp(-time * 2.4)) / Rate;
            samples[i] = (smooth * 0.8 + crackle * 0.7) * Dying(time) + Math.Tanh(1.8 * Math.Sin(phase)) * 0.45 * Math.Exp(-time * 2.8);
        }

        FadeOut(samples);
        return samples;
    }

    /// <summary>A heavy switch, and then the hum of the room running down.</summary>
    private static double[] PowerCut()
    {
        var random = new Random(3);
        var samples = new double[(int)(1.2 * Rate)];
        double phase = 0, smooth = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = i / (double)Rate;
            smooth += (random.NextDouble() * 2 - 1 - smooth) * 0.35;
            phase += 2 * Math.PI * (30 + 170 * Math.Exp(-time * 3)) / Rate;
            var clunk = smooth * (Math.Exp(-time * 70) + 0.7 * (time > 0.07 ? Math.Exp(-(time - 0.07) * 50) : 0));
            samples[i] = clunk * 1.8 + Math.Tanh(3 * Math.Sin(phase)) * 0.4 * Math.Exp(-time * 3.5);
        }

        FadeOut(samples);
        return samples;
    }

    /// <summary>Three pipes that do not fit together, blown by steam that takes a moment to come up.</summary>
    private static double[] Whistle()
    {
        var random = new Random(13);
        var samples = new double[(int)(1.1 * Rate)];
        double phase = 0, steam = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = i / (double)Rate;
            var pressure = Math.Min(1, time / 0.12) * Math.Min(1, (1.1 - time) / 0.35);
            phase += 2 * Math.PI * 520 * (0.8 + 0.2 * pressure) / Rate; // the pitch rises and sinks with the steam
            steam += (random.NextDouble() * 2 - 1 - steam) * 0.5;
            samples[i] = pressure * (0.5 * Math.Sin(phase) + 0.4 * Math.Sin(phase * 1.19) + 0.35 * Math.Sin(phase * 1.43) + 0.2 * Math.Sin(phase * 2.02) + 0.35 * steam);
        }

        FadeOut(samples);
        return samples;
    }

    private static double[] Bell()
    {
        // The parts of a bell's sound do not fit together like those of a string, which is what makes it a bell.
        var parts = new (double Pitch, double Strength, double Fade)[] { (1.0, 0.6, 2.2), (2.0, 0.5, 3.0), (2.4, 0.45, 3.6), (3.0, 0.35, 4.5), (4.5, 0.3, 6.5), (6.7, 0.2, 9.0) };
        var samples = new double[(int)(2 * Rate)];
        foreach (var start in new[] { 0, 0.28, 0.56 })
        {
            for (var i = (int)(start * Rate); i < samples.Length; i++)
            {
                var time = i / (double)Rate - start;
                foreach (var (pitch, strength, fade) in parts) samples[i] += strength * Math.Sin(2 * Math.PI * 880 * pitch * time) * Math.Exp(-time * fade);
            }
        }

        FadeOut(samples);
        return samples;
    }

    /// <summary>A low hum with far too much power behind it, which breaks up.</summary>
    private static double[] Overload() => Make(0.9, new Random(17), (time, noise) =>
        Math.Tanh(6 * Math.Sin(2 * Math.PI * 55 * time) + 4 * Math.Sin(2 * Math.PI * 83 * time) + 2 * noise) * (Math.Sin(2 * Math.PI * 19 * time) > -0.3 ? 1 : 0.15) * Math.Exp(-time * 2.5));

    /// <summary>Short strokes on a muted string.</summary>
    private static double[] Strokes(double seconds, params (double At, double Pitch)[] strokes) => Make(seconds, new Random(19), (time, noise) => strokes.Where(stroke => time >= stroke.At).Sum(stroke =>
    {
        var age = time - stroke.At;
        return Math.Tanh(4 * Math.Sin(2 * Math.PI * stroke.Pitch * age) + 2 * Math.Sin(3 * Math.PI * stroke.Pitch * age)) * Math.Exp(-age * 16) + noise * Math.Exp(-age * 150);
    }));

    /// <summary>Air that rushes past.</summary>
    private static double[] Swing()
    {
        double low = 0, band = 0;
        return Make(0.6, new Random(23), (time, noise) =>
        {
            var part = Math.Sin(Math.PI * Math.Min(1, time / 0.45));
            var width = 2 * Math.Sin(Math.PI * (300 + 1500 * part) / Rate);
            low += width * band;
            band += width * (noise - low - 0.4 * band);
            return band * part * part;
        });
    }

    /// <summary>A crack, and then the loose end of the string.</summary>
    private static double[] Snap()
    {
        double phase = 0;
        return Make(0.7, new Random(29), (time, noise) =>
        {
            phase += 2 * Math.PI * (180 + 900 * Math.Exp(-time * 14)) / Rate;
            return 1.4 * noise * Math.Exp(-time * 120) + Math.Tanh(3 * Math.Sin(phase + 2 * Math.Sin(phase * 2.7))) * 0.6 * Math.Exp(-time * 7);
        });
    }

    /// <summary>A loud string whose pitch falls away, shaking.</summary>
    private static double[] Dive()
    {
        double phase = 0;
        return Make(0.9, new Random(31), (time, noise) =>
        {
            phase += 2 * Math.PI * (40 + 290 * Math.Exp(-time * 3.5)) * (1 + 0.05 * Math.Sin(2 * Math.PI * 9 * time)) / Rate;
            return Math.Tanh(4 * Math.Sin(phase) + 0.3 * noise) * Math.Exp(-time * 2.2);
        });
    }

    /// <summary>Two thumps for each beat, as long as Death Drain takes on most difficulties.</summary>
    private static double[] Heart() => Make(4, new Random(37), (time, _) =>
    {
        var beat = time % 0.7;
        return Thump(beat) + (beat > 0.2 ? 0.7 * Thump(beat - 0.2) : 0);

        static double Thump(double age) => Math.Tanh(2.5 * Math.Sin(2 * Math.PI * (48 * age + 1.2 * (1 - Math.Exp(-age * 30))))) * Math.Exp(-age * 13);
    });

    /// <param name="at">The sound at a time in seconds, with some noise to use for it.</param>
    private static double[] Make(double seconds, Random random, Func<double, double, double> at)
    {
        var samples = new double[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++) samples[i] = at(i / (double)Rate, random.NextDouble() * 2 - 1);
        FadeOut(samples);
        return samples;
    }

    /// <summary>A sound that stops before it is silent would end in a click.</summary>
    private static void FadeOut(double[] samples)
    {
        const int length = Rate / 5;
        for (var i = 0; i < length; i++) samples[samples.Length - 1 - i] *= i / (double)length;
    }
}
