namespace StageHero.Looks;

/// <summary>
/// The shapes that our effects are drawn on, in the measure of the highway: a fret is 1 wide, 0 is the height of the lane and the line of
/// the frets, and forward is away from the player. Everything that moves is moved by the effect itself.
/// </summary>
/// <remarks>The test pictures of tools/effects are made with this file too. So it knows nothing of the game, and has to be plain C# 9.</remarks>
public sealed class EffectShape
{
    /// <summary>How many of the last hits an effect knows about.</summary>
    public const int Hits = 8;

    private const float Side = 2.51f, Above = 0.004f, From = -4, To = 30;

    // How much higher the back of a note to tap is, for each step away from the player. And an open note: how far its round ends are from the
    // middle for each kind, and how much smaller they are than other notes. The dark middle of one to strum is short, so that most of it has
    // its colour. Note.hlsl has the same numbers.
    private const float PlateLean = 0.36f, OpenSize = 0.5f, OpenCap = 0.45f;
    private static readonly float[] OpenHalf = { 1.76f, 1.25f, 1.76f };

    private readonly List<float> _places = new(), _normals = new(), _extras = new();
    private readonly List<int> _corners = new();

    // The rings of a note from the outside in: which part it is, how far out, how high, and how round. Each part has corners of its own.
    private static readonly (int Part, float Out, float Up, float Round)[] Plain =
    {
        // the rim has the shape of a fret, and the dome is a circle
        (0, 0.97f, -0.075f, 0f), (0, 1.04f, -0.035f, 0f), (0, 1.04f, 0.012f, 0f), (0, 1.0f, 0.034f, 0f), (0, 0.92f, 0.044f, 0f),
        (1, 0.92f, 0.044f, 0f), (1, 0.82f, 0.058f, 0.1f), (1, 0.70f, 0.068f, 0.4f), (1, 0.55f, 0.074f, 1f),
        (2, 0.56f, 0.07f, 1f), (2, 0.56f, 0.112f, 1f), (2, 0.52f, 0.132f, 1f), (2, 0.40f, 0.150f, 1f), (2, 0.22f, 0.160f, 1f), (2, 0.001f, 0.163f, 1f),
    };

    // To strum: a foot in the shape of a fret, glass that goes up over a round shoulder to a neck, and a cork in it.
    private static readonly (int Part, float Out, float Up, float Round)[] Bottle =
    {
        (0, 0.97f, -0.075f, 0f), (0, 1.04f, -0.035f, 0f), (0, 1.04f, 0.018f, 0f), (0, 1.0f, 0.040f, 0f), (0, 0.93f, 0.050f, 0f),
        (1, 0.93f, 0.050f, 0f), (1, 0.92f, 0.077f, 0.1f), (1, 0.88f, 0.105f, 0.25f), (1, 0.80f, 0.129f, 0.5f), (1, 0.69f, 0.145f, 0.8f), (1, 0.52f, 0.157f, 1f), (1, 0.40f, 0.167f, 1f), (1, 0.36f, 0.180f, 1f), (1, 0.001f, 0.180f, 1f),
        (2, 0.38f, 0.173f, 1f), (2, 0.39f, 0.206f, 1f), (2, 0.36f, 0.226f, 1f), (2, 0.29f, 0.235f, 1f), (2, 0.16f, 0.239f, 1f), (2, 0.001f, 0.240f, 1f),
    };

    // Without a strum: smaller, higher and round, with no cork.
    private static readonly (int Part, float Out, float Up, float Round)[] Bulb =
    {
        (0, 0.78f, -0.075f, 0.2f), (0, 0.84f, -0.035f, 0.2f), (0, 0.84f, 0.018f, 0.2f), (0, 0.80f, 0.040f, 0.2f), (0, 0.74f, 0.050f, 0.2f),
        (1, 0.74f, 0.050f, 0.2f), (1, 0.76f, 0.100f, 0.5f), (1, 0.74f, 0.150f, 0.8f), (1, 0.68f, 0.200f, 1f), (1, 0.57f, 0.245f, 1f), (1, 0.41f, 0.280f, 1f), (1, 0.21f, 0.300f, 1f), (1, 0.001f, 0.306f, 1f),
    };

