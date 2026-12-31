using Xunit;

namespace StageHero.Tests;

/// <summary>Tests that wait for another thread or have a time limit. They run after all others, which keep every core busy.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Alone
{
    public const string Name = "Alone";
}
