using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using StageHero.Figures;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>
/// The fire on the hands of the player's performer. It has three parts: the skin of the fingers glows, some hundred small flames and sparks
/// rise from it, and its light falls on who plays. The effects know where each finger is and where it was a moment ago, so the fire
/// stays behind when a hand moves. The hand on the neck burns from the first colour, and the other one from the last.
/// </summary>
internal sealed class HandFire
{
    private const int InHand = 5, Middle = 2, Fingers = 2 * InHand;
    private const int Steps = 32, InStep = 2 * Fingers; // the same as in Fire.hlsl
    private const float Step = 1f / 30; // in seconds, so that they go back for one second

    private static readonly string[] Names = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
    private static readonly int Hands = Shader.PropertyToID("_StageHeroHands"), Trail = Shader.PropertyToID("_StageHeroTrail"), TrailAt = Shader.PropertyToID("_StageHeroTrailAt"), Sides = Shader.PropertyToID("_StageHeroSides");

    /// <summary>The light of each fire, for each of its colours.</summary>
    private static readonly Dictionary<string, Color[]> Lights = new()
    {
        ["Fire/Own"] = new[] { new Color(1f, 0.45f, 0.1f), new Color(1f, 0.1f, 0.05f), new Color(0.15f, 0.4f, 1f) },
        ["Fire/Pixel"] = new[] { new Color(1f, 0.5f, 0.1f), new Color(1f, 0.1f, 0.7f), new Color(0.1f, 0.8f, 1f) },
        ["Fire/Ice"] = new[] { new Color(0.5f, 0.8f, 1f), new Color(0.1f, 0.9f, 0.85f), new Color(0.6f, 0.35f, 1f) },
        ["Fire/Ghost"] = new[] { new Color(0.15f, 1f, 0.3f), new Color(0.55f, 0.15f, 1f), new Color(0.4f, 0.9f, 1f) },
        ["Fire/Bird"] = new[] { new Color(1f, 0.55f, 0.1f), new Color(1f, 0.15f, 0.05f), new Color(0.9f, 0.25f, 0.9f) },
    };

    private readonly List<Object> _made = new();
    private readonly List<GameObject> _things = new();
    private readonly (Transform Middle, Transform Last)[] _bones = new (Transform, Transform)[Fingers];
    private readonly int[] _sideOf = new int[Fingers]; // which way of its bone goes across a finger: 0 right, 1 up, 2 forward
    private readonly List<(SkinnedMeshRenderer Body, SkinnedMeshRenderer Skin)> _skins = new();
    private readonly Light[] _lights = new Light[2];
    private readonly Il2CppStructArray<Vector4> _hands = new(Fingers), _trail = new(Steps * InStep), _sides = new(Fingers); // the same for all frames
    private readonly Transform _swarm;
    private readonly Color[] _colors;
    private int _head;
    private float _headFor, _lastClock;
    private bool _hasTrail;

