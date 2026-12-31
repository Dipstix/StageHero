using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common.Song;
using RebirthCommon.Parsing;
using RebirthCommon.Parsing.Guitar;
using RebirthCommon.Song;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Loader;

/// <summary>Makes what the game's own song list has for each song: what is known about it, how hard it is, and its picture.</summary>
/// <remarks>
/// The game was only ever run with its own songs, and its menus rely on what those have in common. Some read the first of a
/// list without looking whether there is one, and others only check for null. So every list gets at least as many items as
/// the shortest one in the game, and is null only where the game does that too.
/// </remarks>
internal sealed class GameSong
{
    private readonly Dictionary<string, int> _shortest = new();
    private readonly HashSet<string> _canBeNull = new();
    private readonly List<string[]> _genres = new();
    private readonly bool _isEnabled;
    private readonly double _lengthPerSecond = 1000, _previewPerSecond = 1000;
    private readonly bool _allHaveCover, _allHaveVoice;
    private readonly VocalGender _voice;

    /// <summary>Learns from the game's own songs.</summary>
    public GameSong(Il2CppSystem.Collections.Generic.List<SongEntry> songs)
    {
        if (songs.Count == 0) throw new InvalidDataException("The game has no songs of its own yet.");
        (_allHaveCover, _allHaveVoice) = (true, true);
        for (var i = 0; i < songs.Count; i++)
        {
            var (about, chart, credits) = (songs[i].Song, songs[i].Chart, songs[i].Credits);
            if (i == 0)
            {
                _isEnabled = songs[i].IsEnabled;
                if (about.SongLengthSeconds > 1) _lengthPerSecond = about.SongLength / (double)about.SongLengthSeconds;
            }

            if (chart.PreviewStartSeconds > 0.5) _previewPerSecond = chart.PreviewStart / (double)chart.PreviewStartSeconds;
            if (about.Genre is { Length: > 0 } genre) _genres.Add(genre.ToArray());
            _allHaveCover &= about.Cover is { HasValue: true };
            if (about.VocalGender is { HasValue: true } voice) _voice = voice.Value;
            else _allHaveVoice = false;

            Learn("Artist", about.Artist);
            Learn("SubGenre", about.SubGenre);
            Learn("BPM", about.BPM);
            Learn("CoverArtist", about.CoverArtist);
            Learn("OriginalArtist", about.OriginalArtist);
            Learn("AlbumOrganizer", about.AlbumOrganizer);
            Learn("Author", chart.Author);
            Learn("LoadingPhrase", chart.LoadingPhrase);
            Learn("ChartHash", chart.ChartHash);
            Learn("AudioHash", chart.AudioHash);
            if (credits is null) continue;
            foreach (var (name, list) in CreditLists(credits)) Learn(name, list);
        }
    }

    public SongEntry Create(SongFolder song, SongChart chart)
    {
        var length = (song.Ini.Number("song_length") is > 0 and var known ? known : chart.End / 1000) / 1000.0;

        var about = SongInfo.DEFAULT;
        about.Name = Name(song.Title);
        about.Artist = Names("Artist", song.Artist);
        about.Album = Name(song.Ini.Text("album"));
        about.Genre = new Il2CppStringArray(Genre(song.Ini.Text("genre")));
        about.SubGenre = Texts("SubGenre", song.Ini.Text("genre"));
        about.Year = song.Year;
        about._yearAsString = song.Year > 0 ? song.Year.ToString() : null; // sorting by year fails on an empty text
        about.SongLength = (long)(length * _lengthPerSecond);
        about.BPM = new Il2CppStructArray<float>(Enumerable.Repeat((float)Math.Round(60_000_000.0 / chart.Tempos[0].PerQuarter), Math.Max(1, _shortest["BPM"])).ToArray());
        about.CoverArtist = Names("CoverArtist", song.Artist);
        about.OriginalArtist = Names("OriginalArtist", song.Artist);
        about.AlbumOrganizer = Texts("AlbumOrganizer", song.Ini.Text("album"));
        about.Source = SourceManifest.Base;
        if (_allHaveCover) about.Cover = GameMemory.Optional(false);
        if (_allHaveVoice) about.VocalGender = GameMemory.Optional(_voice);

        var aboutChart = ChartInfo.DEFAULT;
        aboutChart.Author = Texts("Author", song.Ini.Text("charter"), "Unknown");
        aboutChart.PreviewStart = (uint)(song.PreviewStart(length) * _previewPerSecond);
        aboutChart.LoadingPhrase = Texts("LoadingPhrase", song.LoadingPhrase);
        aboutChart.FileSize = song.Notes.Length;
        aboutChart.ChartHash = Bytes("ChartHash", song.NotesHash);
        aboutChart.AudioHash = Bytes("AudioHash", song.NotesHash);

        var entry = new SongEntry(song.Id, about, aboutChart, HowHard(chart), SettingsInfo.DEFAULT, Credits());
        entry._IsEnabled_k__BackingField = _isEnabled;
        return entry;
    }