    // To tap: only a thin plate. It leans back, so that the player sees its dark face.
    private static readonly (int Part, float Out, float Up, float Round)[] Plate =
    {
        (0, 0.98f, -0.045f, 0f), (0, 1.04f, -0.015f, 0f), (0, 1.04f, 0.012f, 0f), (0, 1.0f, 0.026f, 0f),
        (1, 1.0f, 0.026f, 0f), (1, 0.70f, 0.028f, 0f), (1, 0.35f, 0.028f, 0f), (1, 0.001f, 0.028f, 0f),
    };

    private static readonly (int Part, float Out, float Up, float Round)[] Record =
    {
        (0, 1.04f, -0.07f, 1f), (0, 1.10f, -0.04f, 1f), (0, 1.10f, 0.050f, 1f), (0, 1.07f, 0.072f, 1f), (0, 1.02f, 0.078f, 1f),
        (1, 1.02f, 0.078f, 1f), (1, 0.99f, 0.072f, 1f), (1, 0.70f, 0.076f, 1f), (1, 0.38f, 0.080f, 1f), (1, 0.001f, 0.080f, 1f),
        (2, 0.34f, 0.076f, 1f), (2, 0.34f, 0.114f, 1f), (2, 0.31f, 0.130f, 1f), (2, 0.24f, 0.137f, 1f), (2, 0.10f, 0.140f, 1f), (2, 0.07f, 0.124f, 1f), (2, 0.001f, 0.122f, 1f),
    };

    // A small single with a high white label on it.
    private static readonly (int Part, float Out, float Up, float Round)[] Single =
    {
        (0, 0.82f, -0.07f, 1f), (0, 0.88f, -0.04f, 1f), (0, 0.88f, 0.014f, 1f), (0, 0.85f, 0.036f, 1f), (0, 0.80f, 0.042f, 1f),
        (1, 0.80f, 0.042f, 1f), (1, 0.66f, 0.044f, 1f),
        (2, 0.70f, 0.040f, 1f), (2, 0.70f, 0.110f, 1f), (2, 0.66f, 0.158f, 1f), (2, 0.55f, 0.194f, 1f), (2, 0.36f, 0.220f, 1f), (2, 0.10f, 0.232f, 1f), (2, 0.001f, 0.233f, 1f),
    };

    private static readonly (int Part, float Out, float Up, float Round)[] Pick =
    {
        (0, 0.97f, -0.06f, 0f), (0, 1.03f, -0.025f, 0f), (0, 1.03f, 0.012f, 0f), (0, 0.99f, 0.032f, 0f), (0, 0.94f, 0.042f, 0f),
        (1, 0.94f, 0.042f, 0f), (1, 0.82f, 0.054f, 0f), (1, 0.66f, 0.062f, 0.1f), (1, 0.38f, 0.066f, 0.35f), (1, 0.001f, 0.066f, 0.35f),
        (2, 0.28f, 0.060f, 0.45f), (2, 0.28f, 0.092f, 0.45f), (2, 0.25f, 0.106f, 0.45f), (2, 0.20f, 0.113f, 0.45f), (2, 0.11f, 0.118f, 0.45f), (2, 0.001f, 0.116f, 0.45f),
    };

    // A small one, thick with light in the middle.
    private static readonly (int Part, float Out, float Up, float Round)[] SmallPick =
    {
        (0, 0.76f, -0.06f, 0f), (0, 0.82f, -0.025f, 0f), (0, 0.82f, 0.012f, 0f), (0, 0.79f, 0.032f, 0f), (0, 0.75f, 0.042f, 0f),
        (1, 0.75f, 0.042f, 0f), (1, 0.62f, 0.050f, 0.1f),
        (2, 0.66f, 0.046f, 0.1f), (2, 0.65f, 0.110f, 0.15f), (2, 0.60f, 0.155f, 0.25f), (2, 0.48f, 0.190f, 0.4f), (2, 0.28f, 0.212f, 0.5f), (2, 0.001f, 0.220f, 0.5f),
    };

