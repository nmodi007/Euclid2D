using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// The dot product as projection: a · b = |a| |b| cos θ, and the projection of a onto b.
    /// </summary>
    internal sealed class DotProjectionSample : ISample
    {
        public string Name => "04-dot-projection";
        public string Title => "Dot product and projection";
        public string Caption => "proj_b(a) is the shadow of a on b. Its signed length is a · b / |b|; the dashed line (a − proj) is perpendicular to b.";
        public Point2D WorldMin => new Point2D(-1f, -1.5f);
        public Point2D WorldMax => new Point2D(8f, 5f);

        public void Draw(SampleContext ctx)
        {
            Point2D o = Point2D.Origin;
            var a = new Vector2D(2f, 4f);
            var b = new Vector2D(6f, 1f);

            Vector2D proj = a.ProjectOnto(b);
            Point2D foot = o + proj;
            float dot = Vector2D.Dot(a, b);
            float theta = a.AngleTo(b);

            // The rejection: from the tip of a straight down to b.
            ctx.Segment(o + a, foot, Palette.Muted, 1.5f, dashed: true);

            // A right-angle marker at the foot, built from b's direction and its perpendicular.
            Vector2D along = b.Normalize() * 0.3f;
            Vector2D up = along.PerpendicularLeft();
            ctx.Segment(foot - along, foot - along + up, Palette.Muted, 1.5f);
            ctx.Segment(foot - along + up, foot + up, Palette.Muted, 1.5f);

            // The angle from b to a, counter-clockwise.
            ctx.Arc(o, 1.1f, b.Angle, b.SignedAngleTo(a), Palette.Orange, 2f);
            Point2D thetaLabel = o + Vector2D.FromAngle(b.Angle + 0.5f * b.SignedAngleTo(a)) * 1.45f;
            ctx.Label("θ = " + Format.Deg(theta), thetaLabel, Palette.Orange, 0f, -5f);

            ctx.Vector(o, b, Palette.Blue, "b " + Format.Vec(b), labelOnRight: true);
            ctx.Vector(o, a, Palette.Red, "a " + Format.Vec(a));
            ctx.Vector(o, proj, Palette.Green, width: 5f);
            ctx.Label("proj_b(a)", foot, Palette.Green, 6f, -24f);

            Point2D notes = new Point2D(4.3f, 4.4f);
            ctx.Label("a · b = " + Format.Num(dot), notes, Palette.Ink);
            ctx.Label("|a| |b| cos θ = " + Format.Num(a.Magnitude * b.Magnitude * System.MathF.Cos(theta)), notes, Palette.Ink, 0f, -22f);
            ctx.Label("|proj| = a · b / |b| = " + Format.Num(dot / b.Magnitude), notes, Palette.Green, 0f, -44f);
        }
    }
}
