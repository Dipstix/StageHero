using StageHero.Careers;
using StageHero.Shop;
using StageHero.Songs;

namespace StageHero.Achievements;

/// <summary>All achievements, in the order of the page.</summary>
public static class AchievementList
{
    private const string Road = "The road", Crowd = "The crowd", Stars = "Stars", Bosses = "Bosses";

    private static readonly string Signal = Campaign.TheLastSignal.Key;
    private static readonly IReadOnlyList<string?> SignalBosses = Campaign.TheLastSignal.Stages.Select(stage => stage.Figure).ToList();

    /// <summary>Those that everybody can get, whatever songs they have.</summary>
    public static readonly IReadOnlyList<Achievement> ForAll = new Achievement[]
    {
        new("songs.1", Road, "Soundcheck", "Pass a career song.", 1, record => record.Songs),
        new("songs.15", Road, "The regulars", "Pass 15 different career songs.", 15, record => record.Songs),
        new("songs.40", Road, "The long drive", "Pass 40 different career songs.", 40, record => record.Songs),
        new("songs.80", Road, "Lives in the van", "Pass 80 different career songs.", 80, record => record.Songs),
        new("secret.1", Road, "B-side", "Pass a secret song.", 1, record => record.Of(SlotKind.Secret)),
        new("signal.any", Road, "Signal received", "Complete The Last Signal on any difficulty.", 1, record => record.Complete(Signal)),
        new("signal.hard", Road, "Loud and clear", "Complete The Last Signal on Hard or Expert.", 1, record => record.Complete(Signal, Level.Hard)),
        new("signal.expert", Road, "Heard in space", "Complete The Last Signal on Expert.", 1, record => record.Complete(Signal, Level.Expert)),
        new("signal.levels", Road, "Four times round", "Complete The Last Signal on all four difficulties.", 4, record => record.Complete(Signal)),
        new("signal.songs", Road, "Nobody left out", "Pass every song of The Last Signal on one difficulty, also the secret ones.", 1, record => record.HasEverySong(Signal) ? 1 : 0),

        new("five.1", Stars, "Autograph, please", "Get five stars in a career song.", 1, record => record.WithFiveStars()),
        new("five.25", Stars, "Out of ink", "Get five stars in 25 different career songs.", 25, record => record.WithFiveStars()),
        new("stars.100", Stars, "Stargazer", "Collect 100 stars. Your best of each song counts.", 100, record => record.Stars),
        new("stars.300", Stars, "Own galaxy", "Collect 300 stars. Your best of each song counts.", 300, record => record.Stars),
        new("stage.five", Stars, "Clean sweep", "Get five stars in every song of one stage, on one difficulty.", 1, record => record.HasCleanStage ? 1 : 0),
        new("nomiss", Stars, "Not one out of place", "Pass a career song without a miss or a strum too many.", 1, _ => 0, Feat.NoMiss),
        new("nomiss.expert", Stars, "Are you a robot?", "Do that on Expert.", 1, _ => 0, Feat.NoMissOnExpert),

        new("boss.1", Bosses, "One down", "Beat a boss.", 1, record => record.BossesBeaten),
        new("boss.signal", Bosses, "Seven new friends", "Beat all bosses of The Last Signal, on any difficulty.", SignalBosses.OfType<string>().Count(), record => record.Beaten(SignalBosses)),
        new("boss.five", Bosses, "Total knockout", "Get five stars against a boss.", 1, record => record.WithFiveStars(SlotKind.Boss)),
        new("boss.first", Bosses, "Who was that?", "Beat a boss the first time that you meet them.", 1, _ => 0, Feat.FirstTry),
        new("boss.fifth", Bosses, "Old rivals", "Beat a boss for the first time at your fifth meeting or later.", 1, _ => 0, Feat.OldRival),

        new("request.1", Crowd, "By popular demand", "Play a song that the crowd asked for.", 1, record => record.Requests),
        new("request.15", Crowd, "Human jukebox", "Play 15 songs that the crowd asked for.", 15, record => record.Requests),
        new("setlist", Crowd, "Your own show", "Play a setlist of three songs or more to its end.", 1, _ => 0, Feat.Setlist),
        new("shop.1", Crowd, "Retail therapy", "Buy something in the shop.", 1, record => record.Shop.Bought),
        new("tips.million", Crowd, "Mostly coins", $"Earn {Tips.Money(Million)} in tips.", Million, record => record.Shop.Earned),
        new("shop.all", Crowd, "Sold out", "Buy everything that the shop sells.", ShopCatalogue.ForSale, record => record.Shop.Bought),
    };

    /// <summary>What is counted in money, and is also shown like that.</summary>
    public static bool IsMoney(Achievement achievement) => achievement.Goal == Million;

    private const int Million = 10_000; // all money here is in hundreds of dollars
}
