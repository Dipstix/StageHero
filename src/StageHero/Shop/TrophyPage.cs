using StageHero.Audio;
using StageHero.Play;

namespace StageHero.Shop;

/// <summary>One of the small boxes at the bottom.</summary>
public readonly record struct TrophyBox(string Label, string Text);

/// <summary>
/// What comes on the page after the first win over a boss: the page goes dark, one light, their guitar in it, its name, a joke, and what
/// else it brought. If there is more than one boss to tell about, such as after an update, there is one page for all of them.
/// </summary>
public sealed class TrophyPage : PageRun
{
    public const int Light = 0, Name = 1, Joke = 2, FirstBox = 3;

    private const double LightAt = 0.5, NameAt = 1.7, JokeAt = 2.6, BoxesAt = 3.7, BoxSeconds = 0.65, ManySeconds = 0.18, ButtonsAfter = 0.6;

    private TrophyPage(string label, string title, string joke, IReadOnlyList<TrophyBox> boxes, ShopItem best, bool isOne, double now) : base(Steps(boxes, isOne), now) =>
        (Label, Title, Line, Boxes, Best, IsOne) = (label, title, joke, boxes, best, isOne);

    /// <summary>Above the big words.</summary>
    public string Label { get; }

    public string Title { get; }

    public string Line { get; }

    public IReadOnlyList<TrophyBox> Boxes { get; }

    /// <summary>What is in the light, and what green puts on if it is the only one.</summary>
    public ShopItem Best { get; }

    /// <summary>It is about one boss, so green can put their trophy on.</summary>
    public bool IsOne { get; }

    /// <summary>What the last step is, after which green does that.</summary>
    public int Buttons => FirstBox + Boxes.Count;

    public string Green => !IsOne ? "Go on" : Best.Kind == ShopCatalogue.Guitar ? "Play it tonight" : "Put it on";

    /// <param name="canPlay">The player can now play as a boss that they have beaten.</param>
    public static TrophyPage For(NewTrophies news, bool canPlay, double now)
    {
        var last = news.All[^1];
        if (news.All.Count > 1)
            return new($"From {news.All.Count} bosses", $"{news.All.Sum(trophy => trophy.Items.Count)} trophies", TrophyLines.Later, news.All.Select(trophy => new TrophyBox(trophy.BossName, string.Join(", ", trophy.Items.OrderBy(item => item != trophy.Best).Select(item => item.Name)))).ToList(), last.Best, isOne: false, now);

        var boxes = last.Items.Where(item => item != last.Best).Select(item => new TrophyBox("Also yours: a lane", item.Name)).ToList();
        if (canPlay) boxes.Add(new TrophyBox("New character", $"Play as {last.BossName}"));
        if (news.Dollars > 0) boxes.Add(new TrophyBox("In the tip jar", $"+{Tips.Money(news.Dollars)}"));
        return new($"{last.BossName} left you", last.Best.Name, TrophyLines.About(last), boxes, last.Best, isOne: true, now);
    }

    private static IReadOnlyList<PageStep> Steps(IReadOnlyList<TrophyBox> boxes, bool isOne)
    {
        var each = isOne ? BoxSeconds : ManySeconds;
        var steps = new List<PageStep> { new(LightAt, MomentEffect.Light), new(NameAt, MomentEffect.Trophy), new(JokeAt) };
        steps.AddRange(boxes.Select((box, i) => new PageStep(BoxesAt + i * each, box.Text.StartsWith("+$") ? MomentEffect.Coins : MomentEffect.Row)));
        steps.Add(new PageStep(BoxesAt + Math.Max(0, boxes.Count - 1) * each + ButtonsAfter));
        return steps;
    }
}
