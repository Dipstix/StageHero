namespace StageHero.Looks;

/// <summary>The shapes of notes that our picture is made for, by the game's own names. All others keep the game's look.</summary>
public static class NoteShapes
{
    /// <summary>How many corners each shape has. If one has another number after a game update, our picture may not fit it any more.</summary>
    private static readonly Dictionary<string, int> Corners = new()
    {
        ["Green_Default"] = 1086, ["Green_HOPO"] = 1114, ["Green_Tap"] = 1086,
        ["Red_Default"] = 1090, ["Red_HOPO"] = 1114, ["Red_Tap"] = 1094,
        ["Yellow_Default"] = 1086, ["Yellow_HOPO"] = 1114, ["Yellow_Tap"] = 1086,
        ["Blue_Default"] = 1082, ["Blue_HOPO"] = 1114, ["Blue_Tap"] = 1086,
        ["Orange_Default"] = 1082, ["Orange_HOPO"] = 1114, ["Orange_Tap"] = 1086,
        ["Octane_Default"] = 1082, ["Octane_HOPO"] = 1114, ["Octane_Tap_Default"] = 1086, // for all frets while Stage Power is on
    };

    /// <summary>The bars for notes without a fret, and the number of their colour for our effects. The game shows no difference between a strum, one without a strum and a tap there.</summary>
    private static readonly Dictionary<string, int> Open = new()
    {
        ["Kick_Default"] = 6, ["Kick_SP"] = 7, // the second one fills Stage Power
        ["Kick_Octane"] = 5, // while Stage Power is on
    };

    private static readonly string[] Colors = { "Green", "Red", "Yellow", "Blue", "Orange", "Octane" }, Kinds = { "Default", "HOPO", "Tap" };

    /// <summary>All of them.</summary>
    public static IEnumerable<string> Names => Corners.Keys;

    /// <summary>How many shapes there are.</summary>
    public static int Count => Corners.Count;

    /// <summary>What the player has to do for a shape: the fret from 0 for green, with 5 for all of them in Stage Power, and 0 to strum, 1 without a strum or 2 to tap.</summary>
    public static (int Color, int Kind) MeaningOf(string name)
    {
        var words = name.Split('_');
        return (Array.IndexOf(Colors, words[0]), Array.IndexOf(Kinds, words[1]));
    }

    /// <summary>The number of the colour of an open note, or null for anything else.</summary>
    public static int? OpenColorOf(string name) => Open.TryGetValue(name, out var color) ? color : null;

    /// <summary>True for a note that ours is made for, and false for anything else. Throws if it is one that has changed.</summary>
    public static bool IsOurs(string name, int corners)
    {
        if (!Corners.TryGetValue(name, out var known)) return false;
        return corners == known ? true : throw new InvalidOperationException($"The note '{name}' has {corners} corners instead of {known}.");
    }
}
