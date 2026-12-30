namespace StageHero.Characters;

/// <summary>
/// The camera of the window on the character page. How big someone is in it is decided once, before anyone sees them. While they
/// lean from side to side with their guitar the camera goes with them, because a window with room for all of that at once would
/// make them small.
/// </summary>
public sealed class PreviewCamera
{
    /// <summary>The fastest that the camera goes aside by itself, in metres a second.</summary>
    public const float Fastest = 0.6f;

    /// <summary>How far whoever is in the window is turned, in degrees. From straight ahead the neck of the guitar would take a third of the width.</summary>
    public const float Turned = 25f;

    /// <summary>How far the camera goes around them to each side, in degrees, and how many seconds there and back take.</summary>
    private const float Sway = 6f, SwayTime = 11f;

    /// <summary>How far they turn by themselves to each side of how they stand at first, in degrees. This is a guess on the safe side.</summary>
    private const float Dance = 10f;

    /// <summary>Room for leaning to one side, which the first pose does not show. Without it the two widest bosses touched the edges.</summary>
    private const float Lean = 1.05f;

    /// <summary>How much of the height of the window someone fills if they are all shown as big as they can be.</summary>
    private const float Fill = 0.88f;

    /// <summary>What the window shows of a tall person of the game. Everyone is half-way between that and as big as they can be, so small people still look small.</summary>
    private const float Usual = 1.95f;

    /// <summary>Nothing that sticks out far makes someone tiny.</summary>
    private const float Most = 2.9f;

    /// <summary>The empty edge around someone, as a part of the window, and what is left of it at the worst moment.</summary>
    private const float Edge = 0.03f, LeastEdge = 0.02f;

    /// <summary>How fast the camera follows, and how fast it believes a new measurement. More is faster.</summary>
    private const float Following = 12f, Learning = 8f;

    private readonly float _shape;
    private float _speed;
    private float _pastLeft, _pastRight; // how much further someone goes than their guide
    private float _newLeft, _newRight;
    private bool _isNew = true;

    /// <param name="shape">The width of the window for its height.</param>
    public PreviewCamera(float shape) => _shape = shape;

    /// <summary>To measure from before <see cref="Begin"/>: all sides that they may show while someone looks at them.</summary>
    public static IReadOnlyList<PreviewLens> Sides { get; } = new[] { -1f, -0.5f, 0f, 0.5f, 1f }.Select(part => new PreviewLens(Turned + part * (Sway + Dance), 0f, Usual)).ToList();

    /// <summary>From where the camera looks now.</summary>
    public PreviewLens Lens { get; private set; } = new(Turned, 0f, Usual);

    /// <summary>How far they were from the nearer side of the window at the worst moment so far, as a part of its width.</summary>
    public float Nearest { get; private set; }

    /// <summary>Decides how big someone is.</summary>
    /// <param name="sides">What they measure from each of <see cref="Sides"/>.</param>
    public void Begin(IReadOnlyCollection<PreviewFrame> sides)
    {
        var (width, top) = (sides.Max(side => side.Width), sides.Max(side => side.Top));
        var least = Math.Max(top / (1f - PreviewLens.Floor - Edge), width * Lean / _shape / (1f - 2f * Edge));
        Lens = new PreviewLens(Turned, 0f, Math.Min(Most, Math.Max(least, (top / Fill + Usual) / 2f)));
        (_isNew, _speed, Nearest) = (true, 0f, 1f);
    }

    /// <summary>Goes around them. Call this every frame, before anything is measured.</summary>
    /// <param name="seconds">Since the first picture.</param>
    public void Turn(double seconds) => Lens = Lens with { Turn = Turned - Sway * (float)Math.Sin(seconds * 2 * Math.PI / SwayTime) };

    /// <summary>Learns how much further someone goes than the few points that are looked at in every frame. The first picture needs this.</summary>
    public void Learn(PreviewFrame all, PreviewFrame guide)
    {
        (_newLeft, _newRight) = (all.Left - guide.Left, all.Right - guide.Right);
        if (_isNew) (_pastLeft, _pastRight) = (_newLeft, _newRight);
    }

    /// <summary>Goes aside with them. Call this every frame.</summary>
    /// <param name="guide">A few points that move like the rest, such as the bones and the guitar.</param>
    /// <param name="passed">Seconds since the last frame.</param>
    public void Follow(PreviewFrame guide, float passed)
    {
        var learned = 1f - MathF.Exp(-Learning * passed);
        _pastLeft += (_newLeft - _pastLeft) * learned;
        _pastRight += (_newRight - _pastRight) * learned;
        var (left, right) = (guide.Left + _pastLeft, guide.Right + _pastRight);
        var (goal, old) = ((left + right) / 2f, Lens.Middle);
        var middle = _isNew ? goal : Closer(goal, passed);

        // Nobody is cut off to keep the camera calm.
        var room = Lens.Height * _shape;
        var reach = room * (0.5f - LeastEdge);
        middle = right - left < 2f * reach ? Math.Clamp(middle, right - reach, left + reach) : goal;
        if (!_isNew && passed > 0f) _speed = Math.Clamp((middle - old) / passed, -Fastest, Fastest);
        _isNew = false;
        Lens = Lens with { Middle = middle };
        Nearest = Math.Min(Nearest, 0.5f - Math.Max(right - middle, middle - left) / room);
    }

    /// <summary>Where someone is in the picture, from 0 at the left and below to 1.</summary>
    public (float Left, float Right, float Top) InPicture(PreviewFrame all)
    {
        var room = Lens.Height * _shape;
        return (0.5f - (all.Right - Lens.Middle) / room, 0.5f - (all.Left - Lens.Middle) / room, PreviewLens.Floor + all.Top / Lens.Height);
    }

    /// <summary>Like a spring that comes to rest at its goal without swinging.</summary>
    private float Closer(float goal, float passed)
    {
        var away = Lens.Middle - goal;
        var push = (_speed + Following * away) * passed;
        var wanted = goal + (away + push) * MathF.Exp(-Following * passed);
        return Math.Clamp(wanted, Lens.Middle - Fastest * passed, Lens.Middle + Fastest * passed);
    }
}
