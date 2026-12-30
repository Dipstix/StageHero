using System.Numerics;
using StageHero.Figures;
using StageHero.Look;

namespace StageHero.Shop;

/// <summary>
/// Paints a guitar that turns around its neck, in the size of a <see cref="LaneFrame"/>. Like that one it does not need the game, so it can be
/// done on any thread. It keeps what it needs for a picture, so it can only make one at a time.
/// </summary>
public sealed class GuitarFrame
{
    /// <summary>How long one turn takes, in seconds. The front stays for long, and the back passes quickly.</summary>
    public const double Turn = 12;

    private const double Lingers = 0.85; // how much slower than on average it is at the front, and how much faster at the back

    private const int Fine = 2; // each point is the middle of so many, across and up
    private const int Width = LaneFrame.Width * Fine, Height = LaneFrame.Height * Fine;
    private const float EyeFrom = 5; // in metres

    // Towards the light, and to what is halfway between that and the eye.
    private static readonly Vector3 Light = Vector3.Normalize(new Vector3(0.35f, 0.6f, 0.75f)), Shine = Vector3.Normalize(Light + Vector3.UnitZ);

    private readonly GuitarShape _guitar;
    private readonly PicturePixels _color;
    private readonly PicturePixels _glow;
    private readonly Vector3 _middle;
    private readonly float _scale;
    private readonly Vector3[] _places; // on the picture, with how near they are
    private readonly Vector3[] _normals;
    private readonly float[] _near = new float[Width * Height];
    private readonly int[] _corners = new int[Width * Height]; // where the triangle begins that is seen there

    /// <param name="color">The picture of its colours.</param>
    /// <param name="glow">The picture of what shines by itself.</param>
    public GuitarFrame(GuitarShape guitar, PicturePixels color, PicturePixels glow)
    {
        (_guitar, _color, _glow) = (guitar, color, glow);
        (_places, _normals) = (new Vector3[guitar.Places.Length], new Vector3[guitar.Places.Length]);
        var (low, high) = (guitar.Places.Aggregate(Vector3.Min), guitar.Places.Aggregate(Vector3.Max));
        _middle = (low + high) / 2;
        var around = guitar.Places.Max(place => new Vector2(place.Y - _middle.Y, place.Z - _middle.Z).Length());
        _scale = Math.Min(0.94f * Width / (high.X - low.X), 0.92f * Height / (2 * around));
    }

    /// <param name="seconds">Since it was seen from the front.</param>
    /// <param name="pixels">Gets red, green, blue and alpha of each point, with the lowest row first. Around the guitar there is nothing.</param>
    public void Draw(double seconds, byte[] pixels)
    {
        var part = 2 * Math.PI * seconds / Turn;
        PlacePoints(Matrix4x4.CreateRotationX((float)(part - Lingers * Math.Sin(part))));
        Array.Clear(_near);
        for (var corner = 0; corner < _guitar.Corners.Length; corner += 3) Cover(corner);
        for (var row = 0; row < LaneFrame.Height; row++)
        for (var column = 0; column < LaneFrame.Width; column++) Paint(column, row, pixels);
    }

    /// <summary>Seen from the front, the instrument has its head on the right.</summary>
    private void PlacePoints(Matrix4x4 turn)
    {
        for (var i = 0; i < _places.Length; i++)
        {
            var place = Vector3.Transform(_guitar.Places[i] - _middle, turn);
            var near = EyeFrom / (EyeFrom - place.Z);
            _places[i] = new Vector3(Width / 2f - place.X * _scale * near, Height / 2f + place.Y * _scale * near, near);
            var normal = Vector3.TransformNormal(_guitar.Normals[i], turn);
            _normals[i] = new Vector3(-normal.X, normal.Y, normal.Z);
        }
    }

