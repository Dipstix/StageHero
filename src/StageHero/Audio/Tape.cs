namespace StageHero.Audio;

/// <summary>
/// A piece of sound in stereo, on which one thing after another is put. A tape that loops goes on at its
/// beginning when it is at its end: what does not fit goes there, and the filters have already heard the end when they begin, so
/// nobody can hear where it starts again.
/// </summary>
public sealed class Tape
{
    public const int Rate = Synth.Rate;

    public Tape(double seconds, bool loops = false)
    {
        (Left, Right, Loops) = (new double[(int)(seconds * Rate)], new double[(int)(seconds * Rate)], loops);
    }

    public double[] Left { get; private set; }

    public double[] Right { get; private set; }

    public bool Loops { get; }

    public int Length => Left.Length;

    /// <summary>Puts a sound on it.</summary>
    /// <param name="side">From -1, the left, to 1, the right.</param>
    public Tape Add(double[] sound, double volume, double at = 0, double side = 0) => Add(sound, volume, at, _ => side);

    /// <param name="side">The same for a sound that moves, for each part of it from 0 to 1.</param>
    public Tape Add(double[] sound, double volume, double at, Func<double, double> side)
    {
        var start = (int)(at * Rate);
        var (left, right) = (0d, 0d);
        var end = sound.Length == Length ? 0 : Math.Min(sound.Length / 5, Rate / 8); // what still rings then would end with a click
        for (var i = 0; i < sound.Length; i++)
        {
            if (i % 64 == 0)
            {
                var angle = (Math.Clamp(side(i / (double)sound.Length), -1, 1) + 1) * Math.PI / 4;
                (left, right) = (Math.Cos(angle) * volume * 1.414, Math.Sin(angle) * volume * 1.414);
            }

            var place = start + i;
            if (Loops) place %= Length;
            else if (place >= Length) return this;
            var sample = sound.Length - i < end ? sound[i] * (sound.Length - i) / end : sound[i];
            Left[place] += sample * left;
            Right[place] += sample * right;
        }

        return this;
    }

    /// <summary>Puts a sound on it that comes from everywhere: the right side has another one of the same kind.</summary>
    /// <param name="make">Makes the sound from a number that says which one.</param>
    public Tape AddWide(Func<int, double[]> make, double volume, double at = 0)
    {
        Add(make(1), volume * 0.707, at, -1);
        return Add(make(2), volume * 0.707, at, 1);
    }

    /// <summary>The room around it, made of eight echoes that feed each other.</summary>
    /// <param name="seconds">How long it takes until a sound in it has died away.</param>
    /// <param name="wet">How loud the room is.</param>
    /// <param name="bright">Up to which pitch the walls give something back, in hertz.</param>
    public Tape Room(double seconds, double wet, double bright = 3500)
    {
        var lengths = new[] { 1031, 1327, 1523, 1801, 2053, 2311, 2633, 2969 };
        var grow = Math.Clamp(0.55 + seconds * 0.35, 0.5, 1.7);
        var lines = lengths.Select(length => new double[(int)(length * grow)]).ToArray();
        var back = lines.Select(line => Math.Pow(10, -3.0 * line.Length / Rate / seconds)).ToArray();
        var dull = new double[8];
        var soft = 1 - Math.Exp(-2 * Math.PI * bright / Rate);
        var outs = new double[8];
        var (left, right) = (new double[Length], new double[Length]);
        for (var i = Loops ? -Length : 0; i < Length; i++)
        {
            var from = i < 0 ? i + Length : i;
            var sum = 0d;
            for (var k = 0; k < 8; k++)
            {
                var place = (int)((i + (long)Length) % lines[k].Length);
                dull[k] += soft * (lines[k][place] - dull[k]);
                outs[k] = dull[k] * back[k];
                sum += outs[k];
            }

            sum *= 0.25;
            for (var k = 0; k < 8; k++) lines[k][(int)((i + (long)Length) % lines[k].Length)] = (k % 2 == 0 ? Left[from] : Right[from]) + outs[k] - sum;
            if (i < 0) continue;
            left[i] = Left[i] + wet * (outs[0] + outs[2] - outs[4] + outs[7] * 0.6);
            right[i] = Right[i] + wet * (outs[1] + outs[3] - outs[5] + outs[6] * 0.6);
        }

        (Left, Right) = (left, right);
        return this;
    }

