using StageHero.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>The picture of one of our lanes, or of our notes, in the game. It is drawn on another thread while the song loads.</summary>
internal sealed class LanePicture
{
    /// <summary>How many brighter ones there are for a pulse that is made with pictures.</summary>
    private const int Steps = 4;

    private readonly string _id;
    private Task<PicturePixels>? _pixels;
    private Task<PicturePixels[]>? _lit;
    private Texture2D? _usual;
    private Texture2D[]? _brighter;

    public LanePicture(string id)
    {
        _id = id;
        _pixels = Start();
    }

    /// <summary>It is finished, or it could not be drawn.</summary>
    public bool IsDrawn => _pixels is null or { IsCompleted: true };

    /// <summary>The picture, or null if it is not finished yet. Throws if it could not be drawn.</summary>
    public Texture2D? Usual
    {
        get
        {
            if (_usual is not null || _pixels is not { IsCompleted: true } drawn) return _usual;
            _usual = Make(drawn.GetAwaiter().GetResult(), _id);
            _pixels = null; // the graphics card has it now, and it is 5 MB, or 22 for notes
            return _usual;
        }
    }

    /// <summary>Starts on the brighter ones. They need a lot of memory, so this is only for when they are needed.</summary>
    public void PrepareBrighter() => _lit ??= Brighter(_pixels ?? Start());

    private Task<PicturePixels> Start() => Task.Run(() => NoteArt.Ids.Contains(_id) ? NoteArt.Draw(_id) : LaneArt.Draw(_id));

    private static Task<PicturePixels[]> Brighter(Task<PicturePixels> drawing) => Task.Run(async () =>
    {
        var usual = await drawing;
        return Enumerable.Range(1, Steps).Select(step => LaneArt.Lit(usual, SignalPulse.At((double)step / Steps))).ToArray();
    });

    /// <summary>The picture in the light of a pulse, or as it always is if the brighter ones are not finished yet.</summary>
    /// <param name="level">From 0 to 1.</param>
    public Texture2D? At(double level)
    {
        if (_lit is { IsCompleted: true }) _brighter ??= _lit.GetAwaiter().GetResult().Select((pixels, i) => Make(pixels, $"{_id} +{i + 1}")).ToArray();
        var step = (int)Math.Round(level * Steps);
        return step == 0 || _brighter is null ? Usual : _brighter[step - 1];
    }

    public void Destroy()
    {
        foreach (var picture in (_brighter ?? Array.Empty<Texture2D>()).Append(_usual)) if (picture != null) Object.Destroy(picture);
        (_usual, _brighter) = (null, null);
    }

    private static Texture2D Make(PicturePixels pixels, string name)
    {
        var picture = Pictures.From(pixels, isColor: true);
        picture.name = name;
        picture.wrapMode = TextureWrapMode.Repeat;
        picture.anisoLevel = 8; // like the game's own: it is all seen from the side, and would be a blur further away
        return picture;
    }
}