    /// <summary>Notes everywhere on a triangle that it is the nearest one so far.</summary>
    private void Cover(int corner)
    {
        var (a, b, c) = CornersOf(corner);
        var size = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (Math.Abs(size) < 1e-6f) return;
        var (left, right) = ((int)Math.Max(0, Math.Min(a.X, Math.Min(b.X, c.X))), (int)Math.Min(Width - 1, Math.Max(a.X, Math.Max(b.X, c.X))));
        var (low, high) = ((int)Math.Max(0, Math.Min(a.Y, Math.Min(b.Y, c.Y))), (int)Math.Min(Height - 1, Math.Max(a.Y, Math.Max(b.Y, c.Y))));
        var (stepB, stepC) = ((c.Y - a.Y) / size, (a.Y - b.Y) / size);
        for (var y = low; y <= high; y++)
        {
            var (ofB, ofC) = Shares(a, b, c, size, left, y);
            for (var (x, at) = (left, y * Width + left); x <= right; x++, at++, ofB += stepB, ofC += stepC)
            {
                if (ofB < 0 || ofC < 0 || ofB + ofC > 1) continue;
                var near = a.Z + (b.Z - a.Z) * ofB + (c.Z - a.Z) * ofC;
                if (near > _near[at]) (_near[at], _corners[at]) = (near, corner);
            }
        }
    }

    private void Paint(int column, int row, byte[] pixels)
    {
        var (sum, count, last, color) = (Vector3.Zero, 0, -1, Vector3.Zero);
        for (var y = row * Fine; y < (row + 1) * Fine; y++)
        for (var x = column * Fine; x < (column + 1) * Fine; x++)
        {
            if (_near[y * Width + x] <= 0) continue;
            var corner = _corners[y * Width + x];
            if (corner != last) (last, color) = (corner, ColorAt(corner, x, y)); // within one triangle it hardly changes
            sum += color;
            count++;
        }

        var at = (row * LaneFrame.Width + column) * 4;
        if (count > 0) sum = Vector3.Min(sum / count, new Vector3(255));
        (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = ((byte)sum.X, (byte)sum.Y, (byte)sum.Z, (byte)(255 * count / (Fine * Fine)));
    }

    private Vector3 ColorAt(int corner, int x, int y)
    {
        var (a, b, c) = CornersOf(corner);
        var (ofB, ofC) = Shares(a, b, c, (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X), x, y);
        var ofA = 1 - ofB - ofC;
        var (i, j, k) = (_guitar.Corners[corner], _guitar.Corners[corner + 1], _guitar.Corners[corner + 2]);
        var dot = _guitar.TexturePlaces[i] * ofA + _guitar.TexturePlaces[j] * ofB + _guitar.TexturePlaces[k] * ofC;
        var normal = Vector3.Normalize(_normals[i] * ofA + _normals[j] * ofB + _normals[k] * ofC);
        var shine = Math.Max(0, Vector3.Dot(normal, Shine));
        shine *= shine;
        shine *= shine;
        shine *= shine;
        var light = 0.4f + 0.82f * Math.Max(0, Vector3.Dot(normal, Light)) + 0.2f * Math.Max(0, -normal.Y);
        return Read(_color, dot) * light + new Vector3(70 * shine * shine) + Read(_glow, dot);
    }

    private (Vector3 A, Vector3 B, Vector3 C) CornersOf(int corner) => (_places[_guitar.Corners[corner]], _places[_guitar.Corners[corner + 1]], _places[_guitar.Corners[corner + 2]]);

    /// <summary>How much of the second and of the third corner there is in the middle of a point.</summary>
    private static (float OfB, float OfC) Shares(Vector3 a, Vector3 b, Vector3 c, float size, int x, int y)
    {
        var (right, up) = (x + 0.5f - a.X, y + 0.5f - a.Y);
        return ((right * (c.Y - a.Y) - up * (c.X - a.X)) / size, ((b.X - a.X) * up - (b.Y - a.Y) * right) / size);
    }

    private static Vector3 Read(PicturePixels picture, Vector2 dot)
    {
        var (x, y) = (Math.Clamp(dot.X * picture.Width - 0.5f, 0, picture.Width - 1.001f), Math.Clamp(dot.Y * picture.Height - 0.5f, 0, picture.Height - 1.001f));
        var (left, low) = ((int)x, (int)y);
        var at = (low * picture.Width + left) * 4;
        return Vector3.Lerp(Vector3.Lerp(Dot(at), Dot(at + 4), x - left), Vector3.Lerp(Dot(at + picture.Width * 4), Dot(at + picture.Width * 4 + 4), x - left), y - low);

        Vector3 Dot(int from) => new(picture.Bytes[from], picture.Bytes[from + 1], picture.Bytes[from + 2]);
    }
}
