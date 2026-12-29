using System.Globalization;
using System.Net;
using System.Text;

namespace StageHero.Songs;

/// <summary>Writes the song list as a web page, so the career order can be checked by eye on any PC.</summary>
public static class SongListPage
{
    private const string Style = @"
:root { color-scheme: light dark }
body { font: 16px/1.5 system-ui, sans-serif; max-width: 62rem; margin: 2rem auto; padding: 0 1rem }
table { border-collapse: collapse; width: 100% }
th, td { padding: .3rem .6rem; text-align: right; border-bottom: 1px solid #8886; font-variant-numeric: tabular-nums }
th:nth-child(2), td:nth-child(2), th:nth-child(3), td:nth-child(3) { text-align: left }
th { position: sticky; top: 0; background: Canvas }
td.sorted { font-weight: bold; background: #8883 }
@media (max-width: 45rem) { th, td { padding: .3rem .25rem } th:nth-child(4), td:nth-child(4) { display: none } }
";

    /// <param name="songs">The songs, in any order.</param>
    /// <param name="sortedBy">The difficulty to sort by. Songs that cannot be played at it are left out.</param>
    /// <param name="origin">When and by what the list was made, so an old page is not mistaken for a new one.</param>
    public static string Format(IEnumerable<Song> songs, Level sortedBy, string origin)
    {
        var ordered = SongOrder.EasiestFirst(songs, sortedBy);
        var levels = Enum.GetValues<Level>();
        var html = new StringBuilder();
        html.Append(CultureInfo.InvariantCulture, $@"<!DOCTYPE html>
<html lang=""en"">
<head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width""><title>Stage Hero songs on {sortedBy}</title><style>{Style}</style></head>
<body>
<h1>Songs from easiest to hardest on {sortedBy}</h1>
<p>Sorted by the <b>{sortedBy}</b> column. The ratings are the game's own, and a higher number is harder. To compare them with the game's song library, use the column for the same difficulty. The main number there should be the Expert rating.</p>
<p>{ordered.Count} songs. {Text(origin)} The mod replaces this page every time the game starts.</p>
<table>
<thead><tr><th>#</th><th>Song</th><th>Artist</th><th>Length</th>{string.Concat(levels.Select(level => $"<th>{level}</th>"))}</tr></thead>
<tbody>
");
        for (var i = 0; i < ordered.Count; i++)
        {
            var song = ordered[i];
            var length = TimeSpan.FromSeconds(song.Seconds);
            html.Append(CultureInfo.InvariantCulture, $"<tr><td>{i + 1}</td><td>{Text(song.Title)}</td><td>{Text(song.Artist)}</td><td>{(int)length.TotalMinutes}:{length.Seconds:00}</td>");
            foreach (var level in levels) html.Append(CultureInfo.InvariantCulture, $"<td{(level == sortedBy ? " class=\"sorted\"" : "")}>{song.Rating(level):0.00}</td>");
            html.Append("</tr>\n");
        }

        return html.Append("</tbody>\n</table>\n</body>\n</html>\n").ToString();
    }

    private static string Text(string text) => WebUtility.HtmlEncode(text);
}