    // In the order of the numbers in Guitar.hlsl.
    private static readonly string[] Guitars = { "keith", "kickflip", "lorraine", "foreman", "choirmaster", "goldie", "headliner", "protello", "chopula", "fyre" };

    private EffectShape() { }

    /// <summary>Three numbers for each point: right, up and forward.</summary>
    public float[] Places => _places.ToArray();

    /// <summary>Three numbers for each point: where its side looks to.</summary>
    public float[] Normals => _normals.ToArray();

    /// <summary>Four numbers for each point, which mean something else for each effect.</summary>
    public float[] Extras => _extras.ToArray();

    /// <summary>Three points for each triangle.</summary>
    public int[] Corners => _corners.ToArray();

    /// <summary>What the effects for guitars call the guitar of this boss.</summary>
    public static int GuitarNumber(string boss) => Array.IndexOf(Guitars, boss);

    /// <param name="effect">The name of the effect, such as "Lanes/Deep".</param>
    /// <param name="kind">For a fire: 0 for the frets, and 1 for the hands of a performer. For notes: 0 to strum, 1 without a strum, 2 to tap. Each has an outline of its own, because that is what can be told apart from far away.</param>
    /// <param name="isOpen">Only for notes: one without a fret, which is a bar across the lane.</param>
    public static EffectShape For(string effect, int kind = 0, bool isOpen = false)
    {
        var shape = new EffectShape();
        var half = isOpen ? OpenHalf[kind] : 0;
        if (effect == "Notes/Vinyl") shape.AddNote(kind switch { 1 => Single, 2 => Plate, _ => Record }, Circle, lean: kind == 2 ? PlateLean : 0, openHalf: half);
        else if (effect == "Notes/Picks") shape.AddNote(kind switch { 1 => SmallPick, 2 => Plate, _ => Pick }, isOpen ? Circle : kind == 2 ? TurnedTriangle : Triangle, lean: kind == 2 ? PlateLean : isOpen ? 0 : 0.16f, capAhead: isOpen || kind == 2 ? 0 : kind == 0 ? -0.012f : 0.062f, openHalf: half);
        else if (effect.StartsWith("Notes/")) shape.AddNote(kind switch { 1 => Bulb, 2 => Plate, _ => Bottle }, Outline, lean: kind == 2 ? PlateLean : 0, openHalf: half);
        else if (effect == "Shop/Note") shape.AddNote(Plain, Outline);
        else if (effect.StartsWith("Hits/")) shape.AddHits();
        else if (effect.StartsWith("Fire/")) shape.AddSwarm(kind > 0);
        else if (effect == "Shop/Highway") shape.AddFlat(-3.1f, 3.1f, From, To, 0.006f, 0);
        else if (effect == "Shop/Backdrop" || effect.EndsWith("/Tower") || effect.EndsWith("/Stacks")) shape.AddGates(1);
        else if (effect == "Guitars/Air") shape.AddAir();
        else if (effect.EndsWith("/Walls")) shape.AddWalls();
        else if (effect.EndsWith("/Sparks")) shape.AddSparks(360);
        else if (effect.EndsWith("/Gates")) shape.AddGates(2);
        else shape.AddFlat(-Side, Side, From, To, Above, 0);
        return shape;
    }

