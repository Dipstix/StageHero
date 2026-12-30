namespace StageHero.Careers;

/// <summary>
/// The lines of the bosses of Guitar Hero III. They are characters of our own, and nothing here is or sounds like something that a
/// real person says. They send no notes, because their career has no story of ours, and three or four songs open the boss.
/// </summary>
public static class GhVoices
{
    public static readonly BossLines Protello = new(
        Wins: "That was your show. Now, the weather.",
        Loses: "Please hold. My pride is restarting.",
        new[] { "This is a repeat. I like how it ends.", "I found the bug. It was you.", "Updated overnight. The solo is now ruder." });

    public static readonly BossLines Chopula = new(
        Wins: "Come back in a hundred years. I'm free then.",
        Loses: "I slept badly. The whole of the 1400s.",
        new[] { "You again. It has been, what, a century?", "How do I look? No mirror will tell me.", "I got up early for this. It is midnight." });

    public static readonly BossLines Fyre = new(
        Wins: "I only take fifteen percent. Of everything.",
        Loses: "I have a copy.",
        new[] { "New contract. The small print got smaller.", "My office is always open. And always warm.", "Sign here, here and here. Then lose." });
}
