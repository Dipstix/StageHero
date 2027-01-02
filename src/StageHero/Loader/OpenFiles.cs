namespace StageHero.Loader;

/// <summary>The sound files of a song that can be opened. Some copies of songs have an empty file, such as a crowd that is never heard, and that should not cost the whole song.</summary>
/// <param name="Files">Only recordings with at least one file that is good.</param>
/// <param name="Length">Of the longest one.</param>
/// <param name="LeftOut">The files that are no good, and why.</param>
internal sealed record OpenFiles(IReadOnlyDictionary<Recording, IReadOnlyList<string>> Files, uint Length, IReadOnlyList<(string File, string Why)> LeftOut)
{
    /// <param name="lengthOf">Opens a file and says how long it is, and throws if it cannot.</param>
    /// <exception cref="InvalidOperationException">None of them can be opened.</exception>
    public static OpenFiles Of(IReadOnlyDictionary<Recording, IReadOnlyList<string>> files, Func<string, uint> lengthOf)
    {
        var (good, leftOut, length) = (new Dictionary<Recording, IReadOnlyList<string>>(), new List<(string, string)>(), 0u);
        foreach (var (recording, parts) in files)
        {
            var open = new List<string>();
            foreach (var file in parts)
            {
                try
                {
                    length = Math.Max(length, lengthOf(file));
                    open.Add(file);
                }
                catch (InvalidOperationException error) { leftOut.Add((file, error.Message)); }
            }

            if (open.Count > 0) good[recording] = open;
        }

        return good.Count > 0 ? new(good, length, leftOut) : throw new InvalidOperationException(leftOut.Count == 0 ? "There is nothing to play." : $"None of its sound files can be opened. {leftOut[0].Item2}");
    }
}
