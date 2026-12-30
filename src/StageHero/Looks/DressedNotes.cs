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
    private readonly Dictionary<string, Material> _ours = new(); // by the name of the shape
    private readonly string _look = "";
    private Mesh? _shape;

    /// <summary>Gives the notes another picture. Throws if they are not made as we know them, or do not take it. They are the game's own then.</summary>
    public DressedNotes(NoteRenderer notes, Texture picture) : this(notes)
    {
        _look = $"picture '{picture.name}'";
        var usual = _places[0].Usual;
        var old = usual.HasProperty(Picture) ? usual.GetTexture(Picture) : null;
        if (old == null || old.width != UsualSize || old.height != UsualSize) throw new InvalidOperationException($"The notes have no picture that we know. They are drawn with '{usual.shader.name}'.");
        Material? all = null;
        PutOn(null, _ =>
        {
            if (all is not null) return all;
            all = new Material(usual) { name = "Stage Hero notes", hideFlags = HideFlags.DontUnloadUnusedAsset };
            all.SetTexture(Picture, picture);
            return all;
        });
    }

    /// <summary>Gives the notes another shape and a material of our own, with their colour and kind in it. Throws if they are not made as we know them, or there is no such effect.</summary>
    public DressedNotes(NoteRenderer notes, string effect) : this(notes)
    {
        _look = $"effect '{effect}'";
        PutOn(EffectThing.MeshOf(effect), name =>
        {
            var (color, kind) = NoteShapes.MeaningOf(name);
            var material = EffectThing.MaterialOf(effect);
            material.SetFloat("_Color", color);
            material.SetFloat("_Kind", kind);
            return material;
        });
    }

    private DressedNotes(NoteRenderer notes)
    {
        _places = PlacesIn(notes).ToList(); // look at all of them first
        var shapes = _places.Select(place => place.Shape).Distinct().Count();
        if (shapes != NoteShapes.Count) throw new InvalidOperationException($"The highway has {shapes} of the {NoteShapes.Count} shapes of notes.");
        var usual = _places[0].Usual;
        if (_places.Any(place => place.Usual.Pointer != usual.Pointer)) throw new InvalidOperationException("The notes do not share one material.");
    }

    private void PutOn(Mesh? shape, Func<string, Material> make)
    {
        _shape = shape;
        try
        {
            foreach (var name in _places.Select(place => place.Shape).Distinct()) _ours[name] = make(name);
            foreach (var place in _places) place.Put(_ours[place.Shape], shape ?? place.UsualShape);
        }
        catch
        {
            TakeOff(); // nobody else knows about our materials yet
            throw;
        }
    }

    /// <summary>The game has its lists ready.</summary>
    public static bool AreReady(NoteRenderer notes) => notes._initialized;

    /// <summary>How it is now, for the log.</summary>
    public string Read() => _ours.Count == 0 ? "the game's own notes" : $"{_places.Count(place => place.Has(_ours[place.Shape]))} of {_places.Count} kinds of notes with {_look}";

    /// <summary>Everything as the game has it.</summary>
    public void TakeOff()
    {
        if (_ours.Count == 0 && _shape is null) return;
        foreach (var place in _places) place.Put(place.Usual, place.UsualShape);
        foreach (var material in _ours.Values.Distinct()) Object.Destroy(material);
        if (_shape is not null) Object.Destroy(_shape);
        _ours.Clear();
        _shape = null;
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
            if (NoteShapes.IsOurs(shape.name, shape.vertexCount)) yield return new Place(model, list, IntPtr.Add(part, material), IntPtr.Add(part, mesh), shape.name, usual, shape);
        }
    }

    private static int PlaceOf(IntPtr kind, string field)
    {
        var found = IL2CPP.il2cpp_class_get_field_from_name(kind, field);
        return found != IntPtr.Zero ? (int)IL2CPP.il2cpp_field_get_offset(found) : throw new InvalidOperationException($"The game's notes have no '{field}'.");
    }

    /// <summary>Where the material and the shape of one kind of note are.</summary>
    /// <param name="Owner">Keeps the list in memory for as long as we may write to it.</param>
    private sealed record Place(ColorableModelRenderer Owner, IntPtr List, IntPtr At, IntPtr ShapeAt, string Shape, Material Usual, Mesh UsualShape)
    {
        public bool Has(Material material) => Marshal.ReadIntPtr(At) == material.Pointer;

        public void Put(Material material, Mesh shape)
        {
            IL2CPP.il2cpp_gc_wbarrier_set_field(List, At, material.Pointer);
            IL2CPP.il2cpp_gc_wbarrier_set_field(List, ShapeAt, shape.Pointer);
        }
    }
}
