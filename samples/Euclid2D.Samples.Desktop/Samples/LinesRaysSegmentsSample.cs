using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// The linear primitives: an infinite <see cref="Line2D"/>, a <see cref="Ray2D"/> and a
    /// <see cref="LineSegment2D"/>, with closest-point queries and which side of the line points lie on.
    /// </summary>
    internal sealed class LinesRaysSegmentsSample : ISample
    {
        public string Name => "07-lines-rays-segments";
        public string Title => "Lines, rays and segments";
        public string Caption => "Closest point from P to each: the line projects freely, the ray clamps at its origin, the segment clamps at its ends. Dots show L.SideOf: blue left, orange right.";
        public Point2D WorldMin => new Point2D(-7f, -5f);
        public Point2D WorldMax => new Point2D(8f, 5f);

        public void Draw(SampleContext ctx)
        {
            Line2D line = Line2D.FromPoints(new Point2D(-6f, -3f), new Point2D(6f, 2f));
            Ray2D ray = Ray2D.FromPointAndAngle(new Point2D(-5f, 3.5f), -10f * System.MathF.PI / 180f);
            var segment = new LineSegment2D(new Point2D(2f, -4.5f), new Point2D(7f, -2f));
            var p = new Point2D(-1f, -2.5f);

            // Half-planes: classify every grid point against the line.
            for (int x = -7; x <= 8; x++)
            {
                for (int y = -5; y <= 5; y++)
                {
                    var q = new Point2D(x, y);
                    LineSide side = line.SideOf(q);
                    SKColor color = side switch
                    {
                        LineSide.Left => Palette.Blue.WithAlpha(90),
                        LineSide.Right => Palette.Orange.WithAlpha(110),
                        _ => Palette.Ink,
                    };
                    ctx.Point(q, color, radius: 2.5f);
                }
            }

            // The three primitives.
            ctx.Line(line, Palette.Blue, 2.5f);
            ctx.Vector(line.Origin, line.Normal * 1.2f, Palette.Blue, "Normal (left)", width: 2f);
            ctx.Label("line L (Line2D)", line.GetPoint(11f), Palette.Blue, 0f, 12f, SKTextAlign.Right);

            ctx.Ray(ray, Palette.Purple, 2.5f);
            ctx.Point(ray.Origin, Palette.Purple, "ray origin (Ray2D)", 0f, 12f);

            ctx.Segment(segment, Palette.Teal, 3.5f);
            ctx.Point(segment.Start, Palette.Teal, radius: 4f);
            ctx.Point(segment.End, Palette.Teal, "segment (LineSegment2D)", -10f, 10f, radius: 4f);

            // Closest points from P, with distances.
            Point2D onLine = line.ClosestPoint(p);
            Point2D onRay = ray.ClosestPoint(p);
            Point2D onSegment = segment.ClosestPoint(p);

            ctx.Segment(p, onLine, Palette.Blue, 1.5f, dashed: true);
            ctx.Segment(p, onRay, Palette.Purple, 1.5f, dashed: true);
            ctx.Segment(p, onSegment, Palette.Teal, 1.5f, dashed: true);

            ctx.Point(onLine, Palette.Blue, Format.Num(line.DistanceTo(p)), 8f, 6f, radius: 4f);
            ctx.Point(onRay, Palette.Purple, Format.Num(ray.DistanceTo(p)), 8f, 6f, radius: 4f);
            ctx.Point(onSegment, Palette.Teal, Format.Num(segment.DistanceTo(p)) + " (clamped to start)", 8f, -18f, radius: 4f);

            ctx.Point(p, Palette.Red, "P", -10f, -6f, radius: 6f);
            ctx.Label(
                "L.SignedDistance(P) = " + Format.Num(line.SignedDistance(p)) + "  →  " + line.SideOf(p),
                new Point2D(-6.8f, -4.7f), Palette.Red);
        }
    }
}
