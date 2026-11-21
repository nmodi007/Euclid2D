using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// Points: positions, distance, midpoint, linear interpolation, and the difference of two points
    /// as a vector.
    /// </summary>
    internal sealed class PointsSample : ISample
    {
        public string Name => "02-points";
        public string Title => "Points: distance, midpoint, interpolation";
        public string Caption => "A point is a position. B − A is the vector that carries A to B; the same vector drawn at the origin is still B − A.";
        public Point2D WorldMin => new Point2D(-6f, -4f);
        public Point2D WorldMax => new Point2D(8f, 5f);

        public void Draw(SampleContext ctx)
        {
            var a = new Point2D(-5f, -3f);
            var b = new Point2D(1f, 1f);

            // The segment AB, with its length from Point2D.DistanceTo.
            ctx.Segment(a, b, Palette.Muted, 2f);
            Point2D mid = Point2D.Midpoint(a, b);
            ctx.Label("|AB| = " + Format.Num(a.DistanceTo(b)), mid, Palette.Ink, -14f, 8f, SKTextAlign.Right);

            // Lerp walks from A (t = 0) to B (t = 1).
            foreach (float t in new[] { 0.25f, 0.75f })
            {
                Point2D p = Point2D.Lerp(a, b, t);
                ctx.Point(p, Palette.Teal, "t = " + Format.Num(t), 10f, -16f, radius: 4f);
            }

            ctx.Point(mid, Palette.Orange, "midpoint " + Format.Pt(mid), 10f, -16f);
            ctx.Point(a, Palette.Red, "A " + Format.Pt(a), 10f, -18f);
            ctx.Point(b, Palette.Red, "B " + Format.Pt(b), -10f, 8f);

            // Point − Point = Vector. A vector has no position, so draw it from the origin too.
            Vector2D v = b - a;
            ctx.Vector(Point2D.Origin, v, Palette.Blue, "v = B − A = " + Format.Vec(v), labelOnRight: true);

            // Point + Vector = Point: moving C by v.
            var c = new Point2D(-5f, 0f);
            Point2D cMoved = c + v;
            ctx.Vector(c, v, Palette.Purple, "C + v", width: 2f);
            ctx.Point(c, Palette.Purple, "C " + Format.Pt(c), -10f, 8f);
            ctx.Point(cMoved, Palette.Purple, "C + v = " + Format.Pt(cMoved), 10f, 6f);
        }
    }
}
