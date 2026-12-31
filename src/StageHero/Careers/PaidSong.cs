namespace StageHero.Careers;

/// <summary>A song that the player has passed on one difficulty, with everything that its tips depend on.</summary>
/// <param name="Stage">Counted from 1.</param>
public sealed record PaidSong(string Id, int Stars, int Stage, SlotKind Kind)
{
    /// <param name="stages">The songs of each stage, as they are saved. One that is in none of them counts for the first.</param>
    public static PaidSong In(IReadOnlyList<StageSongs> stages, string id, int stars)
    {
        for (var i = 0; i < stages.Count; i++)
        {
            var songs = stages[i];
            if (songs.Has(id)) return new(id, stars, i + 1, id == songs.Boss ? SlotKind.Boss : id == songs.Encore ? SlotKind.Encore : songs.Secrets.Contains(id) ? SlotKind.Secret : SlotKind.Song);
        }

        return new(id, stars, 1, SlotKind.Song);
    }
}
