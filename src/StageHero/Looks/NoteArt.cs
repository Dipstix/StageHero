using StageHero.Look;

namespace StageHero.Looks;

/// <summary>How a note is played. The player sees that by its cap, its ring and its body.</summary>
public enum NoteKind
{
    /// <summary>With a strum: a cap of a darker grey than the game has, so that it is not taken for a white one, in a black ring, on a body in the colour of the fret.</summary>
    Strum,

    /// <summary>Without a strum if the one before was hit: a white cap in a black ring, and a white line around the top of the body.</summary>
    Hopo,

    /// <summary>Only a tap: a dark cap in a white ring, on a dark body with an edge in the colour of the fret.</summary>
    Tap,
}

/// <summary>
/// Draws our own notes. A note says which fret it is for and how it is played, so our looks change what it is made of and nothing else:
/// the five colours and what makes one kind different from another are as in the game.
/// </summary>
/// <remarks>
/// The game has one picture for all of its notes, and each part of a note shows its own piece of that. Ours has the same parts in the same
/// places, and nothing in the rest. Notes that were missed, held notes and the glow of Stage Power are the game's own, and so are open notes
/// unless they are drawn with an effect (<see cref="EffectShape"/>).
/// </remarks>
public static class NoteArt
{
    /// <summary>Twice as fine as the game's own, because grooves and scratches are thin.</summary>
    public const int Size = 2048;

    /// <summary>The number of the colour that all notes get in Stage Power. The five before it are those of the frets.</summary>
    public const int PowerColor = 5;

    // All places are in the measure of the game's own picture, which is this wide and high, from its top left.
    private const double Whole = 1024, Tile = Whole / 5;

    // The game needs the rest of the processor while a song loads.
    private static readonly ParallelOptions Some = new() { MaxDegreeOfParallelism = 4 };

    private static readonly Dictionary<string, NoteStyle> Styles = new()
    {
        ["notes.vinyl"] = new VinylNotes(),
        ["notes.picks"] = new PickNotes(),
    };

    /// <summary>The looks that have a picture.</summary>
    public static IEnumerable<string> Ids => Styles.Keys;

    /// <summary>The picture for the notes. It takes a moment, but can be done on any thread.</summary>
    public static PicturePixels Draw(string id)
    {
        var style = Styles[id];
        return PicturePixels.Drawn(Size, Size, pixels => Parallel.For(0, Size, Some, row =>
        {
            var down = Whole - (row + 0.5) * Whole / Size;
            for (var (column, at) = (0, row * Size * 4); column < Size; column++, at += 4)
            {
                var paint = At(style, (column + 0.5) * Whole / Size, down);
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (Byte(paint.Red), Byte(paint.Green), Byte(paint.Blue), 255);
            }
        }));
    }

    /// <summary>A note as seen from above, to show in a list. The body and the ring are wider than on the highway, where they are seen from the side.</summary>
    /// <param name="fret">0 is green.</param>
    /// <param name="right">How far from the middle, where 1 is the edge of the note.</param>
    /// <param name="up">The same.</param>
    public static Paint FromAbove(string id, int fret, double right, double up, NoteKind kind = NoteKind.Strum)
    {
        const double Cap = 0.5, Ring = 0.7, Body = 0.94;
        var style = Styles[id];
        var (away, turn) = (Away(right, up), Math.Atan2(right, -up));
        var paint = away switch
        {
            < Cap => style.Cap(kind, right / Cap * CapPart.Top, up / Cap * CapPart.Top),
            < Ring => style.Ring(kind, (away - Cap) / (Ring - Cap), turn),
            < Body => style.Body(kind, fret, (away - Ring) / (Body - Ring), turn),
            _ => style.Edge((turn / (2 * Math.PI) + 1) % 1, 0.5),
        };
        return new Paint(Byte(paint.Red), Byte(paint.Green), Byte(paint.Blue)); // where it shines there is more light than a picture can have
    }

