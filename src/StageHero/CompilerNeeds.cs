namespace System.Runtime.CompilerServices;

/// <summary>The compiler marks generic code with this. One of the game's libraries has a broken copy, which it would take otherwise.</summary>
[AttributeUsage(AttributeTargets.All)]
internal sealed class IsUnmanagedAttribute : Attribute
{
}
