using RebirthClient.Common.Visuals.Highway;
using UnityEngine;

namespace StageHero.Looks;

/// <summary>The lane of one highway, and what we have changed about it.</summary>
/// <remarks>
/// All highways share one material, so that is never changed. Every renderer can have values of its own on top of it, in its property
/// block. The game keeps how far the lane has moved in there too. It reads the block before it writes it, so what we put in it stays.
/// </remarks>
internal sealed class DressedLane
{
    private static readonly int Picture = Shader.PropertyToID("_Diffuse");
    private static readonly int Tint = Shader.PropertyToID("_HighwayWoodTint");

    private readonly MeshRenderer _renderer;
    private readonly Material _material;
    private readonly MaterialPropertyBlock _block = new();
    private readonly Texture _usual;
    private readonly Vector4 _usualTint;
    private Texture _picture;

    /// <summary>Throws if the highway is not made as we know it.</summary>
    public DressedLane(Highway highway, bool isBoss)
    {
        (Highway, IsBoss) = (highway, isBoss);
        var lanes = highway.GetComponentsInChildren<HighwayMaterial>(true);
        if (lanes.Length != 1) throw new InvalidOperationException($"The highway has {lanes.Length} lanes instead of one.");
        _renderer = lanes[0]._trackMesh;
        if (_renderer == null) throw new InvalidOperationException("The lane has nothing that draws it.");
        _material = _renderer.sharedMaterial;
        if (!_material.HasProperty(Picture)) throw new InvalidOperationException($"The lane has no picture that can be changed. It is drawn with '{_material.shader.name}'.");
        _picture = _usual = _material.GetTexture(Picture);
        CanBeTinted = _material.HasProperty(Tint);
        _usualTint = CanBeTinted ? _material.GetVector(Tint) : Vector4.one;
    }

    public Highway Highway { get; }

    public bool IsBoss { get; }

    /// <summary>The light on the lane can be changed without another picture.</summary>
    public bool CanBeTinted { get; }

    /// <summary>What draws the lane.</summary>
    public MeshRenderer Renderer => _renderer;

    /// <summary>The highway is still on stage.</summary>
    public bool IsThere => _renderer != null && Highway != null;

    public void Wear(Texture picture)
    {
        if (picture.Pointer == _picture.Pointer) return;
        _picture = picture;
        Change(block => block.SetTexture(Picture, picture));
    }

    public void Light(Paint light) =>
        Change(block => block.SetVector(Tint, new Vector4(_usualTint.x * (float)light.Red, _usualTint.y * (float)light.Green, _usualTint.z * (float)light.Blue, _usualTint.w)));

    /// <summary>Everything as the game has it.</summary>
    public void TakeOff()
    {
        if (!IsThere) return;
        Wear(_usual);
        if (CanBeTinted) Light(SignalPulse.Off);
    }

    /// <summary>What the lane has now, read back from the game, for the log.</summary>
    public string Read()
    {
        if (!IsThere) return "it is gone";
        _renderer.GetPropertyBlock(_block);
        var picture = _block.HasProperty("_Diffuse") ? _block.GetTexture("_Diffuse") : null;
        var name = picture == null ? $"the game's picture '{_usual.name}' ({_usual.width} x {_usual.height})" : $"picture '{picture.name}' ({picture.width} x {picture.height})";
        var tint = _block.HasProperty("_HighwayWoodTint") ? _block.GetVector("_HighwayWoodTint") : _usualTint;
        var isKept = _picture.Pointer == _usual.Pointer || (picture != null && picture.Pointer == _picture.Pointer);
        return $"{name}{(isKept ? "" : ", WHICH IS NOT OURS")}, tint {(CanBeTinted ? $"{tint.x:0.00} {tint.y:0.00} {tint.z:0.00}" : "not there")}, moved {_block.GetFloat("_Scroll"):0.00}";
    }

    private void Change(Action<MaterialPropertyBlock> change)
    {
        _renderer.GetPropertyBlock(_block);
        change(_block);
        _renderer.SetPropertyBlock(_block);
    }
}
