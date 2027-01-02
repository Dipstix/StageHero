using StageHero.Careers;
using StageHero.Loader;
using StageHero.Songs;

// Checks a folder with songs against the careers, see README.md.
if (args.Length is 0 or > 2 || !Directory.Exists(args[0]))
{
    Console.Error.WriteLine("Usage: careers <folder with songs> [a part of the name of a career]");
    return 2;
}

Console.OutputEncoding = System.Text.Encoding.UTF8;
var songs = SongSearch.In(args[0], Console.WriteLine);
var careers = GhCareer.All.Where(career => args.Length < 2 || career.Name.Contains(args[1], StringComparison.OrdinalIgnoreCase)).ToList();
Console.WriteLine($"{songs.Count} songs in '{args[0]}'.");
var isGood = careers.Count > 0;
foreach (var career in careers)
{
    var copies = SongCopies.For(career, songs);
    var (version, longest) = (copies.Version, career.Versions[0]);
    isGood &= copies.Tiers is not null;
    Console.WriteLine();
    Console.WriteLine($"{career.Name}: {version.SongCount - copies.Missing.Count} of {version.SongCount} songs{(version == longest ? "" : $", in the version without {longest.SongCount - version.SongCount} more")}. {(copies.Tiers is null ? "NOT COMPLETE" : "Complete")}");
    foreach (var title in copies.NotThere) Console.WriteLine($"  missing: {title}");
    foreach (var copy in copies.BadCopies) Console.WriteLine($"  {(copies.Missing.Contains(copy.Title) ? "cannot be played" : "another copy is used")}: {copy.Title}, {copy}");
    foreach (var title in copies.ForLonger) Console.WriteLine($"  missing for the longer version: {title}");

    // What the game would play. None of this switches a career off.
    var at = 0;
    foreach (var (tier, i) in (copies.Tiers ?? Array.Empty<StageSongs>()).Select((tier, i) => (tier, i)))
    {
        Console.WriteLine($"  {i + 1}. {career.Tiers[i].Title}");
        foreach (var id in tier.All)
        {
            var (folder, chart) = copies.Songs[at++];
            var notes = new List<string>();
            if (!folder.Recordings.ContainsKey(Recording.Guitar)) notes.Add("the guitar has no recording of its own");
            if (songs.Count(song => IsSame(song, folder)) is > 1 and var count) notes.Add($"{count} copies");
            Console.WriteLine($"     {(id == tier.Encore ? "encore" : id == tier.Boss ? "boss  " : "song  ")} {folder.Title} ({folder.Artist}){(notes.Count == 0 ? "" : $": {string.Join(", ", notes)}")}");
        }
    }
}

return isGood ? 0 : 1;

static bool IsSame(AddedSong song, SongFolder folder) => song.Title.Equals(folder.Title, StringComparison.OrdinalIgnoreCase) && song.Artist.Equals(folder.Artist, StringComparison.OrdinalIgnoreCase);
