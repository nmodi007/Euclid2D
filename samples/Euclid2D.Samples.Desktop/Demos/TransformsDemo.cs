using Euclid2D.Core;
using Euclid2D.Samples.Desktop.Animations;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Demos;

/// <summary>
/// Linear and affine maps on a grid: the plane is sheared, rotated, and finally given a full
/// translate-rotate-scale transform, all by interpolating <see cref="Matrix2D"/> elements. The basis
/// vectors î and ĵ, a unit circle (sampled by <see cref="Tessellation2D"/>), and an oriented
/// rectangle ride along. An inset morphs a square into a circle vertex by vertex.
/// </summary>
internal sealed class TransformsDemo : AnimatedScene
{
    private const int CircleSamples = 72;
    private const int MorphSamples = 48;

    private static readonly Matrix2D[] Keys =
    [
        Matrix2D.Identity,
        Matrix2D.CreateShear(1f, 0f),
        Matrix2D.CreateRotation(Math2D.Pi / 3f),
        Matrix2D.CreateTRS(new Vector2D(1f, 0.5f), -Math2D.Pi / 6f, new Vector2D(1.6f, 0.6f)),
        Matrix2D.Identity,
    ];

    private static readonly Clip[] Moves =
    [
        new(0.5f, 2f, Eases.InOut), new(3f, 2f, Eases.InOut), new(5.5f, 2f, Eases.InOut), new(8f, 1.6f, Eases.InOut),
    ];

    private static readonly OrientedRectangle2D Box = OrientedRectangle2D.FromAngle(new Point2D(1.6f, 1.4f), new Vector2D(1f, 0.5f), 0.3f);
    private static readonly Point2D MorphCenter = new(8.2f, 0f);
    private const float MorphRadius = 1.7f;

    private readonly Point2D[] _unitCircle = new Point2D[CircleSamples];
    private readonly Point2D[] _mapped = new Point2D[CircleSamples];
    private readonly Point2D[] _corners = new Point2D[4];
    private readonly Point2D[] _circle = new Point2D[MorphSamples];
    private readonly Point2D[] _square = new Point2D[MorphSamples];
    private readonly Point2D[] _morph = new Point2D[MorphSamples];

    public TransformsDemo()
    {
        Tessellation2D.TrySampleCircle(new Circle2D(Point2D.Origin, 1f), CircleSamples, _unitCircle, out _);

        // Circle and square vertices matched by angle: each square vertex is the circle vertex
        // pushed out along its ray to the square's boundary.
        Tessellation2D.TrySampleCircle(new Circle2D(MorphCenter, MorphRadius), MorphSamples, _circle, out _);
        for (int i = 0; i < MorphSamples; i++)
        {
            Vector2D offset = _circle[i] - MorphCenter;
            float stretch = MorphRadius / MathF.Max(MathF.Abs(offset.X), MathF.Abs(offset.Y));
            _square[i] = MorphCenter + offset * stretch * 0.85f;
        }
    }

    public override string Id => "transforms";
    public override string Title => "Affine transforms: shear, rotation, TRS — and a vertex morph";
    public override string Caption => "The blue grid, basis vectors î ĵ, unit circle and box are mapped by M(t), an element-wise blend of Matrix2D keyframes. Right: square ↔ circle morph.";
    public override float Duration => 10f;

    public override Rectangle2D CameraBounds(float t) => new(new Point2D(-6f, -4.8f), new Point2D(10.5f, 5f));

    private static Matrix2D TransformAt(float t)
    {
        for (int i = 0; i < Moves.Length; i++)
        {
            if (t < Moves[i].End)
            {
                return Moves[i].Lerp(Keys[i], Keys[i + 1], t);
            }
        }

        return Keys[^1];
    }

    public override void Draw(SampleContext ctx, float t)
    {
        Matrix2D m = TransformAt(t);

        // The transformed grid.
        for (int i = -4; i <= 4; i++)
        {
            byte alpha = (byte)(i == 0 ? 200 : 90);
            ctx.Segment(m.TransformPoint(new Point2D(i, -4f)), m.TransformPoint(new Point2D(i, 4f)), Palette.Blue.WithAlpha(alpha), i == 0 ? 2f : 1.2f);
            ctx.Segment(m.TransformPoint(new Point2D(-4f, i)), m.TransformPoint(new Point2D(4f, i)), Palette.Blue.WithAlpha(alpha), i == 0 ? 2f : 1.2f);
        }

        // The unit circle becomes an ellipse.
        for (int i = 0; i < CircleSamples; i++)
        {
            _mapped[i] = m.TransformPoint(_unitCircle[i]);
        }

        ctx.Polyline(_mapped, closed: true, Palette.Orange, 2.5f);

        // An oriented rectangle, mapped corner by corner (affine maps keep it a parallelogram).
        Box.GetCorners(_corners);
        for (int i = 0; i < 4; i++)
        {
            _corners[i] = m.TransformPoint(_corners[i]);
        }

        ctx.FillPolygon(Palette.Purple.WithAlpha(40), _corners);
        ctx.Polyline(_corners, closed: true, Palette.Purple, 2f);

        // Basis vectors: the columns of M.
        Point2D origin = m.TransformPoint(Point2D.Origin);
        ctx.Vector(origin, m.TransformVector(Vector2D.UnitX), Palette.Green, "î", width: 3.5f);
        ctx.Vector(origin, m.TransformVector(Vector2D.UnitY), Palette.Red, "ĵ", width: 3.5f, labelOnRight: true);

        // The matrix itself.
        var corner = new Point2D(-5.8f, 4.6f);
        ctx.Label("M = | " + Format.Num(m.M11) + "  " + Format.Num(m.M12) + "  " + Format.Num(m.M13) + " |", corner, Palette.Ink, 0f, -18f);
        ctx.Label("      | " + Format.Num(m.M21) + "  " + Format.Num(m.M22) + "  " + Format.Num(m.M23) + " |", corner, Palette.Ink, 0f, -38f);
        ctx.Label("det M = " + Format.Num(m.Determinant) + "  (area scale)", corner, Palette.Muted, 0f, -60f, small: true);

        // Square ↔ circle morph, two round trips.
        float p = Eases.ThereAndBack(t % 5f / 5f);
        for (int i = 0; i < MorphSamples; i++)
        {
            _morph[i] = Point2D.Lerp(_square[i], _circle[i], p);
        }

        ctx.FillPolygon(Palette.Teal.WithAlpha(40), _morph);
        ctx.Polyline(_morph, closed: true, Palette.Teal, 2.5f);
        for (int i = 0; i < MorphSamples; i += 4)
        {
            ctx.Point(_morph[i], Palette.Teal, radius: 2.5f);
        }

        ctx.Label("Tessellation2D morph", MorphCenter + new Vector2D(0f, -MorphRadius - 0.4f), Palette.Teal, 0f, -12f, SKTextAlign.Center, small: true);
    }
}
