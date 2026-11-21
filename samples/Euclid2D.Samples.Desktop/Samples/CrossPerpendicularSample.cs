using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// The 2D cross product: its sign tells left turn from right turn, and its magnitude is the area
    /// of the parallelogram the two vectors span. Also the left and right perpendiculars.
    /// </summary>
    internal sealed class CrossPerpendicularSample : ISample
    {
        public string Name => "05-cross-perpendicular";
        public string Title => "Cross product and perpendiculars";
        public string Caption => "cross(v, w) = vx·wy − vy·wx. Positive: w is counter-clockwise (left) of v. Its size is the shaded parallelogram's area.";
        public Point2D WorldMin => new Point2D(-2f, -5f);
        public Point2D WorldMax => new Point2D(14f, 5f);

        public void Draw(SampleContext ctx)
        {
            var v = new Vector2D(4f, 1f);

            // ---- Perpendiculars at the origin ----
            Point2D o = Point2D.Origin;
            ctx.Vector(o, v.PerpendicularLeft(), Palette.Green, "left perp " + Format.Vec(v.PerpendicularLeft()));
            ctx.Vector(o, v.PerpendicularRight(), Palette.Orange, "right perp " + Format.Vec(v.PerpendicularRight()), labelOnRight: true);
            ctx.Vector(o, v, Palette.Blue, "v " + Format.Vec(v), labelOnRight: true);
            ctx.Label("rotate v by +90° (CCW) → left", new Point2D(-1.8f, -4.6f), Palette.Muted);

            // ---- Turn direction and area, drawn from (8, 0) ----
            var o2 = new Point2D(8f, 0f);
            var left = new Vector2D(1f, 3f);
            var right = new Vector2D(2.5f, -2.5f);

            ctx.FillPolygon(Palette.Red.WithAlpha(30), o2, o2 + v, o2 + v + left, o2 + left);
            ctx.FillPolygon(Palette.Purple.WithAlpha(30), o2, o2 + v, o2 + v + right, o2 + right);

            ctx.Vector(o2, left, Palette.Red, "w1");
            ctx.Vector(o2, right, Palette.Purple, "w2", labelOnRight: true);
            ctx.Vector(o2, v, Palette.Blue, "v");

            float crossLeft = Vector2D.Cross(v, left);
            float crossRight = Vector2D.Cross(v, right);
            ctx.Label("cross(v, w1) = " + Format.Num(crossLeft) + "  > 0, left turn", o2 + new Vector2D(-1.5f, 4.4f), Palette.Red);
            ctx.Label("cross(v, w2) = " + Format.Num(crossRight) + "  < 0, right turn", o2 + new Vector2D(-1.5f, -4.6f), Palette.Purple);
        }
    }
}