    /// <summary>Everything on it goes through this, one side after the other.</summary>
    public Tape Through(Func<double[], double[]> filter)
    {
        (Left, Right) = (filter(Left), filter(Right));
        return this;
    }

    /// <summary>Makes it as loud as it should be, and lets it begin and end without a click.</summary>
    /// <param name="loudness">Of its loudest tenth of a second, or of all of it if it loops, in decibels below the most there can be.</param>
    public Tape Finish(double loudness)
    {
        // Slow swings do nothing but push the speakers.
        Through(sound => Shape.Cut(sound, 28, Loops));
        if (!Loops)
        {
            var (first, last) = ((int)(0.002 * Rate), (int)(Math.Min(0.35, Length / (double)Rate * 0.25) * Rate));
            foreach (var side in new[] { Left, Right })
            {
                for (var i = 0; i < first; i++) side[i] *= i / (double)first;
                for (var i = 0; i < last; i++) side[Length - 1 - i] *= 0.5 - 0.5 * Math.Cos(Math.PI * i / last);
            }
        }

        var volume = Math.Pow(10, loudness / 20) / Math.Max(Loudness(), 1e-9);
        const double most = 0.6;
        // What still stands out is made round, like on a real tape.
        Through(sound => sound.Select(sample => most * Math.Tanh(sample * volume / most)).ToArray());
        return this;
    }

    /// <summary>How loud it is for an ear, which hears little of what is very low.</summary>
    public double Loudness()
    {
        var (left, right) = (Shape.Cut(Left, 180, Loops), Shape.Cut(Right, 180, Loops));
        var window = Loops ? Length : Math.Min(Length, Rate / 10);
        var (most, sum) = (0d, 0d);
        for (var i = 0; i < Length; i++)
        {
            sum += Power(i) + 0.12 * (Left[i] * Left[i] + Right[i] * Right[i]);
            if (i >= window) sum -= Power(i - window) + 0.12 * (Left[i - window] * Left[i - window] + Right[i - window] * Right[i - window]);
            if (i >= window - 1) most = Math.Max(most, sum);
        }

        return Math.Sqrt(most / window / 2);

        double Power(int i) => left[i] * left[i] + right[i] * right[i];
    }

    public byte[] Wav() => WavFile.Of(Rate, 1, Left, Right);
}

/// <summary>Makes and changes single sounds. Those for a tape that loops have to be as long as that.</summary>
public static class Shape
{
    public const int Rate = Synth.Rate;

    /// <summary>A sound from what it is at each moment, in seconds.</summary>
    public static double[] Make(double seconds, Func<double, double> at)
    {
        var sound = new double[(int)(seconds * Rate)];
        for (var i = 0; i < sound.Length; i++) sound[i] = at(i / (double)Rate);
        return sound;
    }

    public static double[] Noise(double seconds, int seed)
    {
        var random = new Random(seed);
        return Make(seconds, _ => random.NextDouble() * 2 - 1);
    }

    /// <summary>A wave with a pitch that may change.</summary>
    /// <param name="wave">What it is like at each part of a turn, from 0 to 1.</param>
    public static double[] Tone(double seconds, Func<double, double> pitch, Func<double, double> wave)
    {
        var turn = 0d;
        return Make(seconds, time =>
        {
            turn += pitch(time) / Rate;
            turn -= Math.Floor(turn);
            return wave(turn);
        });
    }

    public static double Sine(double turn) => Math.Sin(2 * Math.PI * turn);

    /// <summary>A sound that changes in volume.</summary>
    public static double[] Times(this double[] sound, Func<double, double> volume)
    {
        var result = new double[sound.Length];
        for (var i = 0; i < sound.Length; i++) result[i] = sound[i] * volume(i / (double)Rate);
        return result;
    }

    public static double[] Plus(this double[] sound, double[] other, double volume = 1)
    {
        var result = (double[])sound.Clone();
        for (var i = 0; i < Math.Min(sound.Length, other.Length); i++) result[i] += other[i] * volume;
        return result;
    }