    /// <summary>What is at a place of the picture. Each part of a note shows one of these pieces.</summary>
    private static Paint At(NoteStyle style, double x, double y)
    {
        var column = Math.Min((int)(x / Tile), 4);
        var right = x - (column + 0.5) * Tile;
        return y switch
        {
            < 27 => Paint.Grey(8), // the dark gap between the body and the edge below it
            < 173 when x < 146 => Cap(style, NoteKind.Strum, x - 74, y - 100.5, 221.7),
            < 318 when x < 146 => Cap(style, NoteKind.Tap, x - 74, y - 246.7, 221.7),
            >= 113 and < 318 when column == 4 => Body(style, NoteKind.Tap, PowerColor, right, y - 216),
            >= 318 and < 523 when column == 4 => Body(style, NoteKind.Strum, PowerColor, right, y - 421.6),
            >= 523 and < 728 when column == 0 && Away(right, y - 627) < 10.5 => Cap(style, NoteKind.Hopo, x - 103, y - 627.1, 35.1),
            >= 523 and < 728 when column == 0 && Away(right, y - 627) < 34 => style.Ring(NoteKind.Tap, 0.5, 0), // for two shapes of another size, so it is the same all over
            >= 523 and < 728 when column == 1 && IsInside(right, y - 626.4) => BlackRing(style, right, y - 626.4),
            >= 523 and < 728 => Body(style, NoteKind.Tap, column, right, y - 626.4),
            >= 728 and < 933 when IsInside(right, y - 831.4) => style.HopoLine(column), // only on notes without a strum
            >= 728 and < 933 => Body(style, NoteKind.Strum, column, right, y - 831.4),
            >= 933 => style.Edge(Math.Clamp((x - 6) / 1014, 0, 1), (992 - y) / 42),
            _ => Paint.Grey(30),
        };
    }

    /// <summary>All caps are turned by a quarter and a little more in the picture.</summary>
    /// <param name="size">How much of the picture is 1 of the highway's measure.</param>
    private static Paint Cap(NoteStyle style, NoteKind kind, double right, double down, double size)
    {
        const double Turned = 0.0886;
        var (cos, sin) = (Math.Cos(Turned), Math.Sin(Turned));
        return style.Cap(kind, (right * sin - down * cos) / size, (-right * cos - down * sin) / size);
    }

    /// <summary>The front of a note is on the left in the picture, also for the body.</summary>
    private static Paint BlackRing(NoteStyle style, double right, double down)
    {
        const double Size = 196, Inner = 0.235;
        var (across, along) = (down / Size, right / Size);
        var turn = Math.Atan2(across, -along);
        var outer = 1 / Away(Math.Sin(turn) / 0.357, Math.Cos(turn) / 0.314);
        return style.Ring(NoteKind.Strum, (Away(across, along) - Inner) / (outer - Inner), turn);
    }

    private static Paint Body(NoteStyle style, NoteKind kind, int color, double right, double down)
    {
        const double Size = 240;
        var (across, along) = (down / Size, right / Size);
        var turn = Math.Atan2(across, -along);
        return style.Body(kind, color, DownTheSide(across, along, turn), turn);
    }

    /// <summary>The top of the body is an oval and its bottom nearly a square. This is how far a place is from one to the other, by its real height.</summary>
    private static double DownTheSide(double across, double along, double turn)
    {
        var top = Away(across / 0.358, along / 0.316) - 1;
        var bottom = 1 - Math.Cbrt(Math.Pow(Math.Abs(across) / 0.386, 3) + Math.Pow(Math.Abs(along) / 0.347, 3));
        if (top <= 0) return 0;
        if (bottom <= 0) return 1;
        var part = top / (top + bottom);
        var corner = Math.Abs(Math.Sin(2 * turn)); // the corners are not as steep as the rest
        return part * (1.178 - 0.285 * part + (1 - part) * (1.688 * corner * corner - 2.146 * corner + 0.22 * Math.Pow(Math.Sin(4 * turn), 2)));
    }

    /// <summary>Between the flat ring and the body, where the picture has some room.</summary>
    private static bool IsInside(double right, double down) => Away(right / 65.7, down / 74.7) < 1;

    private static double Away(double right, double down) => Math.Sqrt(right * right + down * down);

    private static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
