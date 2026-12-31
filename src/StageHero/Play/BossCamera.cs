using Unity.Cinemachine;
using UnityEngine;

namespace StageHero.Play;

/// <summary>How the camera looks at the boss.</summary>
/// <param name="Distance">In front of them, in metres.</param>
/// <param name="Side">How far to their left it stands, in metres.</param>
/// <param name="Height">Of the camera over what it looks at.</param>
/// <param name="Room">How far it looks past them, in metres. With more of it they stand further to the right.</param>
/// <param name="Closer">How much nearer it comes in a second, in metres.</param>
internal sealed record BossShot(float Distance, float Side, float Height, float Room = 0f, float Closer = 0.08f);

/// <summary>
/// A camera of our own that looks at the boss from the front. Those of the game look at the instrument of a guitarist, and seldom at the face.
/// While it is on, it goes before all of the others.
/// </summary>
internal sealed class BossCamera
{
    private const int BeforeAllOthers = 10_000;
    private const float View = 38f;

    /// <summary>Of what it looks at over the chest, in metres. So there is room over a hat.</summary>
    private const float Raise = 0.14f;

    /// <summary>In seconds. The camera follows the boss gently, so a jump or a step does not shake the picture.</summary>
    private const float Lag = 0.35f;

    /// <summary>It never comes nearer than this, in metres.</summary>
    private const float Nearest = 2.2f;

    /// <summary>
    /// How much room the boss needs to point or kick at the camera, in metres. What is nearer to the lens than that is not drawn: a venue has
    /// its lamps and candles in one piece with those on the walls, so they cannot be hidden one by one.
    /// </summary>
    private const float BossReach = 1.6f;

    /// <summary>How long it takes from one shot to the next while the boss goes on acting.</summary>
    private const float GlideSeconds = 1.1f;

    private const float JoltSeconds = 0.18f;
    private const float JoltReach = 0.07f; // in metres

    private double _joltedAt = double.NegativeInfinity;
    private CinemachineCamera? _camera;
    private readonly ClearView _view;
    private bool _cannotClear;
    private Transform? _boss;
    private Transform? _lookedAround;
    private BossShot _shot = new(3f, 0f, 0f);
    private BossShot? _from;
    private Vector3 _front;
    private Vector3 _seen;
    private double _startedAt;
    private double _lastTick;

    /// <param name="isTheirs">Whether this is something that the boss has brought.</param>
    public BossCamera(Func<Renderer, bool> isTheirs) => _view = new ClearView(isTheirs);

    public bool IsOn => _camera != null;

    /// <param name="own">The boss with everything that is theirs.</param>
    /// <param name="boss">The part of the boss to look at.</param>
    /// <param name="front">Where they face.</param>
    /// <remarks>If it is already on it goes there without a cut.</remarks>
    public void Show(Transform own, Transform boss, Vector3 front, BossShot shot, double now)
    {
        if (IsOn && _boss == boss)
        {
            (_from, _shot, _startedAt) = (ShotAt(now), shot, now);
            return;
        }

        Hide();
        front.y = 0f;
        (_boss, _front, _shot, _from) = (boss, front.normalized, shot, null);
        (_seen, _startedAt, _lastTick) = (Middle(boss), now, now);

        var camera = new GameObject("StageHero boss camera").AddComponent<CinemachineCamera>();
        var lens = camera.Lens;
        lens.FieldOfView = View;
        camera.Lens = lens;
        camera.Priority = BeforeAllOthers;
        _camera = camera;
        LookAround(own);
        Follow(now);
    }

    /// <summary>Learns once what could be in the way. That takes a moment, so it is best while the song still loads.</summary>
    public void LookAround(Transform own)
    {
        if (_lookedAround == own) return;
        _lookedAround = own;
        TryToClear(() => _view.LookAround(own));
    }

    public void Follow(double now)
    {
        if (_camera == null) return;
        if (_boss == null)
        {
            Hide();
            return;
        }

        _seen = Vector3.Lerp(_seen, Middle(_boss), 1f - Mathf.Exp(-(float)(now - _lastTick) / Lag));
        _lastTick = now;
        var left = Vector3.Cross(_front, Vector3.up);
        var shot = ShotAt(now);
        var place = _seen + _front * shot.Distance + left * shot.Side + Vector3.up * shot.Height;
        var right = Vector3.Cross(Vector3.up, _seen - place).normalized;
        var jolt = (float)(now - _joltedAt) / JoltSeconds;
        if (jolt is >= 0f and < 1f) place += (Vector3.up + right * 0.6f) * JoltReach * (1f - jolt) * Mathf.Sin(jolt * 4f * Mathf.PI);
        TryToClear(() => _view.Clear(place, _seen, now));
        var lens = _camera.Lens;
        lens.NearClipPlane = Mathf.Max(0.1f, (_seen - place).magnitude - BossReach);
        _camera.Lens = lens;
        _camera.transform.SetPositionAndRotation(place, Quaternion.LookRotation(_seen - right * shot.Room - place, Vector3.up));
    }

    /// <summary>Where it is now, on its way from the last shot and coming closer.</summary>
    private BossShot ShotAt(double now)
    {
        var age = Mathf.Max(0f, (float)(now - _startedAt));
        var shot = _shot with { Distance = Mathf.Max(Nearest, _shot.Distance - _shot.Closer * age) };
        if (_from is not { } from || age >= GlideSeconds) return shot;
        var part = Mathf.SmoothStep(0f, 1f, age / GlideSeconds);
        return shot with
        {
            Distance = Mathf.Lerp(from.Distance, shot.Distance, part),
            Side = Mathf.Lerp(from.Side, shot.Side, part),
            Height = Mathf.Lerp(from.Height, shot.Height, part),
            Room = Mathf.Lerp(from.Room, shot.Room, part),
        };
    }

    /// <summary>A free view is nice to have. Without it the camera goes on.</summary>
    private void TryToClear(Action action)
    {
        if (_cannotClear) return;
        try { action(); }
        catch (Exception error)
        {
            _cannotClear = true;
            Plugin.Logger.LogWarning($"What is in the way of the camera cannot be hidden. {error}");
        }
    }

    public void Jolt(double at) => _joltedAt = at;

    private static Vector3 Middle(Transform boss) => boss.position + Vector3.up * Raise;

    public void Hide()
    {
        if (_camera != null)
        {
            _camera.gameObject.SetActive(false); // destroyed only after this frame, and the boss may change their pose in it
            UnityEngine.Object.Destroy(_camera.gameObject);
        }

        _view.Restore();
        _camera = null;
    }
}
