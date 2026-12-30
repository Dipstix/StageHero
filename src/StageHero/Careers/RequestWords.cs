using StageHero.Shop;

namespace StageHero.Careers;

/// <summary>What the crowd says when it wants a song again, and what the page says about that.</summary>
public static class RequestWords
{
    /// <summary>At the song in the list.</summary>
    public const string Tag = "REQUEST";

    // The player's file has their numbers, so a new one goes at the end. In the game there is one line of 640 for each, with the stars.
    private static readonly string[] Wishes =
    {
        "Someone at the bar wants this one again.",
        "The back row was in the snack line for this.",
        "Table six wants this. Table five has left.",
        "The bus driver hums this one. Badly.",
        "It is a birthday. This was the wish.",
        "On a napkin: this song. And more napkins.",
        "A dog outside howls along to this one.",
        "This time the sound desk will plug you in.",
        "There is a sign in row two. It says this song.",
        "The bouncer wants this one. Nobody says no.",
        "Someone's cat is named after this song.",
        "Someone slept through this. They want it back.",
        "The cook asks for this. The soup can wait.",
        "A fan drove four hours for this one. Twice.",
        "Someone has yelled this title since noon.",
        "They will buy a shirt if you play this one.",
        "The cleaners stay late if you play this one.",
        "The front row learned all the words. Almost.",
        "A note from the roof: louder, and this one.",
        "Someone lost a shoe to this. One is left.",
        "The coat check wants it. The coats agree.",
        "Someone filmed this with a thumb on the lens.",
        "The ticket booth only ever hears the endings.",
        "A parrot asks for this. It only knows the chorus.",
        "Someone proposed to this song. It said maybe.",
        "The light desk has saved a colour for this.",
        "Next door asks for this. It may be a trap.",
        "Someone clapped too early. They want a retry.",
    };

    private static readonly string[] Numbers = { "no", "one", "two", "three", "four", "five" };

    public static int Count => Wishes.Length;

    /// <param name="line">Its number. One that this version of the mod does not have becomes another.</param>
    /// <param name="stars">What they ask for, or 0 for any pass.</param>
    /// <param name="best">The player's most stars until now.</param>
    public static string Wish(int line, int stars, int best)
    {
        var words = Wishes[(line % Count + Count) % Count];
        var number = Stars(stars);
        return stars == 0 ? $"{words} All of it, please." : $"{words} {char.ToUpperInvariant(number[0])}{number[1..]}{(stars == 5 && best >= 5 ? " again" : "")}.";
    }

    /// <summary>What the player has to do and what they get, below the list.</summary>
    public static string Goal(Request request) => request.Stars == 0
        ? $"The crowd pays {Pay} if you play this song to its end."
        : $"The crowd pays {Pay} if you pass this song with {Stars(request.Stars)}. Fall short, and {SettlesFor(request.Stars - 1)}.";

    /// <summary>The news after a request was played.</summary>
    /// <param name="next">What they want now.</param>
    public static string Thanks(Request? next, string stageWord) =>
        $"You played the request, and the crowd paid {Pay}!{(next is null ? "" : $" The next one is in {stageWord} {next.Slot.Stage}: {next.Slot.Song.Title}")}";

    /// <summary>The news after the song was passed with too few stars.</summary>
    /// <param name="wish">How many they had asked for.</param>
    public static string Missed(int wish) => $"Passed! The crowd had asked for {Stars(wish)}. Now {SettlesFor(wish - 1)}.";

    private static string Pay => Tips.Money(Tips.PerRequest);

    private static string SettlesFor(int stars) => stars == 0 ? "any pass will do" : $"they settle for {Stars(stars)}";

    private static string Stars(int stars) => $"{Numbers[stars]} {(stars == 1 ? "star" : "stars")}";
}