    /// <summary>Throws if the performer has no such hands.</summary>
    /// <param name="effect">The same as at the frets, such as "Fire/Own".</param>
    public HandFire(string effect, Transform performer)
    {
        _colors = Lights.GetValueOrDefault(effect) ?? Lights["Fire/Own"];
        try
        {
            var bones = performer.GetComponentsInChildren<Transform>(true).GroupBy(bone => bone.name).ToDictionary(same => same.Key, same => same.First());
            Transform Bone(int finger, int joint)
            {
                var name = $"{Names[finger % InHand]}Finger{joint}_{(finger < InHand ? "L" : "R")}";
                return bones.GetValueOrDefault(name) ?? throw new InvalidOperationException($"The performer has no '{name}'.");
            }

            for (var i = 0; i < Fingers; i++) _bones[i] = (Bone(i, 2), Bone(i, 3));
            for (var i = 0; i < Fingers; i++)
            {
                var (bone, along) = (_bones[i].Middle, (_bones[i].Last.position - _bones[i].Middle.position).normalized);
                _sideOf[i] = Enumerable.Range(0, 3).MinBy(way => Mathf.Abs(Vector3.Dot(WayOf(bone, way), along)));
            }

            var layer = _bones[0].Last.gameObject.layer;

            var (flames, place) = (Keep(EffectThing.MaterialOf(effect)), Keep(EffectThing.MaterialOf(effect)));
            foreach (var material in new[] { flames, place }) material.EnableKeyword("ON_STAGE");
            flames.renderQueue = (int)RenderQueue.Transparent + 12;
            place.renderQueue = (int)RenderQueue.GeometryLast; // this one only tells the camera how far away the flames are, or they would be blurred with the wall behind them
            place.SetShaderPassEnabled("UniversalForward", false);
            place.SetFloat("_SaysWhere", 1);
            var swarm = Thing($"Stage Hero {effect}", performer, layer);
            _swarm = swarm.transform;
            var mesh = Keep(EffectThing.MeshOf(effect, kind: 1));
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
            swarm.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = swarm.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { place, flames };
            Plain(renderer);

            var skin = Keep(EffectThing.MaterialOf(effect.Replace("Fire/", "Skin/")));
            skin.renderQueue = (int)RenderQueue.Transparent + 11;
            foreach (var body in performer.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (body.enabled && !FigureMaker.IsShadow(body) && HasFingers(body)) Dress(body, skin, effect);

            for (var hand = 0; hand < 2; hand++)
            {
                var thing = Thing($"Stage Hero {effect} light", _bones[hand * InHand + Middle].Last, layer);
                var light = _lights[hand] = thing.AddComponent<Light>();
                (light.type, light.range, light.shadows, light.intensity) = (LightType.Point, 0.9f, LightShadows.None, 0);
                thing.AddComponent<UniversalAdditionalLightData>().renderingLayers = uint.MaxValue; // the performer and the guitar are in different ones
            }
        }
        catch
        {
            Destroy(); // what there is of it already
            throw;
        }
    }

    /// <summary>How many pieces of the performer have a skin that glows.</summary>
    public int Skins => _skins.Count;

    /// <summary>Call this once a frame.</summary>
    /// <param name="clock">The same time as the effects have, in seconds.</param>
    public void Show(StreakFire fire, float clock)
    {
        if (_swarm == null || _bones[0].Last == null) return; // the performer has left
        var (heat, flare, isSeen) = ((float)fire.Heat, (float)fire.Flare, false);
        for (var hand = 0; hand < 2; hand++)
        {
            var strength = (float)fire.Strength * (hand == 0 ? 1 : Mathf.Clamp01((heat - 2.6f) * 2.5f));
            isSeen |= strength > 0;
            for (var i = hand * InHand; i < (hand + 1) * InHand; i++) _hands[i] = new Vector4(strength, flare * 0.7f, i, 0);
            if (_lights[hand] is not { } light || light == null) continue;
            light.color = heat < 2 ? Color.Lerp(_colors[0], _colors[1], (heat - 1.55f) / 0.4f) : Color.Lerp(_colors[1], _colors[2], (heat - 2.55f) / 0.4f);
            light.intensity = strength * (0.28f + 0.16f * flare) * (hand == 0 ? 1 : 0.35f); // the other hand is right in front of the guitar
        }

        Follow(clock);
        for (var i = 0; i < Fingers; i++) _sides[i] = WayOf(_bones[i].Middle, _sideOf[i]);
        foreach (var (body, skin) in _skins) if (body != null && skin != null && skin.enabled != body.isVisible) skin.enabled = !skin.enabled; // there is one for near and others for far away, and the game shows one of them
        foreach (var thing in _things) if (thing != null && thing.activeSelf != isSeen) thing.SetActive(isSeen);
        Shader.SetGlobalVectorArray(Hands, _hands);
        Shader.SetGlobalVectorArray(Trail, _trail);
        Shader.SetGlobalVectorArray(Sides, _sides);
        Shader.SetGlobalVector(TrailAt, new Vector4(_head, _headFor, Step, 0));
    }

    /// <summary>Writes down where the fingers are. The newest place is always that of this frame.</summary>
    private void Follow(float clock)
    {
        var passed = Mathf.Clamp(clock - _lastClock, 0, 0.5f);
        _lastClock = clock;
        var (was, now) = ((Vector3)_trail[_head * InStep + 2 * Middle + 1], TipOf(Middle));
        if (!_hasTrail || (was - now).sqrMagnitude > 0.5f) // they were put somewhere else, so there is no way from there to here
        {
            for (var step = 0; step < Steps; step++) Write(step);
            (_hasTrail, _headFor) = (true, 0.001f);
        }

        _headFor += passed;
        while (_headFor >= Step)
        {
            _headFor -= Step;
            _head = (_head + 1) % Steps;
            Write(_head);
        }

        _headFor = Mathf.Max(_headFor, 0.001f);
        Write(_head);
        _swarm.position = now;
    }

    private void Write(int step)
    {
        for (var i = 0; i < Fingers; i++) (_trail[step * InStep + 2 * i], _trail[step * InStep + 2 * i + 1]) = (_bones[i].Middle.position, TipOf(i));
    }

    /// <summary>The last bone of a finger is in its last joint, and the tip is a bit further.</summary>
    private Vector3 TipOf(int finger)
    {
        var (middle, last) = _bones[finger];
        return last.position + (last.position - middle.position) * 0.8f;
    }

    private static Vector3 WayOf(Transform bone, int way) => way switch { 0 => bone.right, 1 => bone.up, _ => bone.forward };

    private static bool HasFingers(SkinnedMeshRenderer body) => body.sharedMesh != null && body.bones.Any(bone => bone != null && bone.name.Contains("Finger3_"));

    /// <summary>The same shape once more, which moves with the same bones.</summary>
    private void Dress(SkinnedMeshRenderer body, Material skin, string effect)
    {
        var thing = Thing($"Stage Hero {effect} skin", body.transform, body.gameObject.layer);
        var copy = thing.AddComponent<SkinnedMeshRenderer>();
        (copy.sharedMesh, copy.bones, copy.rootBone, copy.localBounds, copy.quality) = (body.sharedMesh, body.bones, body.rootBone, body.localBounds, body.quality);
        copy.sharedMaterials = Enumerable.Repeat(skin, body.sharedMesh.subMeshCount).ToArray();
        Plain(copy);
        _skins.Add((body, copy));
    }

    private static void Plain(Renderer renderer) => (renderer.shadowCastingMode, renderer.receiveShadows) = (ShadowCastingMode.Off, false);

    private GameObject Thing(string name, Transform parent, int layer)
    {
        var thing = Keep(new GameObject(name) { layer = layer });
        thing.SetActive(false);
        thing.transform.SetParent(parent, false);
        _things.Add(thing);
        return thing;
    }

    public void Destroy()
    {
        foreach (var made in _made) if (made != null) Object.Destroy(made);
        _made.Clear();
        _things.Clear();
        _skins.Clear();
    }

    private T Keep<T>(T made) where T : Object
    {
        _made.Add(made);
        return made;
    }
}
