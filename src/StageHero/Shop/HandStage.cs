using StageHero.Characters;
using UnityEngine;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>
/// A fire burns on the hands of the player's character, so the window of the shop shows them from near: whoever plays for the player, with
/// their guitar. Without this, or until they are loaded, the window only has the highway.
/// </summary>
internal sealed class HandStage
{
    private readonly PreviewStage _stage = new(isForHand: true);
    private readonly Preview _preview;
    private HandFire? _hands;
    private (IntPtr Performer, string Effect)? _burning; // or could not

    public HandStage() => _preview = new Preview(_stage, Plugin.Logger.LogInfo, Plugin.Logger.LogError);

    /// <summary>What the camera sees, or null while there is nobody to see.</summary>
    public Texture? Picture => _preview.State == PreviewState.Shown && _hands is not null ? _stage.Picture : null;

    /// <summary>Call this every frame, after the highway.</summary>
    /// <param name="scene">What is in the window, or null while the shop is closed.</param>
    /// <param name="who">Who plays for the player, or null while the shop is closed.</param>
    /// <param name="mood">How the song on the highway goes. Both have the same one.</param>
    public void Update(LookScene? scene, Pick? who, StageMood mood, double now)
    {
        var effect = scene is null ? null : LookCatalogue.All.FirstOrDefault(look => look.Id == scene.Selected && look.Kind == LookKind.Fire)?.Effects[0];
        _preview.Update(effect is not null, who, now);
        if (effect is null || _stage.Performer is not { } performer || performer == null)
        {
            PutOut();
            return;
        }

        try
        {
            if (_burning != (performer.Pointer, effect))
            {
                PutOut();
                _burning = (performer.Pointer, effect);
                _hands = new HandFire(effect, performer);
            }

            _hands?.Show(mood.Fire, (float)mood.Clock);
        }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"The window of the shop only has the highway for this fire, because the hands do not burn there. {error}");
            var burning = _burning;
            PutOut();
            _burning = burning; // it is not tried again
        }
    }

    /// <summary>Takes everything away for good.</summary>
    public void Release()
    {
        PutOut();
        _preview.Release();
    }

    private void PutOut()
    {
        _hands?.Destroy();
        (_hands, _burning) = (null, null);
    }
}
