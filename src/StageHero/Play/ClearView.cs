using UnityEngine;

namespace StageHero.Play;

/// <summary>Takes away what stands between the camera and the boss: a lamp, a candle or someone else of the band. It is back after the shot.</summary>
internal sealed class ClearView
{
    /// <summary>How far from the boss to look for things, in metres. The camera is never that far away.</summary>
    private const float Around = 9f;

    /// <summary>What is larger than this belongs to the building, in metres.</summary>
    private const float Largest = 3.5f;

    /// <summary>What is this near to the boss does not hide them, in metres.</summary>
    private const float NearBoss = 0.9f;

    private const double SecondsBetweenLooks = 0.2;

    /// <summary>The parts of the picture that have to be free, from the chest of the boss, in metres.</summary>
    private static readonly (float Side, float Up)[] Seen = { (0f, 0f), (0f, 0.45f), (0f, -0.6f), (-0.4f, 0.1f), (0.4f, 0.1f) };

    private readonly Func<Renderer, bool> _isTheirs;
    private readonly List<Renderer[]> _things = new();
    private readonly List<Renderer> _hidden = new();
    private double _nextLook;

    /// <param name="isTheirs">Whether this is something that the boss has brought, which always stays.</param>
    public ClearView(Func<Renderer, bool> isTheirs) => _isTheirs = isTheirs;

    /// <summary>Remembers what is around the boss. This takes a moment, so it is only done once in a song.</summary>
    /// <param name="own">The boss with everything that is theirs.</param>
    public void LookAround(Transform own)
    {
        var started = Time.realtimeSinceStartupAsDouble;
        Restore();
        _things.Clear();
        var near = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(part => (part.TryCast<MeshRenderer>() != null || part.TryCast<SkinnedMeshRenderer>() != null) && part.enabled)
            .Where(part => Vector3.Distance(part.bounds.center, own.position) < Around && part.bounds.size.magnitude < Largest && !part.transform.IsChildOf(own) && !_isTheirs(part));

        foreach (var group in near.GroupBy(WhatItBelongsTo))
        {
            var parts = group.ToArray();
            var whole = parts[0].bounds;
            foreach (var part in parts) whole.Encapsulate(part.bounds);
            if (whole.size.magnitude < Largest) _things.Add(parts);
            else _things.AddRange(parts.Select(part => new[] { part }));
        }

        Plugin.Logger.LogDebug($"{_things.Count} things are around the boss, found in {(Time.realtimeSinceStartupAsDouble - started) * 1000:0} ms.");
    }

    public void Clear(Vector3 camera, Vector3 boss, double now)
    {
        if (now < _nextLook) return;
        _nextLook = now + SecondsBetweenLooks;
        var right = Vector3.Cross(Vector3.up, boss - camera).normalized;
        for (var i = _things.Count - 1; i >= 0; i--)
        {
            if (!_things[i].Any(part => part != null && !part.forceRenderingOff && IsBetween(part.bounds, camera, boss, right))) continue;
            Plugin.Logger.LogDebug($"'{_things[i].First(part => part != null).name}' is in the way of the camera.");
            foreach (var part in _things[i])
            {
                if (part == null || part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                _hidden.Add(part);
            }
        }
    }

    public void Restore()
    {
        foreach (var part in _hidden) if (part != null) part.forceRenderingOff = false;
        _hidden.Clear();
        _nextLook = 0;
    }

    private static bool IsBetween(Bounds thing, Vector3 camera, Vector3 boss, Vector3 right)
    {
        foreach (var (side, up) in Seen)
        {
            var way = boss + right * side + Vector3.up * up - camera;
            if (thing.IntersectRay(new Ray(camera, way), out var distance) && distance < way.magnitude - NearBoss) return true;
        }

        return false;
    }

    /// <summary>A person with their hat and instrument, or a lamp with its foot.</summary>
    private static IntPtr WhatItBelongsTo(Renderer part)
    {
        if (part.GetComponentInParent<Animator>() is { } person && person != null) return person.Pointer;
        return part.transform.parent is { } parent && parent != null ? parent.Pointer : part.Pointer;
    }
}
