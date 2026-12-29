using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using RebirthCommon.Lists;
using RebirthCommon.Parsing;

namespace StageHero.Loader;

/// <summary>
/// Reads and writes plain values in the game's lists and arrays. The generated libraries get those wrong, so they are laid out by
/// hand here. The places of the fields come from the game itself, so they stay right after an update.
/// </summary>
internal static unsafe class GameMemory
{
    private const int StaticField = 0x10;

    private static readonly int ObjectHeader = IntPtr.Size * 2;
    private static readonly int ArrayHeader = IntPtr.Size * 4;
    private static readonly ConcurrentDictionary<IntPtr, Layout> Layouts = new();

    private sealed record Layout(int Size, IReadOnlyDictionary<string, int> Fields, IReadOnlyList<int> References);

    public static IntPtr ClassOf<T>() => Il2CppClassPointerStore<T>.NativeClassPtr;

    public static int SizeOf(IntPtr type) => LayoutOf(type).Size;

    public static int OffsetOf(IntPtr type, string field) =>
        LayoutOf(type).Fields.TryGetValue(field, out var offset) ? offset : throw new MissingFieldException($"The game has no field '{field}' any more.");

    public static Microseconds Time(long time) => *(Microseconds*)&time;

    /// <summary>A new object of a value type, with its fields still empty.</summary>
    public static byte* NewBox(IntPtr type, out IntPtr box)
    {
        box = IL2CPP.il2cpp_object_new(type);
        return (byte*)IL2CPP.il2cpp_object_unbox(box);
    }

    public static Il2CppSystem.Nullable<T> Optional<T>(T value) where T : unmanaged
    {
        var type = ClassOf<Il2CppSystem.Nullable<T>>();
        var data = NewBox(type, out var box);
        *(bool*)(data + OffsetOf(type, "hasValue")) = true;
        *(T*)(data + OffsetOf(type, "value")) = value;
        return new(box);
    }

    /// <summary>Adds pairs to a list of the game's.</summary>
    public static void AddPairs<TPair, TFirst, TSecond>(NativeList<TPair> list, IReadOnlyList<(TFirst First, TSecond Second)> pairs)
        where TPair : Il2CppObjectBase, new() where TFirst : unmanaged where TSecond : unmanaged
    {
        if (pairs.Count == 0) return;
        var type = ClassOf<TPair>();
        var size = SizeOf(type);
        var (first, second) = (OffsetOf(type, "Item1"), OffsetOf(type, "Item2"));
        var data = (byte*)NativeMemory.AllocZeroed((nuint)pairs.Count, (nuint)size);
        try
        {
            for (var i = 0; i < pairs.Count; i++)
            {
                *(TFirst*)(data + (nint)i * size + first) = pairs[i].First;
                *(TSecond*)(data + (nint)i * size + second) = pairs[i].Second;
            }

#pragma warning disable CS8500 // only the address counts, not what C# thinks is there
            list.AddRange((TPair*)data, pairs.Count);
#pragma warning restore CS8500
        }
        finally { NativeMemory.Free(data); }
    }

    /// <summary>An array of a value type that has texts or other objects in it. The game has to be told about each of those.</summary>
    public static IntPtr NewArray(IntPtr type, IReadOnlyList<Il2CppObjectBase> boxes)
    {
        var layout = LayoutOf(type);
        var array = IL2CPP.il2cpp_array_new(type, (ulong)boxes.Count);
        for (var i = 0; i < boxes.Count; i++)
        {
            var from = (byte*)IL2CPP.il2cpp_object_unbox(IL2CPP.Il2CppObjectBaseToPtrNotNull(boxes[i]));
            var to = (byte*)array + ArrayHeader + i * layout.Size;
            Buffer.MemoryCopy(from, to, layout.Size, layout.Size);
            foreach (var place in layout.References) IL2CPP.il2cpp_gc_wbarrier_set_field(array, (IntPtr)(to + place), *(IntPtr*)(to + place));
        }

        return array;
    }

    /// <summary>Throws if the game no longer has what <see cref="ReferenceIn{T}"/> needs.</summary>
    public static void CheckLists<T>(string field)
    {
        OffsetOf(ClassOf<Il2CppSystem.Collections.Generic.List<T>>(), "_items");
        OffsetOf(ClassOf<T>(), field);
    }

    /// <summary>The object that a field of a plain value in a list points to.</summary>
    public static IntPtr ReferenceIn<T>(Il2CppSystem.Collections.Generic.List<T> list, int index, string field)
    {
        var pointer = IL2CPP.Il2CppObjectBaseToPtrNotNull(list);
        var items = *(byte**)FieldOf(pointer, IL2CPP.il2cpp_object_get_class(pointer), "_items");
        var type = ClassOf<T>();
        return *(IntPtr*)(items + ArrayHeader + index * SizeOf(type) + OffsetOf(type, field));
    }

    /// <summary>Points a field of an object to another object.</summary>
    public static void SetReference(IntPtr owner, IntPtr place, IntPtr value) => IL2CPP.il2cpp_gc_wbarrier_set_field(owner, place, value);

    /// <summary>Where a field of a normal object is.</summary>
    public static IntPtr FieldOf(IntPtr instance, IntPtr type, string field) => instance + ObjectHeader + OffsetOf(type, field);

    private static Layout LayoutOf(IntPtr type) => Layouts.GetOrAdd(type, static type =>
    {
        uint align = 0;
        var fields = new Dictionary<string, int>();
        var references = new List<int>();
        var next = IntPtr.Zero;
        for (var field = IL2CPP.il2cpp_class_get_fields(type, ref next); field != IntPtr.Zero; field = IL2CPP.il2cpp_class_get_fields(type, ref next))
        {
            if ((IL2CPP.il2cpp_field_get_flags(field) & StaticField) != 0) continue;
            var offset = (int)IL2CPP.il2cpp_field_get_offset(field) - ObjectHeader;
            fields[Marshal.PtrToStringAnsi(IL2CPP.il2cpp_field_get_name(field))!] = offset;
            if (IsReference(IL2CPP.il2cpp_field_get_type(field))) references.Add(offset);
        }

        return new(IL2CPP.il2cpp_class_value_size(type, ref align), fields, references);
    });

    private static bool IsReference(IntPtr type) => IL2CPP.il2cpp_type_get_type(type) switch
    {
        0x0E or 0x12 or 0x14 or 0x1C or 0x1D => true, // a text, a class, an array, an object, or a simple array
        0x15 => !IL2CPP.il2cpp_class_is_valuetype(IL2CPP.il2cpp_class_from_type(type)), // something generic
        _ => false,
    };
}
