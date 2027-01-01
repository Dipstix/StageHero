using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common.Visuals.Highway;
using UnityEngine;

namespace StageHero.Looks;

/// <summary>All our effects on the highway of the player, and what they know about the song.</summary>
internal sealed class StageShow
{
    private static readonly int Scroll = Id("Scroll"), Clock = Id("Clock"), Pulse = Id("Pulse"), Pulses = Id("Pulses"), Streak = Id("Streak");
    private static readonly int Power = Id("Power"), Since = Id("Since"), Calm = Id("Calm"), Simple = Id("Simple"), Hits = Id("Hits"), HitScrolls = Id("HitScrolls"), Hole = Id("Hole"), Heat = Id("Heat"), Fingers = Id("Fingers"), Dark = Id("Dark");

    private readonly StageMood _mood;
    private readonly List<EffectThing> _things = new();
    private readonly Il2CppStructArray<Vector4> _hits = new(EffectShape.Hits), _hitScrolls = new(EffectShape.Hits), _fingers = new(5); // the same for all frames

    private bool _hasHole; // no light of Stage Power may lie on the black hole of that lane

    private readonly List<FarThing> _far = new();
    private readonly List<Renderer> _hidden = new();

    public StageShow(StageMood mood) => _mood = mood;

    /// <summary>How much darker the player wants the lanes, from 0 to 1. The shop shows them as they are.</summary>
    public float Darkness { get; init; }

    /// <summary>How many effects there are now.</summary>
    public int Count => _things.Count + _far.Count;

    /// <summary>Adds the effects of one look: all of them, or none if one fails. Then it throws.</summary>
    /// <param name="lane">What draws the lane of the highway.</param>
    public void Add(IEnumerable<string> effects, Highway highway, MeshRenderer lane)
    {
        var all = effects.ToList();
        Add(all.Where(effect => !FarThing.Is(effect)), highway.transform, lane.gameObject.layer, lane.renderingLayerMask);
        foreach (var effect in all.Where(FarThing.Is))
        {
            try { _far.Add(new FarThing(effect, highway)); }
            catch (Exception error) { Plugin.Logger.LogWarning($"There is no '{effect}' at the end of the lane in this song, but the rest of the look is there. {error}"); }
        }
    }

    /// <inheritdoc cref="Add(IEnumerable{string}, Highway, MeshRenderer)"/>
    /// <param name="on">What has the frets in its middle.</param>
    /// <param name="layer">For the camera that shall see them.</param>
    /// <param name="lights">For the lights of the stage.</param>
    public void Add(IEnumerable<string> effects, Transform on, int layer, uint lights)
    {
        var added = new List<EffectThing>();
        try { foreach (var effect in effects) added.Add(new EffectThing(effect, on, layer, lights)); }
        catch
        {
            foreach (var thing in added) thing.Destroy();
            throw;
        }

        _things.AddRange(added);
        _hasHole |= effects.Contains("Lanes/Horizon");
    }

    /// <summary>Hides the game's own flames for Stage Power on this highway, or both would burn over each other. They come back with <see cref="Destroy"/>.</summary>
    public void HideUsualPower(Highway highway)
    {
        foreach (var renderer in highway.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            if (!renderer.enabled || !IsUsualPower(renderer.transform, highway.transform)) continue;
            renderer.enabled = false;
            _hidden.Add(renderer);
        }
    }

    private static bool IsUsualPower(Transform part, Transform highway)
    {
        for (var at = part; at != null && at.Pointer != highway.Pointer; at = at.parent) if (at.name is "VFX_StarPower_Activate" or "VFX_Kaboom") return true;
        return false;
    }

    /// <summary>Tells the effects how the song goes. Call this once a frame, after the mood is up to date.</summary>
    public void Show()
    {
        Shader.SetGlobalFloat(Scroll, (float)_mood.Scroll);
        Shader.SetGlobalFloat(Clock, (float)_mood.Clock);
        Shader.SetGlobalFloat(Pulse, (float)_mood.Pulse);
        Shader.SetGlobalFloat(Pulses, (float)_mood.Pulses);
        Shader.SetGlobalFloat(Streak, (float)_mood.Streak);
        Shader.SetGlobalFloat(Power, (float)_mood.Power);
        Shader.SetGlobalFloat(Since, (float)_mood.Since);
        Shader.SetGlobalFloat(Calm, _mood.IsCalm ? 1 : 0);
        Shader.SetGlobalFloat(Simple, _mood.IsSimple ? 1 : 0);
        for (var i = 0; i < EffectShape.Hits; i++) _hits[i] = new Vector4(_mood.Hits[i * 4], _mood.Hits[i * 4 + 1], _mood.Hits[i * 4 + 2], _mood.Hits[i * 4 + 3]);
        for (var i = 0; i < EffectShape.Hits; i++) _hitScrolls[i] = new Vector4(_mood.HitScrolls[i], 0, 0, 0);
        Shader.SetGlobalVectorArray(Hits, _hits);
        Shader.SetGlobalVectorArray(HitScrolls, _hitScrolls);
        Shader.SetGlobalFloat(Heat, (float)_mood.Fire.Heat);
        for (var i = 0; i < 5; i++) _fingers[i] = new Vector4(_mood.Fire.Fingers[i * 4], _mood.Fire.Fingers[i * 4 + 1], _mood.Fire.Fingers[i * 4 + 2], 0);
        Shader.SetGlobalVectorArray(Fingers, _fingers);
        Shader.SetGlobalFloat(Dark, Darkness);
        Shader.SetGlobalFloat(Hole, _hasHole ? 1 : 0);
        for (var i = 0; i < _things.Count; i++) if (_things[i].IsForPower) _things[i].Show(_mood.Power > 0);
        for (var i = 0; i < _far.Count; i++) _far[i].Show(_mood.Power > 0);
    }

    public void Destroy()
    {
        foreach (var thing in _things) thing.Destroy();
        _things.Clear();
        _hasHole = false;
        foreach (var thing in _far) thing.Destroy();
        _far.Clear();
        foreach (var renderer in _hidden) if (renderer != null) renderer.enabled = true;
        _hidden.Clear();
    }

    private static int Id(string name) => Shader.PropertyToID($"_StageHero{name}");
}
