using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Loader;

/// <summary>Counts songs for <see cref="ImportPage"/>, in the same way in which the game gets them when it starts.</summary>
public static class SongCounter
{
    public static SongsFound Look(IReadOnlyList<string> folders, CancellationToken leave)
    {
        var songs = folders.Select(folder => Directory.Exists(folder) ? SongSearch.In(folder, _ => { }, leave) : null).ToList();
        var all = songs.OfType<IReadOnlyList<AddedSong>>().SelectMany(each => each).DistinctBy(song => song.Id, StringComparer.OrdinalIgnoreCase).ToList();
        var careers = GhCareer.All.Select(career => SongCopies.For(career, all, leave).ForNote(career.Name)).Select(career => new CareerCount(career.Name, career.Good, career.Count)).ToList();
        return new(folders.Zip(songs, (folder, found) => new SongPlace(folder, found?.Count ?? 0, found is null ? 0 : ForCareers(found))).ToList(), careers);
    }

    public static IReadOnlyList<SongPlace> Search(Action<int> found, CancellationToken stop, CancellationToken leave)
    {
        var places = PlaceSearch.PlacesOf(PlaceSearch.SongsIn(PlaceSearch.Drives, found, stop), leave: leave);
        return places.Select(folder =>
        {
            var songs = SongSearch.In(folder, _ => { }, leave);
            return new SongPlace(folder, songs.Count, ForCareers(songs));
        }).Where(place => place.ForCareers > 0).OrderByDescending(place => place.ForCareers).ToList();
    }

    private static int ForCareers(IReadOnlyList<AddedSong> songs) => GhCareer.All.Select(career => career.In(songs)).Sum(career => career.Version.SongCount - career.Missing.Count);
}
