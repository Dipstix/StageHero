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
    private readonly Dictionary<Meaning, Material> _ours = new();
    private readonly Dictionary<(int Kind, bool IsOpen), Mesh> _shapes = new();
    private readonly string _look = "";
    private readonly OpenNotes? _open;

    /// <summary>Gives the notes another picture. Throws if they are not made as we know them, or do not take it. They are the game's own then.</summary>
    public DressedNotes(NoteRenderer notes, Texture picture)
    {
        _places = FretsIn(notes);
        _look = $"picture '{picture.name}'";
        var usual = _places[0].Usual;
        var old = usual.HasProperty(Picture) ? usual.GetTexture(Picture) : null;
        if (old == null || old.width != UsualSize || old.height != UsualSize) throw new InvalidOperationException($"The notes have no picture that we know. They are drawn with '{usual.shader.name}'.");
        Material? all = null;
        PutOn(_ => null, _ =>
        {
            if (all is not null) return all;
            all = new Material(usual) { name = "Stage Hero notes", hideFlags = HideFlags.DontUnloadUnusedAsset };
            all.SetTexture(Picture, picture);
            return all;
        });
    }

    /// <summary>Gives the notes another shape and a material of our own, with their colour and kind in it. Throws if they are not made as we know them, or there is no such effect.</summary>
    public DressedNotes(NoteRenderer notes, string effect)
    {
        _look = $"effect '{effect}'";
        _places = FretsIn(notes);
        try
        {
            _open = new OpenNotes(notes);
            _places.AddRange(_open.Renderers.SelectMany(open => PlacesIn(open.Renderer, open.Kind)).ToList()); // all or none
        }
        catch (Exception error)
        {
            _open?.TakeOff();
            _open = null;
            Plugin.Logger.LogWarning($"Open notes are the game's own in this song, because ours do not fit. {error}");
        }

        PutOn(meaning => EffectThing.MeshOf(effect, meaning.Kind, meaning.IsOpen), meaning =>
        {
            var material = EffectThing.MaterialOf(effect);
            material.SetFloat("_Color", meaning.Color);
            material.SetFloat("_Kind", meaning.Kind);
            material.SetFloat("_Open", meaning.IsOpen ? 1 : 0);
            return material;
        });
    }

    /// <summary>All notes on the five frets. Throws if they are not as we know them.</summary>
    private static List<Place> FretsIn(NoteRenderer notes)
    {
        var places = PlacesIn(notes).ToList(); // look at all of them first
        var shapes = places.Select(place => place.Means).Distinct().Count();
        if (shapes != NoteShapes.Count) throw new InvalidOperationException($"The highway has {shapes} of the {NoteShapes.Count} shapes of notes.");
        var usual = places[0].Usual;
        if (places.Any(place => place.Usual.Pointer != usual.Pointer)) throw new InvalidOperationException("The notes do not share one material.");
        return places;
    }

    private void PutOn(Func<Meaning, Mesh?> shapeOf, Func<Meaning, Material> make)
    {
        try
        {
            foreach (var means in _places.Select(place => place.Means).Distinct())
            {
                _ours[means] = make(means);
                if (!_shapes.ContainsKey((means.Kind, means.IsOpen)) && shapeOf(means) is { } shape) _shapes[(means.Kind, means.IsOpen)] = shape;
            }

            foreach (var place in _places) place.Put(_ours[place.Means], _shapes.GetValueOrDefault((place.Means.Kind, place.Means.IsOpen)) ?? place.UsualShape);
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
    public string Read() => _ours.Count == 0 ? "the game's own notes" : $"{_places.Count(place => place.Has(_ours[place.Means]))} of {_places.Count} kinds of notes with {_look}{(_open is null ? "" : ", also the open ones")}";

    /// <summary>Everything as the game has it.</summary>
    public void TakeOff()
    {
        if (_ours.Count > 0) foreach (var place in _places) place.Put(place.Usual, place.UsualShape);
        _open?.TakeOff();
        foreach (var material in _ours.Values.Distinct()) Object.Destroy(material);
        foreach (var shape in _shapes.Values) Object.Destroy(shape);
        _ours.Clear();
        _shapes.Clear();
    }

    private static IEnumerable<Place> PlacesIn(NoteRenderer notes)
    {
        foreach (var config in new[] { notes._rightyConfig, notes._leftyConfig })
        {
            if (config.UniqueNoteModels is not { } models) continue;
            for (var i = 0; i < models.Length; i++) if (models[i] is { } model) foreach (var place in PlacesIn(model)) yield return place;
        }
    }

    /// <param name="openKind">How it is played if it is an open note, which has the same shape for all kinds. Without this they are left out.</param>
    private static IEnumerable<Place> PlacesIn(ColorableModelRenderer model, int? openKind = null)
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
            if (openKind is { } open)
            {
                if (NoteShapes.OpenColorOf(shape.name) is { } openColor) yield return new Place(model, list, IntPtr.Add(part, material), IntPtr.Add(part, mesh), new Meaning(openColor, open, IsOpen: true), usual, shape);
                continue;
            }

            if (!NoteShapes.IsOurs(shape.name, shape.vertexCount)) continue;
            var (color, how) = NoteShapes.MeaningOf(shape.name);
            yield return new Place(model, list, IntPtr.Add(part, material), IntPtr.Add(part, mesh), new Meaning(color, how, IsOpen: false), usual, shape);
        }
    }

    private static int PlaceOf(IntPtr kind, string field)
    {
        var found = IL2CPP.il2cpp_class_get_field_from_name(kind, field);
        return found != IntPtr.Zero ? (int)IL2CPP.il2cpp_field_get_offset(found) : throw new InvalidOperationException($"The game's notes have no '{field}'.");
    }

    /// <summary>What a note tells the player.</summary>
    /// <param name="Color">The number of its colour, as the effects know it.</param>
    /// <param name="Kind">0 to strum, 1 without a strum, 2 to tap.</param>
    private readonly record struct Meaning(int Color, int Kind, bool IsOpen);

    /// <summary>Where the material and the shape of one kind of note are.</summary>
    /// <param name="Owner">Keeps the list in memory for as long as we may write to it.</param>
    private sealed record Place(ColorableModelRenderer Owner, IntPtr List, IntPtr At, IntPtr ShapeAt, Meaning Means, Material Usual, Mesh UsualShape)
    {
        public bool Has(Material material) => Marshal.ReadIntPtr(At) == material.Pointer;

        public void Put(Material material, Mesh shape)
        {
            IL2CPP.il2cpp_gc_wbarrier_set_field(List, At, material.Pointer);
            IL2CPP.il2cpp_gc_wbarrier_set_field(List, ShapeAt, shape.Pointer);
        }
    }
}
