using System.Net;
using System.Text.Json;

namespace StageHero.Updates;

/// <summary>
/// Asks GitHub for the number of the newest release. The question has nothing in it about the player, their PC, their version or
/// their songs, and only the number is taken from the answer: no text, no link and no file. GitHub leaves out drafts and pre-releases.
/// </summary>
public static class GitHubRelease
{
    public const string Address = "https://api.github.com/repos/Dipstix/StageHero/releases/latest";
    public const int MostBytes = 256 * 1024;
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>What connects to GitHub: without cookies, and never on to another address.</summary>
    public static SocketsHttpHandler Connection() => new() { UseCookies = false, AllowAutoRedirect = false, ActivityHeadersPropagator = null };

    /// <summary>Throws if there is no good answer in time.</summary>
    /// <param name="connection">Is closed afterwards.</param>
    public static async Task<ReleaseVersion> Ask(HttpMessageHandler connection, TimeSpan patience, CancellationToken stop)
    {
        using var client = new HttpClient(connection) { Timeout = Timeout.InfiniteTimeSpan }; // its own does not count while the answer is read
        using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
        time.CancelAfter(patience);
        using var question = new HttpRequestMessage(HttpMethod.Get, Address);
        question.Headers.UserAgent.ParseAdd("StageHero"); // GitHub does not answer without a name
        using var answer = await client.SendAsync(question, HttpCompletionOption.ResponseHeadersRead, time.Token);
        if (answer.StatusCode != HttpStatusCode.OK) throw new InvalidDataException($"The answer was {(int)answer.StatusCode}.");
        await using var stream = await answer.Content.ReadAsStreamAsync(time.Token);
        return Read(await ReadSome(stream, time.Token));
    }

    private static async Task<ReadOnlyMemory<byte>> ReadSome(Stream stream, CancellationToken stop)
    {
        var bytes = new byte[MostBytes + 1];
        var count = 0;
        while (await stream.ReadAsync(bytes.AsMemory(count), stop) is > 0 and var more)
        {
            count += more;
            if (count > MostBytes) throw new InvalidDataException("The answer was too long.");
        }

        return bytes.AsMemory(0, count);
    }

    private static ReleaseVersion Read(ReadOnlyMemory<byte> answer)
    {
        using var json = JsonDocument.Parse(answer);
        if (json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("tag_name", out var tag) && tag.ValueKind == JsonValueKind.String
            && ReleaseVersion.Read(tag.GetString()) is { } version) return version;
        throw new InvalidDataException("The answer had no version number.");
    }
}
