namespace StageHero.Looks;

/// <summary>How the lane gets its light while Stage Power is on.</summary>
public enum PulseBy
{
    /// <summary>With the game's own colour for the lane, or with other pictures if this version of the game does not have that.</summary>
    Auto,

    /// <summary>Only with the game's own colour for the lane.</summary>
    Tint,

    /// <summary>Only with other pictures.</summary>
    Picture,

    /// <summary>In turns, one for each time that Stage Power goes on.</summary>
    Both,
}
