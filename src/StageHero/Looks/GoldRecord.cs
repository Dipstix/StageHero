using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Goldie's records, so big that only a part of each fits on the lane: golden grooves that turn, a broad shine, and a piece of the label.</summary>
internal static class GoldRecord
{
    private const double Length = LaneArt.Length;
    private const double Size = 8.95;
    private const double Label = 2.75;

    public static Paint At(double across, double along)
    {
        // One lies on the right and the next on the left.
        var isRight = Math.Abs(Around(along - Length / 4)) < Length / 4;
        var (x, y) = (isRight ? 3.3 - across : across + 3.3, Around(along - (isRight ? Length / 4 : Length * 3 / 4)));
        var away = Math.Sqrt(x * x + y * y);
        var velvet = new Paint(26, 15, 24).Lighter((Stains(across, along, 0.7, 1.4, Length, 151) - 0.5) * 12);
        if (away > Size + 0.3) return velvet;

        // The shine of a record is two wedges that meet in its middle.
        var turn = Math.Atan2(y, x);
        var shine = Math.Pow(Math.Abs(Math.Cos(turn * 1.5 - 0.35)), 5) + 0.45 * Math.Pow(Math.Abs(Math.Cos(turn * 1.5 + 0.75)), 14);
        var groove = Math.Sin(away * 2 * Math.PI / 0.24) * 0.13 + (Spots(away, 0.5, 0.09, 1, 1, 152) - 0.5) * 0.3;
        var gap = Line(Math.Abs(away - 4.3), 0.13, 0.03) + Line(Math.Abs(away - 5.9), 0.13, 0.03) + Line(Math.Abs(away - 7.3), 0.13, 0.03); // between two songs
        var light = Math.Clamp(0.36 + groove * (0.55 + shine) + 0.72 * shine - 0.24 * gap, 0.1, 1.05);
        var gold = new Paint(20, 13, 6).Under(new Paint(114, 88, 37), light);
        if (away < Label + 0.3) gold = gold.Under(new Paint(22, 15, 8), Step(Label + 0.28, Label + 0.2, away));

        if (away < Label + 0.05)
        {
            var paper = new Paint(82, 22, 34).Lighter((Stains(across, along, 0.5, 0.7, Length, 153) - 0.5) * 12);
            paper = paper.Under(new Paint(122, 100, 52), Line(Math.Abs(away - 2.45), 0.09) + Line(Math.Abs(away - 1.45), 0.07));
            gold = gold.Under(paper, Step(Label + 0.02, Label - 0.02, away));
        }

        return velvet.Under(gold, Step(Size + 0.03, Size - 0.03, away));
    }
}
