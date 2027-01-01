using StageHero.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>
/// The small pictures in the list of the shop, one for each thing. They are made from the real effects, one in a frame, when the player comes
/// to that kind, and go when the shop closes. What has none has an icon.
/// </summary>
internal sealed class LookStills
{
    /// <summary>How big one is on the page.</summary>
    public const int Width = 120, Height = 68;

    /// <summary>The same on a tall row, for a kind with only a few things.</summary>
    public const int TallWidth = 272, TallHeight = 154;

    private const int Fine = 2; // for a screen that is twice as fine
    private const int Finer = 6; // they are drawn even larger, for smooth edges

    private readonly LookStage _looks;
    private readonly GuitarStage _guitars;
    private readonly Dictionary<string, RenderTexture?> _made = new();
    private RenderTexture? _large;
    private Material? _brighter;

    /// <inheritdoc cref="LookStage(bool, bool?, bool)"/>
    public LookStills(bool pulses, bool? isSimple) => (_looks, _guitars) = (new LookStage(pulses, isSimple, isForStills: true), new GuitarStage(pulses, isSimple, isForStills: true));

    /// <summary>How many there are, so that the page knows when there is another one.</summary>
    public int Count => _made.Count;

    public Texture? Of(string id) => _made.GetValueOrDefault(id);

    /// <summary>Call this every frame, before the window is drawn: it tells the effects about a song of its own.</summary>
    /// <param name="page">Null while the shop is closed.</param>
    public void Update(ShopPage? page)
    {
        if (page is null)
        {
            if (_large != null) Release();
            return;
        }

        if (page.Lines.FirstOrDefault(item => !item.IsRandom && !_made.ContainsKey(item.Id)) is not { } next) return;
        if (_large == null) _large = New(Finer, 24);
        bool? isDone = next.Kind == ShopCatalogue.Guitar ? _guitars.Shoot(next.Boss!, _large)
            : LookCatalogue.All.FirstOrDefault(look => look.Id == next.Id) is { } look && _looks.Shoot(LookScene.For(look, Worn.Nothing), _large);
        if (isDone is null) return;
        var still = _made[next.Id] = isDone.Value ? New(ShopView.IsTall(page) ? 2 * Fine : Fine, 0) : null;
        if (still == null) return;
        if (_brighter == null) _brighter = Effects.Make("Shop/Brighter");
        if (_brighter != null && next.Kind == ShopCatalogue.IdOf(LookKind.Lane)) Graphics.Blit(_large, still, _brighter);
        else Graphics.Blit(_large, still);
    }

    public void Release()
    {
        _looks.Release();
        _guitars.Release();
        foreach (var still in _made.Values.Append(_large)) if (still != null) Object.Destroy(still);
        if (_brighter != null) Object.Destroy(_brighter);
        _made.Clear();
        (_large, _brighter) = (null, null);
    }

    private static RenderTexture New(int fine, int depth) => new(fine * Width, fine * Height, depth, RenderTextureFormat.ARGB32) { name = "Stage Hero shop still", hideFlags = HideFlags.HideAndDontSave };
}