    /// <summary>The game's own rating of each guitar part.</summary>
    private static DifficultyInfo HowHard(SongChart song)
    {
        var ratings = DifficultyInfo.DEFAULT;
        var chart = GameChart.Build(song, withBand: false);
        try
        {
            if (song.Lead is not null)
            {
                ratings.LeadGuitar = Rate(chart.FiveFretGuitar, out var hardest);
                ratings.Band = hardest;
            }

            if (song.Second is not null) ratings.RhythmGuitar = Rate(chart.FiveFretRhythm, out _);
        }
        finally { chart.Dispose(); }

        return ratings;

        static RadarGroup<GuitarIntensityRadar> Rate(FiveFretTrack track, out float hardest)
        {
            var expert = GuitarIntensityRadar.Process(track.Expert);
            hardest = expert.Rating;
            return new RadarGroup<GuitarIntensityRadar>
            {
                Expert = GameMemory.Optional(expert),
                Hard = GameMemory.Optional(GuitarIntensityRadar.Process(track.Hard)),
                Medium = GameMemory.Optional(GuitarIntensityRadar.Process(track.Medium)),
                Easy = GameMemory.Optional(GuitarIntensityRadar.Process(track.Easy)),
            };
        }
    }

    public static SongNode CreateNode(string id)
    {
        var node = new SongNode(IL2CPP.il2cpp_object_new(GameMemory.ClassOf<SongNode>())) { _Id_k__BackingField = id };
        Il2CppSystem.GC.SuppressFinalize(node); // it has nothing of the game's to clean up
        return node;
    }

    private void Learn(string name, Il2CppArrayBase? list)
    {
        if (list is null) _canBeNull.Add(name);
        var length = list?.Length ?? 0;
        _shortest[name] = Math.Min(length, _shortest.GetValueOrDefault(name, int.MaxValue));
    }

    private static IEnumerable<(string, Il2CppStringArray?)> CreditLists(CreditsInfo credits) => new (string, Il2CppStringArray?)[]
    {
        ("AlbumCoverArtist", credits.AlbumCoverArtist), ("Arranger", credits.Arranger), ("Composer", credits.Composer), ("CourtesyOf", credits.CourtesyOf),
        ("Engineer", credits.Engineer), ("Masterer", credits.Masterer), ("Mixer", credits.Mixer), ("Performer", credits.Performer), ("Producer", credits.Producer),
        ("Publisher", credits.Publisher), ("Writer", credits.Writer), ("Licenses", credits.Licenses), ("Links", credits.Links),
    };

    private CreditsInfo Credits() => new()
    {
        AlbumCoverArtist = Texts("AlbumCoverArtist"), Arranger = Texts("Arranger"), Composer = Texts("Composer"), CourtesyOf = Texts("CourtesyOf"),
        Engineer = Texts("Engineer"), Masterer = Texts("Masterer"), Mixer = Texts("Mixer"), Performer = Texts("Performer"), Producer = Texts("Producer"),
        Publisher = Texts("Publisher"), Writer = Texts("Writer"), Licenses = Texts("Licenses"), Links = Texts("Links"),
    };

    /// <summary>The game can only sort by the genres of its own songs, so this takes the nearest of those.</summary>
    private string[] Genre(string wanted) =>
        _genres.FirstOrDefault(genre => Is(genre[^1], wanted)) ?? _genres.FirstOrDefault(genre => genre.Any(name => Is(name, wanted)))
        ?? _genres.FirstOrDefault(genre => wanted.Length > 2 && genre.Any(name => name.Contains(wanted, StringComparison.OrdinalIgnoreCase)))
        ?? _genres.GroupBy(genre => string.Join('|', genre)).OrderByDescending(group => group.Count()).First().First();

    private static bool Is(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private List<string>? Filled(string name, string text, string filler)
    {
        var list = new List<string>();
        if (text.Length > 0) list.Add(text);
        while (list.Count < _shortest.GetValueOrDefault(name)) list.Add(filler);
        return list.Count == 0 && _canBeNull.Contains(name) ? null : list;
    }

    private Il2CppStringArray? Texts(string name, string text = "", string filler = "") => Filled(name, text, filler) is { } list ? new Il2CppStringArray(list.ToArray()) : null;

    private Il2CppReferenceArray<StringGroup>? Names(string name, string text) => Filled(name, text, text) is { } list
        ? new(GameMemory.NewArray(GameMemory.ClassOf<StringGroup>(), list.Select(item => (Il2CppObjectBase)Name(item)).ToList())) : null;

    private Il2CppStructArray<byte> Bytes(string name, byte[] data)
    {
        if (data.Length < _shortest.GetValueOrDefault(name)) Array.Resize(ref data, _shortest[name]);
        return new(data);
    }

    /// <summary>The game sorts by the first letter, so there has to be one.</summary>
    private static StringGroup Name(string text)
    {
        var name = new StringGroup(text);
        var key = text.Length > 0 ? text.ToLowerInvariant() : "#";
        if (string.IsNullOrEmpty(name.SortStr)) name._SortStr_k__BackingField = key;
        if (string.IsNullOrEmpty(name.SearchStr)) name._SearchStr_k__BackingField = key;
        return name;
    }
}
