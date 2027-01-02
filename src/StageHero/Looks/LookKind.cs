namespace StageHero.Looks;

/// <summary>What a look changes. The player can wear one of each.</summary>
public enum LookKind
{
    /// <summary>The floor that the notes come over.</summary>
    Lane,

    /// <summary>The notes themselves.</summary>
    Notes,

    /// <summary>What happens while Stage Power is on.</summary>
    Power,

    /// <summary>What burns at the frets during a long streak.</summary>
    Fire,
}
