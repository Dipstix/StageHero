using System.Text;

namespace StageHero.Setlists;

/// <summary>Moving through a list with the strum bar.</summary>
internal static class Steps
{
    /// <summary>A fresh strum goes round from one end to the other. Holding the strum bar stops at the end.</summary>
    public static int Move(int place, int step, int count, bool isPress)
    {
        var target = place + step;
        if (target >= 0 && target < count) return target;
        return isPress ? (target + count) % count : place;
    }

    /// <summary>The first place with the same group as this one, such as the same first letter.</summary>
    public static int StartOfGroup(int place, Func<int, string> groupOf)
    {
        if (place < 0) return 0;
        while (place > 0 && groupOf(place - 1) == groupOf(place)) place--;
        return place;
    }

    /// <summary>The first place with the next group, or the end of the list.</summary>
    public static int StartOfNextGroup(int place, int count, Func<int, string> groupOf)
    {
        var group = groupOf(place);
        while (place < count - 1 && groupOf(place) == group) place++;
        return place;
    }

    /// <summary>The first letter without its accents, or "#" if it is something else.</summary>
    public static string Letter(string text)
    {
        var first = text.FirstOrDefault();
        return char.IsLetter(first) ? char.ToUpperInvariant(first.ToString().Normalize(NormalizationForm.FormKD)[0]).ToString() : "#";
    }
}
