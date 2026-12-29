using System.Numerics;

namespace StageHero.Figures;

/// <summary>
/// Works out how the bones of a model lie in one of the game's people while they are at rest. Those are in one piece or in
/// several, each piece has axes of its own, and many do without a bone or two, such as the toes.
/// </summary>
/// <remarks>The matrices are for a row before them, as usual in System.Numerics: the first step of a product comes first.</remarks>
public static class Skeleton
{
    /// <param name="names">The bones that the model needs.</param>
    /// <param name="modelBones">For each of them, from its own axes to those of the model.</param>
    /// <param name="pieces">For each bone of each piece of the body, from the axes of that piece to those of the bone. The first piece is the main one.</param>
    /// <returns>For each bone of the model, from the axes of the first piece to those of the bone.</returns>
    public static Matrix4x4[] AtRest(IReadOnlyList<string> names, IReadOnlyList<Matrix4x4> modelBones, IEnumerable<IReadOnlyDictionary<string, Matrix4x4>> pieces)
    {
        var found = new Dictionary<string, Matrix4x4>();
        foreach (var piece in pieces)
        {
            // A bone that is in both says how the axes of this piece lie.
            var toPiece = Matrix4x4.Identity;
            if (found.Count > 0)
            {
                if (piece.Keys.FirstOrDefault(found.ContainsKey) is not { } shared) continue;
                toPiece = found[shared] * Inverse(piece[shared]);
            }

            foreach (var (name, atRest) in piece) found.TryAdd(name, toPiece * atRest);
        }

        // A bone that the body does without is as far from the nearest other one as in the model.
        var known = Enumerable.Range(0, names.Count).Where(i => found.ContainsKey(names[i])).ToList();
        if (known.Count == 0) throw new InvalidOperationException("The body has none of the bones.");
        return names.Select((name, i) =>
        {
            if (found.TryGetValue(name, out var atRest)) return atRest;
            var near = known.OrderBy(other => Vector3.DistanceSquared(modelBones[other].Translation, modelBones[i].Translation)).First();
            return found[names[near]] * modelBones[near] * Inverse(modelBones[i]);
        }).ToArray();
    }

    private static Matrix4x4 Inverse(Matrix4x4 matrix) => Matrix4x4.Invert(matrix, out var inverse) ? inverse : throw new InvalidOperationException("A bone is flat.");
}