    /// <summary>A note, and room for light around it. The first extra is the part (0 the rim, 1 the glass, 2 the dome, 3 the light), then how far around and how far out, and how high without the lean.</summary>
    /// <param name="lean">How much higher its back is than its front, so that the player sees more of its top.</param>
    /// <param name="capAhead">How far its cap is moved ahead of its outline, so that the middle of the cap is where the note is hit.</param>
    /// <param name="openHalf">For an open note, which is half as big and pulled apart in the middle until it is a bar: how far each half is moved. 0 for all others.</param>
    private void AddNote((int Part, float Out, float Up, float Round)[] rings, Func<float, float, (float Right, float Ahead)> outline, float lean = 0, float capAhead = 0, float openHalf = 0)
    {
        const int Around = 48;
        for (var ring = 0; ring < rings.Length; ring++)
        {
            var (part, far, up, round) = rings[ring];
            var (before, after) = (ring > 0 && rings[ring - 1].Item1 == part ? rings[ring - 1] : rings[ring], ring + 1 < rings.Length && rings[ring + 1].Item1 == part ? rings[ring + 1] : rings[ring]);
            var (rise, run) = (after.Item3 - before.Item3, (before.Item2 - after.Item2) * 0.4f);
            for (var step = 0; step <= Around; step++)
            {
                var turn = 2 * MathF.PI * (openHalf > 0 ? step + 0.5f : step) / Around; // the two ends of an open note are the same then
                var (right, ahead) = outline(turn, round);
                if (part == 2) ahead += capAhead;
                var size = MathF.Max(MathF.Sqrt(rise * rise + run * run), 1e-5f);
                var length = MathF.Sqrt(right * right + ahead * ahead);
                var (x, y, z) = (right * far, up + lean * (ahead * far + 0.3f), ahead * far);
                if (openHalf > 0) (x, y, z) = (x * OpenSize + (right > 0 ? 1 : -1) * (part == 2 && openHalf == OpenHalf[0] ? OpenCap : openHalf), y * OpenSize, z * OpenSize);
                Add(x, y, z, right / length * rise / size, run / size, ahead / length * rise / size - lean * run / size, part, (float)step / Around, far, up);
                if (step == Around || ring + 1 == rings.Length || rings[ring + 1].Item1 != part) continue;
                var at = _places.Count / 3 - 1;
                AddCorners(at, at + Around + 1, at + 1, at + 1, at + Around + 1, at + Around + 2);
            }
        }

        if (openHalf > 0) AddFlat(-2.5f, 2.5f, -0.7f, 2.4f, -0.01f, 3);
        else AddFlat(-1, 1, -1, 3.1f, -0.06f, 3);
    }

    /// <summary>How far a note goes at an angle: from a square with round corners to a circle.</summary>
    private static (float Right, float Ahead) Outline(float turn, float round)
    {
        var (right, ahead) = (MathF.Cos(turn), MathF.Sin(turn));
        var square = MathF.Pow(MathF.Pow(MathF.Abs(right), 3.2f) + MathF.Pow(MathF.Abs(ahead), 3.2f), -1 / 3.2f);
        return (right * (square * 0.404f * (1 - round) + 0.385f * round), ahead * (square * 0.364f * (1 - round) + 0.385f * round));
    }

    private static (float Right, float Ahead) Circle(float turn, float round) => (MathF.Cos(turn) * 0.39f, MathF.Sin(turn) * 0.39f);

    /// <summary>A pick to tap points away from the player, so that its outline is another one than that of a pick to strum.</summary>
    private static (float Right, float Ahead) TurnedTriangle(float turn, float round)
    {
        var (right, ahead) = Triangle(turn, round);
        return (-right, -ahead);
    }

    /// <summary>From a long pick that points to the player to a circle. The player sees it from far down, so it has to be longer than a real one to look like one.</summary>
    private static (float Right, float Ahead) Triangle(float turn, float round)
    {
        const float Sharp = 4.6f;
        var sum = 0f;
        for (var side = 0; side < 3; side++) sum += MathF.Pow(MathF.Max(0, MathF.Cos(turn - MathF.PI * (0.5f + side * 2 / 3f))), Sharp);
        var far = 0.255f / MathF.Pow(sum, 1 / Sharp);
        var (right, ahead) = (MathF.Cos(turn) * far * 0.98f, MathF.Sin(turn) * far);
        ahead = (ahead < 0 ? ahead * 1.3f : ahead) + 0.045f;
        return (right * (1 - round) + MathF.Cos(turn) * 0.36f * round, ahead * (1 - round) + MathF.Sin(turn) * 0.36f * round);
    }

