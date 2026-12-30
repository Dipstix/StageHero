namespace StageHero.Looks;

/// <summary>Puts things back as they were.</summary>
public static class Undo
{
    /// <summary>Does every step, also when one before it fails, so that one thing that went wrong does not leave the others behind.</summary>
    /// <param name="failed">Gets what went wrong in each step that failed.</param>
    public static void All(IEnumerable<Action> steps, Action<Exception> failed)
    {
        foreach (var step in steps)
        {
            try { step(); }
            catch (Exception error) { failed(error); }
        }
    }
}
