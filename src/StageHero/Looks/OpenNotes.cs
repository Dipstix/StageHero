using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common.Rendering;
using RebirthClient.Common.Visuals.Highway;

namespace StageHero.Looks;

/// <summary>
/// The game draws all open notes of a highway with one list, however they are played, so they all look the same. This gives the ones without a
/// strum and the ones to tap a list of their own, so that ours can look different.
/// </summary>
internal sealed class OpenNotes
{
    private const int Kinds = 3;
    private static readonly int Head = 4 * IntPtr.Size; // what is in an array comes after its head
    private static readonly int Boxed = 2 * IntPtr.Size; // the game counts places in a struct from a head that it does not have inside something else

    private readonly NoteRenderer _notes;
    private readonly List<(ColorableModelRenderer Renderer, int Kind)> _renderers = new();
    private readonly List<ColorableModelRenderer> _made = new();
    private readonly List<(IntPtr Owner, IntPtr At, IntPtr Usual, IntPtr Ours, object Kept)> _changes = new();

    /// <summary>Throws if they are not made as we know them. Then everything is as it was.</summary>
    public OpenNotes(NoteRenderer notes)
    {
        _notes = notes;
        try
        {
            Split("_rightyConfig", notes._rightyConfig.UniqueNoteModels);
            Split("_leftyConfig", notes._leftyConfig.UniqueNoteModels);
            if (_renderers.Count == 0) throw new InvalidOperationException("The highway has no open notes that we know.");
        }
        catch
        {
            TakeOff();
            throw;
        }
    }

    /// <summary>What draws the open notes now, and how those are played.</summary>
    public IEnumerable<(ColorableModelRenderer Renderer, int Kind)> Renderers => _renderers;

    /// <summary>One list for all kinds again. If the highway is gone already, the game has put away our lists with its own.</summary>
    public void TakeOff()
    {
        var isThere = _notes._initialized;
        if (isThere) foreach (var (owner, at, usual, ours, _) in Enumerable.Reverse(_changes)) if (Marshal.ReadIntPtr(at) == ours) IL2CPP.il2cpp_gc_wbarrier_set_field(owner, at, usual);
        if (isThere) foreach (var made in _made) made.Dispose();
        _changes.Clear();
        _made.Clear();
        _renderers.Clear();
    }

    private void Split(string field, Il2CppReferenceArray<ColorableModelRenderer>? all)
    {
        if (all is null) return;
        var open = new Dictionary<IntPtr, ColorableModelRenderer[]>(); // for each list of the game the ones for the three kinds
        foreach (var renderer in all)
        {
            if (renderer is null || InfoOf(renderer) is not { } info || info.Mesh is not { } mesh || NoteShapes.OpenColorOf(mesh.name) is null) continue;
            open[renderer.Pointer] = new[] { renderer, new ColorableModelRenderer(info), new ColorableModelRenderer(info) };
            _made.AddRange(open[renderer.Pointer].Skip(1));
        }

        if (open.Count == 0) return;
        var place = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(_notes.Pointer), field);
        var kind = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(place));
        var config = IntPtr.Add(_notes.Pointer, (int)IL2CPP.il2cpp_field_get_offset(place));
        var used = new HashSet<IntPtr>();

        // for each lane there is a set of lists for each state that a note can be in, and in each set there is an array with one list for each kind
        var lanes = Marshal.ReadIntPtr(config, PlaceOf(kind, "LaneModels"));
        var bytes = (int)IL2CPP.il2cpp_array_length(lanes) * IL2CPP.il2cpp_class_array_element_size(IL2CPP.il2cpp_class_get_element_class(IL2CPP.il2cpp_object_get_class(lanes)));
        var arrays = IL2CPP.il2cpp_object_get_class(all.Pointer);
        for (var at = 0; at < bytes; at += IntPtr.Size)
        {
            var kinds = Marshal.ReadIntPtr(lanes, Head + at);
            if (kinds == IntPtr.Zero || IL2CPP.il2cpp_object_get_class(kinds) != arrays || (int)IL2CPP.il2cpp_array_length(kinds) < Kinds) continue;
            if (!open.TryGetValue(Marshal.ReadIntPtr(kinds, Head), out var ours)) continue;
            for (var i = 1; i < Kinds; i++)
            {
                var usual = Marshal.ReadIntPtr(kinds, Head + i * IntPtr.Size);
                if (usual == ours[i].Pointer) continue; // two states with the same array
                if (usual != ours[0].Pointer) throw new InvalidOperationException("The game has its own look for each kind of open note now.");
                Change(kinds, IntPtr.Add(kinds, Head + i * IntPtr.Size), ours[i].Pointer, all);
            }

            used.Add(ours[0].Pointer);
        }

        if (used.Count != open.Count) throw new InvalidOperationException($"The highway uses {used.Count} of its {open.Count} lists for open notes.");
        var more = new Il2CppReferenceArray<ColorableModelRenderer>(all.Concat(open.Values.SelectMany(three => three.Skip(1))).ToArray()); // the game draws what is in this one
        Change(_notes.Pointer, IntPtr.Add(config, PlaceOf(kind, "UniqueNoteModels")), more.Pointer, more);
        foreach (var three in open.Values) for (var i = 0; i < Kinds; i++) _renderers.Add((three[i], i));
    }

    private void Change(IntPtr owner, IntPtr at, IntPtr ours, object kept)
    {
        _changes.Add((owner, at, Marshal.ReadIntPtr(at), ours, kept));
        IL2CPP.il2cpp_gc_wbarrier_set_field(owner, at, ours);
    }

    /// <summary>What the game made a list from.</summary>
    private static ModelInfo? InfoOf(ColorableModelRenderer renderer)
    {
        var list = Marshal.ReadIntPtr(renderer.Pointer, (int)IL2CPP.il2cpp_field_get_offset(IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(renderer.Pointer), "_models")));
        if (list == IntPtr.Zero || IL2CPP.il2cpp_array_length(list) == 0) return null;
        var from = Marshal.ReadIntPtr(list, Head + PlaceOf(IL2CPP.il2cpp_class_get_element_class(IL2CPP.il2cpp_object_get_class(list)), "Info"));
        return from == IntPtr.Zero ? null : new ModelInfo(from);
    }

    private static int PlaceOf(IntPtr kind, string field)
    {
        var found = IL2CPP.il2cpp_class_get_field_from_name(kind, field);
        return found != IntPtr.Zero ? (int)IL2CPP.il2cpp_field_get_offset(found) - Boxed : throw new InvalidOperationException($"The game's notes have no '{field}'.");
    }
}
