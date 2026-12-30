using StageHero.Careers;

namespace StageHero.Play;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>Which song plays while a scene of the story is on: the one that the player goes on to, so that it can simply go on in the list.</summary>
public static class StoryMusic
{
    /// <param name="chosen">The song that starts after the scene, if the player has just chosen one.</param>
    /// <param name="opened">What the last song has opened, where the list will go after the scene.</param>
    /// <param name="selected">Where the list is now.</param>
    /// <returns>Null if there is nothing that the player may hear yet.</returns>
    public static Song? For(Career career, ScenePage page, Song? chosen, Slot? opened, Slot? selected)
    {
        if (chosen is not null) return chosen;
        if (page.Next is not { } stage) return career.Stages[0].Slots.FirstOrDefault(slot => !career.IsHidden(slot))?.Song; // at the end it is the one that it all began with
        var slots = new[] { opened, selected }.OfType<Slot>().Where(slot => slot.Stage == stage.Number).Concat(stage.Slots);
        return slots.FirstOrDefault(slot => !career.IsHidden(slot))?.Song;
    }
}
