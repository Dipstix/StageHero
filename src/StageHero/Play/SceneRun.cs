using StageHero.Careers;

namespace StageHero.Play;

/// <summary>
/// Shows scenes of the story one after another, each like a small film. First comes the title. Then the lines come one by one, and
/// each sentence of a line by itself, because the joke is often in the last one. Then the band is counted up, and last comes who
/// waits next.
/// </summary>
public sealed class SceneRun
{
    /// <summary>A scene has moments: first the title, then one for each line, and after the last line the band and who waits next.</summary>
    public const int Title = 0;

    private const double FirstLineAt = 1.9;
    private const double SecondsPerLine = 0.45;
    private const double SecondsPerSentence = 0.42;
    private const double SecondsPerLetter = 0.028;
    private const double AfterLastLine = 0.6; // so that the last joke has its moment
    private const double FansSeconds = 1.3;
    private const double FadeSeconds = 0.35;
    private const double RoomSeconds = 0.45;
    private const double SignalSeconds = 1.2;
    private const double Pause = 0.4;

    private readonly IReadOnlyList<ScenePage> _pages;
    private IReadOnlyList<IReadOnlyList<string>> _sentences = null!; // of each line
    private double[][] _starts = null!; // when each of them comes, in seconds after the page
    private double _bandAt;
    private int _at;
    private double _since;
    private double? _hurriedAt; // also after the page

    /// <param name="pages">At least one.</param>
    public SceneRun(IReadOnlyList<ScenePage> pages, double now)
    {
        _pages = pages;
        Begin(now);
    }

    public ScenePage Page => _pages[_at];

    public bool IsOver { get; private set; }

    public double Age(double now) => now - _since;

    /// <summary>The moment when the numbers of the band come.</summary>
    public int BandMoment => Page.Scene.Lines.Count + 1;

    /// <summary>The moment when it shows who waits next.</summary>
    public int NextMoment => BandMoment + 1;

    /// <summary>Everything is there, so green goes on. Before that it makes the rest come at once.</summary>
    public bool IsAllThere(double now) => _hurriedAt is not null || Age(now) >= StartOf(NextMoment) + FadeSeconds + Pause;

    /// <summary>When a moment begins, in seconds after the page came. The player may have asked for the rest before that.</summary>
    public double StartOf(int moment) => Math.Min(moment == Title ? 0 : moment < BandMoment ? _starts[moment - 1][0] : moment == BandMoment ? _bandAt : _bandAt + FansSeconds, _hurriedAt ?? double.MaxValue);

    /// <summary>When something begins that belongs to a sentence, in seconds after the page came, however much the player hurries.</summary>
    /// <param name="sentence">0 for the first one of a line, and for all other moments.</param>
    public double PlannedStartOf(int moment, int sentence) => moment > Title && moment < BandMoment ? _starts[moment - 1][sentence] : moment == Title ? 0 : moment == BandMoment ? _bandAt : _bandAt + FansSeconds;

    /// <summary>The player asked for everything before this second had come.</summary>
    public bool HasHurriedPast(double seconds) => _hurriedAt is { } hurried && seconds >= hurried;

    /// <summary>The player asked for everything before this moment had come.</summary>
    public bool IsSkipped(int moment) => _hurriedAt is { } hurried && moment > Title && StartOf(moment) >= hurried;


    /// <summary>How visible the big title is, which makes room for the first line.</summary>
    public float BigTitle(double now) => Since(0.15, FadeSeconds, now) * (1f - Since(FirstLineAt - FadeSeconds, FadeSeconds, now));

    /// <summary>How visible a line is, from 0 to 1, or its first sentence if it has more. The one after the last line is who waits next.</summary>
    public float Line(int index, double now) => Since(index == _starts.Length ? _bandAt + FansSeconds : _starts[index][0], FadeSeconds, now);

    public IReadOnlyList<string> SentencesOf(int line) => _sentences[line];

    /// <summary>How visible one of the sentences of a line is.</summary>
    public float Sentence(int line, int sentence, double now) => Since(_starts[line][sentence], FadeSeconds, now);

    /// <summary>How visible the numbers of the band are. Not before the last line has been read, because they would give away what the lines are about to tell.</summary>
    public float Band(double now) => Since(_bandAt, FadeSeconds, now);

    /// <summary>How far the lines have made room for those, from 0 to 1. It begins a moment earlier and ends when they are there.</summary>
    public float Room(double now) => Since(_bandAt - RoomSeconds, RoomSeconds, now);

    /// <summary>How strong the signal in the amp is, from 0 to 1. It changes with the band.</summary>
    public float Signal(double now)
    {
        var (before, after) = (Page.Before?.Strength ?? Page.Scene.Band.Strength, Page.Scene.Band.Strength);
        return before + (after - before) * Since(_bandAt, SignalSeconds, now);
    }

    /// <summary>They count up from how many there were, fast at first, and arrive together with who waits next.</summary>
    public long Fans(double now)
    {
        var (before, after) = (Page.Before?.Fans ?? 0, Page.Scene.Band.Fans);
        var part = Since(_bandAt, FansSeconds, now);
        return part >= 1f ? after : before + (long)((after - before) * (1 - Math.Pow(1 - part, 3)));
    }

    public void GoOn(double now)
    {
        if (!IsAllThere(now)) _hurriedAt = Age(now);
        else if (_at == _pages.Count - 1) IsOver = true;
        else
        {
            _at++;
            Begin(now);
        }
    }

    /// <summary>Cuts a line into its sentences.</summary>
    public static IReadOnlyList<string> Cut(string line)
    {
        var sentences = new List<string>();
        var from = 0;
        for (var i = 1; i < line.Length; i++)
        {
            if (line[i] != ' ' || line[i - 1] is not ('.' or '!' or '?')) continue;
            sentences.Add(line[from..i]);
            from = i + 1;
        }

        sentences.Add(line[from..]);
        return sentences;
    }

    private void Begin(double now)
    {
        (_since, _hurriedAt) = (now, null);
        _sentences = Page.Scene.Lines.Select(Cut).ToList();
        _starts = new double[_sentences.Count][];
        var at = FirstLineAt;
        for (var i = 0; i < _starts.Length; i++)
        {
            _starts[i] = new double[_sentences[i].Count];
            for (var k = 0; k < _starts[i].Length; k++)
            {
                _starts[i][k] = at;
                at += SecondsPerSentence + _sentences[i][k].Length * SecondsPerLetter;
            }

            at += SecondsPerLine;
        }

        _bandAt = at + AfterLastLine;
    }

    /// <summary>How far something is that begins at a moment of the scene and takes this long, from 0 to 1.</summary>
    private float Since(double moment, double seconds, double now) => _hurriedAt is not null ? 1f : (float)Math.Clamp((Age(now) - moment) / seconds, 0, 1);
}
