namespace StageHero.Looks;

/// <summary>Chance that looks like nature, for worn surfaces. It is the same every time, and goes round: the end of the picture fits its start.</summary>
public static class Roughness
{
    /// <summary>Soft spots, from 0 to 1.</summary>
    /// <param name="across">Where, in the measures of the highway.</param>
    /// <param name="along">The same, from 0 to <paramref name="length"/>.</param>
    /// <param name="wide">About how wide a spot is.</param>
    /// <param name="long">About how long a spot is.</param>
    /// <param name="length">After this it begins again.</param>
    /// <param name="seed">Another one gives other spots.</param>
    public static double Spots(double across, double along, double wide, double @long, double length, int seed)
    {
        var rows = Math.Max(1, (int)Math.Round(length / @long)); // a whole number of them, or the ends would not fit
        var (x, y) = (across / wide, along / length * rows);
        var (column, row) = ((int)Math.Floor(x), (int)Math.Floor(y));
        var (right, up) = (Smooth(x - column), Smooth(y - row));
        var (low, high) = (Mix(At(column, row), At(column + 1, row), right), Mix(At(column, row + 1), At(column + 1, row + 1), right));
        return Mix(low, high, up);

        double At(int c, int r) => Chance(c, (r % rows + rows) % rows, seed);
    }

    /// <summary>Big spots with smaller ones in them, down to an eighth of the size. From 0 to 1, and mostly near the middle.</summary>
    public static double Stains(double across, double along, double wide, double @long, double length, int seed)
    {
        // Pushed aside a little, or the spots would stand in rows.
        var push = Spots(across, along, wide * 0.7, @long * 0.7, length, seed + 7) - 0.5;
        across += push * wide * 0.9;
        along += (Spots(across, along, wide * 0.6, @long * 0.6, length, seed + 13) - 0.5) * @long * 0.9;

        double sum = 0, all = 0;
        for (var (i, part) = (0, 1.0); i < 4; i++, part /= 2, wide /= 2, @long /= 2)
        {
            sum += part * Spots(across, along, wide, @long, length, seed + i * 101);
            all += part;
        }

        return sum / all;
    }

    /// <summary>Tiny dots here and there: 1 in the middle of one, and 0 between them.</summary>
    /// <param name="apart">At least about this far from each other, and never as big.</param>
    /// <param name="share">How many of the places for a dot have one, from 0 to 1.</param>
    public static double Dots(double across, double along, double apart, double share, double length, int seed)
    {
        var rows = (int)Math.Round(length / apart);
        var (x, y) = (across / apart, along / length * rows);
        var (column, row) = ((int)Math.Floor(x), ((int)Math.Floor(y) % rows + rows) % rows);
        if (Chance(column, row, seed) >= share) return 0;
        var size = 0.12 + 0.2 * Chance(column, row, seed + 1);
        var (right, up) = (x - Math.Floor(x) - Place(2), y - Math.Floor(y) - Place(3));
        return Step(1, 0.4, Math.Sqrt(right * right + up * up) / size);

        double Place(int more) => size + (1 - 2 * size) * Chance(column, row, seed + more); // all of it is in its own place
    }

    /// <summary>A number from 0 to 1 that belongs to a place.</summary>
    public static double Chance(int column, int row, int seed)
    {
        unchecked
        {
            var mix = (uint)(column * 374761393 + row * 668265263 + seed * 1274126177);
            mix = (mix ^ (mix >> 13)) * 1274126177;
            mix = (mix ^ (mix >> 16)) * 2246822519;
            return (mix ^ (mix >> 15)) / (double)uint.MaxValue;
        }
    }

    /// <summary>From 0 at one value to 1 at the other, without a sharp bend.</summary>
    public static double Step(double from, double to, double value) => Smooth(Math.Clamp((value - from) / (to - from), 0, 1));

    private static double Smooth(double part) => part * part * (3 - 2 * part);

    private static double Mix(double a, double b, double part) => a + (b - a) * part;
}