    /// <summary>For each hit a picture that stands up at the fret, light that lies on the lane, and splinters. The first extra is the part (0, 1 or 2), then which hit it is, and then the place in it.</summary>
    private void AddHits()
    {
        const int Splinters = 14;
        for (var hit = 0; hit < Hits; hit++)
        {
            foreach (var part in new[] { 1, 0 }) AddCard(part, hit);
            for (var i = 0; i < Splinters; i++)
            {
                var at = _places.Count / 3;
                for (var corner = 0; corner < 3; corner++) Add(corner - 1, i, 0, 0, 1, 0, 2, hit, corner, i);
                AddCorners(at, at + 1, at + 2);
            }
        }
    }

    /// <summary>The small pieces that a fire is made of: flames and sparks, each a card with four corners. The extra is the kind, the finger, the number of the piece, and the corner.</summary>
    /// <param name="isOnStage">For the ten fingers of a performer, and otherwise for the five frets.</param>
    private void AddSwarm(bool isOnStage)
    {
        var (fingers, flames, sparks) = isOnStage ? (10, 72, 10) : (5, 120, 14);
        for (var finger = 0; finger < fingers; finger++)
        {
            for (var i = 0; i < flames + sparks; i++)
            {
                var at = _places.Count / 3;
                for (var corner = 0; corner < 4; corner++) Add(corner % 2, i, corner / 2, 0, 1, 0, i < flames ? 0 : 1, finger, i < flames ? i : i - flames, corner);
                AddCorners(at, at + 2, at + 1, at + 1, at + 2, at + 3);
            }
        }
    }

    /// <summary>One along each side of the lane.</summary>
    private void AddWalls()
    {
        const float Out = 2.72f, High = 3.2f;
        foreach (var side in new[] { -1, 1 })
        {
            var at = _places.Count / 3;
            foreach (var (up, ahead) in new[] { (0, From), (1, From), (0, To), (1, To) }) Add(side * Out, up * High, ahead, -side, 0, 0, side, up, ahead, 0);
            AddCorners(at, at + 1, at + 2, at + 2, at + 1, at + 3);
        }
    }

    /// <summary>Small cards that the effect throws around. The first extra is which one it is.</summary>
    private void AddSparks(int count)
    {
        for (var i = 0; i < count; i++) AddCard(0, i);
    }

    /// <summary>For what is in the air around a guitar: one card in front of it, one behind it, and small ones that fly. The first extra is which of these it is.</summary>
    private void AddAir()
    {
        const int Small = 48;
        AddCard(0, 0);
        AddCard(1, 0);
        for (var i = 0; i < Small; i++) AddCard(2, i);
    }

    /// <summary>Pictures that stand across the lane.</summary>
    private void AddGates(int count)
    {
        for (var i = 0; i < count; i++) AddCard(0, i);
    }

    private void AddCard(int part, int number)
    {
        var at = _places.Count / 3;
        foreach (var (right, up) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) Add(right, up, 0, 0, 1, 0, part, number, right, up);
        AddCorners(at, at + 2, at + 1, at + 1, at + 2, at + 3);
    }

    private void AddFlat(float left, float right, float from, float to, float up, int part)
    {
        var at = _places.Count / 3;
        foreach (var (x, z) in new[] { (left, from), (right, from), (left, to), (right, to) }) Add(x, up, z, 0, 1, 0, part, x, z, 0);
        AddCorners(at, at + 2, at + 1, at + 1, at + 2, at + 3);
    }

    private void Add(float right, float up, float ahead, float toRight, float toUp, float toAhead, float a, float b, float c, float d)
    {
        _places.AddRange(new[] { right, up, ahead });
        _normals.AddRange(new[] { toRight, toUp, toAhead });
        _extras.AddRange(new[] { a, b, c, d });
    }

    private void AddCorners(params int[] corners) => _corners.AddRange(corners);
}
