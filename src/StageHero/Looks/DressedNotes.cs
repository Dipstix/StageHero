using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Rendering;
using RebirthClient.Common.Visuals.Highway;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>The notes of one highway, and what we have changed about them.</summary>
/// <remarks>
/// Notes are not objects on the stage. Each highway has a list of shapes with a material for each, and draws all notes of a shape at once.
/// The material is shared by all highways, but the lists are not. So a copy with our picture goes into the lists of one highway, once, and
/// nothing has to be done for a note or in a frame. It goes straight into the game's memory, because the generated libraries only give copies
/// of what is in such a list.
/// </remarks>
internal sealed class DressedNotes
{
    private const string Picture = "_MainTex";
    private const int UsualSize = 1024;
    private static readonly int Head = 4 * IntPtr.Size; // what is in an array comes after its head
    private static readonly int Boxed = 2 * IntPtr.Size; // the game counts places in a struct from a head that it does not have in a list

    private readonly List<Place> _places;
    private Material? _ours;

    /// <summary>Throws if the notes are not made as we know them, or do not take our picture. They are the game's own then.</summary>
    public DressedNotes(NoteRenderer notes, Texture picture)
    {
        _places = PlacesIn(notes).ToList(); // look at all of them first
        var shapes = _places.Select(place => place.Shape).Distinct().Count();
        if (shapes != NoteShapes.Count) throw new InvalidOperationException($"The highway has {shapes} of the {NoteShapes.Count} shapes of notes.");
        var usual = _places[0].Usual;
        if (_places.Any(place => place.Usual.Pointer != usual.Pointer)) throw new InvalidOperationException("The notes do not share one material.");
        var old = usual.HasProperty(Picture) ? usual.GetTexture(Picture) : null;
        if (old == null || old.width != UsualSize || old.height != UsualSize) throw new InvalidOperationException($"The notes have no picture that we know. They are drawn with '{usual.shader.name}'.");

        _ours = new Material(usual) { name = "Stage Hero notes", hideFlags = HideFlags.DontUnloadUnusedAsset };
        try
        {
            _ours.SetTexture(Picture, picture);
            foreach (var place in _places) place.Put(_ours);
        }
        catch
        {
            TakeOff(); // nobody else knows about our material yet
            throw;
        }
    }

    /// <summary>The game has its lists ready.</summary>
    public static bool AreReady(NoteRenderer notes) => notes._initialized;

    /// <summary>How it is now, for the log.</summary>
    public string Read() => _ours is null ? "the game's own notes" : $"{_places.Count(place => place.Has(_ours))} of {_places.Count} kinds of notes with picture '{_ours.GetTexture(Picture).name}'";

    /// <summary>Everything as the game has it.</summary>
    public void TakeOff()
    {
        if (_ours is null) return;
        foreach (var place in _places) place.Put(place.Usual);
        Object.Destroy(_ours);
        _ours = null;
    }

    private static IEnumerable<Place> PlacesIn(NoteRenderer notes)
    {
        foreach (var config in new[] { notes._rightyConfig, notes._leftyConfig })
        {
            if (config.UniqueNoteModels is not { } models) continue;
            for (var i = 0; i < models.Length; i++) if (models[i] is { } model) foreach (var place in PlacesIn(model)) yield return place;
        }
    }

    private static IEnumerable<Place> PlacesIn(ColorableModelRenderer model)
    {
        var list = Marshal.ReadIntPtr(model.Pointer, PlaceOf(IL2CPP.il2cpp_object_get_class(model.Pointer), "_models"));
        if (list == IntPtr.Zero) yield break;
        var kind = IL2CPP.il2cpp_class_get_element_class(IL2CPP.il2cpp_object_get_class(list));
        var size = IL2CPP.il2cpp_class_array_element_size(kind);
        var (info, mesh, material) = (PlaceOf(kind, "Info") - Boxed, PlaceOf(kind, "Mesh") - Boxed, PlaceOf(kind, "Material") - Boxed);
        for (var i = 0; i < (int)IL2CPP.il2cpp_array_length(list); i++)
        {
            var part = IntPtr.Add(list, Head + i * size);
            var from = Marshal.ReadIntPtr(part, info);
            if (from == IntPtr.Zero) continue;
            var source = new ModelInfo(from);
            if (source.Mesh is not { } shape || source.Material is not { } usual) continue;
            if (Marshal.ReadIntPtr(part, mesh) != shape.Pointer || Marshal.ReadIntPtr(part, material) != usual.Pointer) throw new InvalidOperationException("The way the game draws notes has changed.");
            if (NoteShapes.IsOurs(shape.name, shape.vertexCount)) yield return new Place(model, list, IntPtr.Add(part, material), shape.name, usual);
        }
    }

    private static int PlaceOf(IntPtr kind, string field)
    {
        var found = IL2CPP.il2cpp_class_get_field_from_name(kind, field);
        return found != IntPtr.Zero ? (int)IL2CPP.il2cpp_field_get_offset(found) : throw new InvalidOperationException($"The game's notes have no '{field}'.");
    }

    /// <summary>Where the material of one shape is.</summary>
    /// <param name="Owner">Keeps the list in memory for as long as we may write to it.</param>
    private sealed record Place(ColorableModelRenderer Owner, IntPtr List, IntPtr At, string Shape, Material Usual)
    {
        public bool Has(Material material) => Marshal.ReadIntPtr(At) == material.Pointer;

        public void Put(Material material) => IL2CPP.il2cpp_gc_wbarrier_set_field(List, At, material.Pointer);
    }
}
