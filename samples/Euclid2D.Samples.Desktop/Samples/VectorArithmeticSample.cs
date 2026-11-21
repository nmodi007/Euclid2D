using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// Vector arithmetic: addition tip-to-tail (the parallelogram rule), subtraction, and scalar
    /// multiplication.
    /// </summary>
    internal sealed class VectorArithmeticSample : ISample
    {
        public string Name => "03-vector-arithmetic";
        public string Title => "Vector arithmetic: a + b, a − b, k·u";
        public string Caption => "Add tip-to-tail (either order gives the same diagonal). a − b runs from the tip of b to the tip of a. k scales length; k < 0 reverses.";
        public Point2D WorldMin => new Point2D(-1f, -6.5f);
        public Point2D WorldMax => new Point2D(14f, 5f);

        public void Draw(SampleContext ctx)
        {
            var a = new Vector2D(4f, 1f);
            var b = new Vector2D(1f, 3f);

            // ---- Addition at the origin ----
            Point2D o = Point2D.Origin;
            ctx.FillPolygon(Palette.Green.WithAlpha(28), o, o + a, o + a + b, o + b);
            ctx.Vector(o + a, b, Palette.Blue.WithAlpha(110), width: 2f);
            ctx.Vector(o + b, a, Palette.Red.WithAlpha(110), width: 2f);
            ctx.Vector(o, a, Palette.Red, "a " + Format.Vec(a), labelOnRight: true);
            ctx.Vector(o, b, Palette.Blue, "b");
            ctx.Vector(o, a + b, Palette.Green, "a + b = " + Format.Vec(a + b), width: 3.5f);

            // ---- Subtraction, drawn from (8, 0) ----
            var o2 = new Point2D(8f, 0f);
            ctx.Vector(o2, a, Palette.Red, "a", labelOnRight: true);
            ctx.Vector(o2, b, Palette.Blue, "b");
            ctx.Vector(o2 + b, a - b, Palette.Purple, "a − b = " + Format.Vec(a - b), width: 3.5f);
            ctx.Label("b + (a − b) = a", o2 + new Vector2D(2.5f, 3.6f), Palette.Muted);

            // ---- Scalar multiples of u, one per row ----
            var u = new Vector2D(2f, 0f);
            float[] scales = { 0.5f, 1f, 2f, -1f };
            for (int i = 0; i < scales.Length; i++)
            {
                var start = new Point2D(8f, -2.5f - i);
                ctx.Vector(start, u * scales[i], scales[i] < 0f ? Palette.Orange : Palette.Teal, width: 2.5f);
                ctx.Label(Format.Num(scales[i]) + " u", new Point2D(12.6f, start.Y), Palette.Ink, 0f, -5f);
                ctx.Point(start, Palette.Ink, radius: 3f);
            }

            ctx.Label("u = " + Format.Vec(u) + ",  |k·u| = |k|·|u|", new Point2D(8f, -6.4f), Palette.Muted);
        }
    }
}