    /// <summary>Like an amplifier that is turned up.</summary>
    public static double[] Drive(this double[] sound, double much) => Array.ConvertAll(sound, sample => Math.Tanh(sample * much));

    /// <summary>Leaves only what is lower.</summary>
    public static double[] Low(this double[] sound, double pitch, bool loops = false) => Filter(sound, _ => pitch, 0.707, 0, loops);

    /// <summary>Leaves only what is higher.</summary>
    public static double[] High(this double[] sound, double pitch, bool loops = false) => Filter(sound, _ => pitch, 0.707, 1, loops);

    /// <summary>Leaves only what is around a pitch.</summary>
    /// <param name="narrow">The higher, the more it rings.</param>
    public static double[] Around(this double[] sound, double pitch, double narrow, bool loops = false) => Filter(sound, _ => pitch, narrow, 2, loops);

    public static double[] Around(this double[] sound, Func<double, double> pitch, double narrow, bool loops = false) => Filter(sound, pitch, narrow, 2, loops);

    public static double[] Low(this double[] sound, Func<double, double> pitch, bool loops = false) => Filter(sound, pitch, 0.707, 0, loops);

    /// <summary>A gentle cut of what is lower.</summary>
    public static double[] Cut(double[] sound, double pitch, bool loops)
    {
        var keep = Math.Exp(-2 * Math.PI * pitch / Rate);
        var result = new double[sound.Length];
        var (before, last) = (0d, 0d);
        for (var i = loops ? -sound.Length : 0; i < sound.Length; i++)
        {
            var sample = sound[i < 0 ? i + sound.Length : i];
            last = keep * (last + sample - before);
            before = sample;
            if (i >= 0) result[i] = last;
        }

        return result;
    }

    /// <summary>Goes from 0 up and back to 0.</summary>
    /// <param name="up">How many seconds it takes to get there.</param>
    /// <param name="down">After how many more seconds hardly a third is left.</param>
    public static double Swell(double time, double up, double down) => time < 0 ? 0 : time < up ? 0.5 - 0.5 * Math.Cos(Math.PI * time / up) : Math.Exp(-(time - up) / down);

    /// <summary>From 0 to 1 between two moments.</summary>
    public static double Rise(double time, double from, double to)
    {
        var part = Math.Clamp((time - from) / (to - from), 0, 1);
        return part * part * (3 - 2 * part);
    }

    /// <param name="kind">0 lets through what is lower, 1 what is higher and 2 what is around the pitch.</param>
    private static double[] Filter(double[] sound, Func<double, double> pitch, double narrow, int kind, bool loops)
    {
        var result = new double[sound.Length];
        double a0 = 0, a1 = 0, a2 = 0, b1 = 0, b2 = 0, x1 = 0, x2 = 0, y1 = 0, y2 = 0, last = -1;
        for (var i = loops ? -sound.Length : 0; i < sound.Length; i++)
        {
            var place = i < 0 ? i + sound.Length : i;
            if (place % 32 == 0 && pitch(place / (double)Rate) is var now && now != last)
            {
                last = now;
                var turn = 2 * Math.PI * Math.Clamp(now, 10, Rate * 0.45) / Rate;
                var (cos, alpha) = (Math.Cos(turn), Math.Sin(turn) / (2 * narrow));
                (a0, a1, a2) = kind switch { 0 => ((1 - cos) / 2, 1 - cos, (1 - cos) / 2), 1 => ((1 + cos) / 2, -1 - cos, (1 + cos) / 2), _ => (alpha, 0, -alpha) };
                (a0, a1, a2, b1, b2) = (a0 / (1 + alpha), a1 / (1 + alpha), a2 / (1 + alpha), -2 * cos / (1 + alpha), (1 - alpha) / (1 + alpha));
            }

            var sample = sound[place];
            var next = a0 * sample + a1 * x1 + a2 * x2 - b1 * y1 - b2 * y2;
            (x2, x1, y2, y1) = (x1, sample, y1, next);
            if (i >= 0) result[place] = next;
        }

        return result;
    }
}
