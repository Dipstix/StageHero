namespace StageHero.Careers;

/// <summary>What the campaign page says about the career.</summary>
public static class CareerWords
{
    /// <summary>How a stage is going, next to its title.</summary>
    /// <param name="brief">Leaves out names, for where there is little room.</param>
    public static string Status(Career career, Stage stage, bool brief = false)
    {
        if (!career.IsOpen(stage)) return "Locked";

        var boss = brief ? "Boss" : stage.BossName;
        if (career.IsCleared(stage))
        {
            var how = HowCleared(career, stage);
            return how == "Cleared" ? how : $"{boss} {how.ToLowerInvariant()}";
        }

        if (career.SongsToGo(stage) > 0) return career.HasNoEnd(stage) || brief ? $"{career.ToGo(stage)} to go" : $"{career.ToGo(stage)} until the {(stage.BossName is null ? "encore" : "boss")}";
        return career.NextBoss(stage) is null ? "Encore!" : $"{boss} is waiting";
    }

    /// <summary>In one word, how a stage came to be cleared.</summary>
    public static string HowCleared(Career career, Stage stage) =>
        stage.BossName is null || career.HasNoEnd(stage) ? "Cleared" : career.IsSkipped(stage) ? "Skipped" : "Beaten";

    /// <summary>Who waits at the end of a stage. A boss who can be played now speaks for themselves, also about how the last time went.</summary>
    public static string About(Career career, Stage stage)
    {
        if (stage.BossName is not null && career.HasNoEnd(stage)) return "The boss's song is missing. So is the boss.";
        if (stage.BossName is not null && career.EncoreIsWaiting(stage)) return $"You {(career.IsSkipped(stage) ? "skipped" : "beat")} {stage.BossName}.";
        if (career.IsCleared(stage)) return stage.Story.AboutBeaten ?? stage.Story.About;

        var bossIsWaiting = career.IsOpen(stage) && career.SongsToGo(stage) == 0;
        var words = career.TimesMet(stage) > 0 && !career.HasBeatenBoss(stage) ? stage.Story.Lines?.Wins ?? stage.Story.Taunt : stage.Story.Taunt;
        return bossIsWaiting && words is not null ? BossLines.Quote(words) : stage.Story.About;
    }

    /// <summary>What waits at the end of a stage: the line above its name, the name, what kind of thing it is, and what to do.</summary>
    public static (string Label, string Name, string Kind, string Rule) Ending(Career career, Stage stage)
    {
        var where = $"{career.Campaign.Word} {stage.Number}";
        var next = NextStep(career, stage);
        if (career.HasNoEnd(stage) && !career.HasEncore(stage)) return (where, stage.Title, "The songs", next);
        if (stage.BossName is not { } boss || career.HasNoEnd(stage) || career.EncoreIsWaiting(stage)) return ($"End of {where}", "The encore", "One more song", next);

        var kind = stage.Story.Gimmick?.Name ?? (stage.Story.Rival is null ? "Boss song" : "Guitar battle");
        return ($"Boss of {where}", boss, kind, stage.Story.Gimmick?.Rule ?? next);
    }

    /// <summary>What to do about the end of a stage that has no trick to explain.</summary>
    public static string NextStep(Career career, Stage stage)
    {
        if (career.IsCleared(stage))
        {
            return career.EncoreIsWaiting(stage) ? "The crowd is calling you back!"
                : career.HasNoEnd(stage) && !career.HasEncore(stage) ? "Play any song again for more stars."
                : stage.BossName is null ? "Encore played. Some of them are still clapping."
                : career.IsSkipped(stage) ? $"You skipped {stage.BossName}. Come back any time!"
                : "A fuller rock meter at the end gives more stars.";
        }

        if (career.HasNoEnd(stage)) return $"Pass {Songs(career.SongsNeeded(stage))} to {WhatOpens(career, stage)}.";
        if (career.SongsToGo(stage) > 0) return $"Pass {Songs(career.SongsNeeded(stage))} {(stage.BossName is null ? "and the crowd calls you back" : "to get your shot at the boss")}.";
        return career.NextBoss(stage) is null ? "The crowd is calling you back!" : "Stage Power phrases give attacks. Tilt to send them!";
    }

    private static string Songs(int count) => count == 1 ? "1 song" : $"{count} songs";

    /// <summary>What the end of this stage leads to, with its encore if that is extra.</summary>
    private static string WhatOpens(Career career, Stage stage) => $"{career.WhatOpens(stage)}{(career.HasEncore(stage) && stage.Number < career.Stages.Count ? " and the encore" : "")}";

    /// <summary>What to go for, in one line below the list.</summary>
    public static string Goal(Career career, Slot? slot)
    {
        if (slot is null) return "";
        var stage = career.Stages[slot.Stage - 1];
        if (career.IsCleared(stage)) return GoalAfterwards(career, stage, slot);

        return slot.Kind switch
        {
            SlotKind.Encore when career.EncoreIsWaiting(stage) => $"Pass the encore to {career.WhatOpens(stage)}.",
            SlotKind.Boss => GoalAtBoss(career, stage),
            _ => GoalBefore(career, stage),
        };
    }

    /// <summary>The boss opens once enough songs are passed.</summary>
    private static string GoalBefore(Career career, Stage stage)
    {
        var word = career.Campaign.Word;
        var boss = career.NextBoss(stage);
        if (career.SongsToGo(stage) == 0) return boss is null ? $"The crowd wants an encore. It is at the end of this {word}." : $"{boss} is waiting for you at the end of this {word}.";

        var goal = career.HasNoEnd(stage) ? WhatOpens(career, stage) : boss is null ? "open the encore" : $"face {boss}";
        if (career.SongsToGo(stage) < career.SongsNeeded(stage)) return $"Pass {career.ToGo(stage)} in this {word} to {goal}.";
        var songs = stage.Slots.Count(slot => slot.Kind == SlotKind.Song);
        if (songs == 1) return $"Pass this song to {goal}.";
        return career.SongsNeeded(stage) == songs ? $"Pass all {songs} songs to {goal}." : $"Pass any {career.SongsNeeded(stage)} of these {songs} songs to {goal}.";
    }

    private static string GoalAtBoss(Career career, Stage stage)
    {
        var win = stage.Story.Rival is null ? $"Pass this song to beat {stage.BossName}" : $"Knock out {stage.BossName} before time runs out";
        return career.HasEncore(stage) ? $"{win}. That opens {career.Campaign.Word} {stage.Number + 1} and the encore."
            : stage.Number == career.Stages.Count ? $"{win}."
            : $"{win} and {career.WhatOpens(stage)}.";
    }

    private static string GoalAfterwards(Career career, Stage stage, Slot slot)
    {
        var word = career.Campaign.Word;
        var left = stage.Slots.Count - career.Passed(stage);
        if (left == 0) return $"Every song in this {word} is passed. Play any of them again for more stars.";
        if (slot.Kind == SlotKind.Secret && career.Stars(slot.Song) is null) return $"The secret song is open. Pass it to complete this {word}.";

        if (career.IsSkipped(slot)) return $"You skipped {stage.BossName}, but can still win this battle.";

        if (career.EncoreIsWaiting(stage)) return $"The crowd wants an encore{(slot.Kind == SlotKind.Encore ? "" : $". It is at the end of this {word}")}. {career.Campaign.StageWord} {stage.Number + 1} is open too.";

        var done = career.HasEncore(stage) ? "The encore is done. " : career.HasNoEnd(stage) ? "" : $"{stage.BossName} is beaten. ";
        return $"{done}Pass {left} more {(left == 1 ? "song" : "songs")} to complete this {word}.";
    }
}
