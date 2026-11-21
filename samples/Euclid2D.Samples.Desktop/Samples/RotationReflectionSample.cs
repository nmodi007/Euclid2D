using System;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Samples
{
    /// <summary>
    /// Rotation by an angle (radians, counter-clockwise) and reflection off a surface.
    /// </summary>
    internal sealed class RotationReflectionSample : ISample
    {
        public string Name => "06-rotation-reflection";
        public string Title => "Rotation and reflection";
        public string Caption => "Left: u.Rotate(k·π/6), positive angles counter-clockwise. Right: d.Reflect(n) bounces off a wall; the angle of incidence equals the angle of reflection.";
        public Point2D WorldMin => new Point2D(-4f, -4.5f);
        public Point2D WorldMax => new Point2D(14f, 4.5f);

        public void Draw(SampleContext ctx)
        {
            DrawRotationFan(ctx);
            DrawReflection(ctx);
        }

        private static void DrawRotationFan(SampleContext ctx)
        {
            Point2D o = Point2D.Origin;
            var u = new Vector2D(3f, 0f);
            string[] names = { "0", "π/6", "π/3", "π/2", "2π/3", "5π/6", "π", "7π/6", "4π/3", "3π/2", "5π/3", "11π/6" };

            for (int k = 0; k < 12; k++)
            {
                Vector2D r = u.Rotate(k * MathF.PI / 6f);
                SKColor color = k == 0 ? Palette.Blue : Palette.Teal.WithAlpha(180);
                ctx.Vector(o, r, color, width: k == 0 ? 3f : 2f);

                // Label just beyond the tip, along the same direction.
                Point2D labelAt = o + r * 1.17f;
                ctx.Label(names[k], labelAt, color, 0f, -5f, SKTextAlign.Center, small: true);
            }

            ctx.Arc(o, 1.2f, 0f, MathF.PI / 6f, Palette.Orange, 2.5f);
            ctx.Label("+π/6", o + Vector2D.FromAngle(MathF.PI / 12f) * 1.25f, Palette.Orange, 6f, -6f);
        }

        private static void DrawReflection(SampleContext ctx)
        {
            // A wall through H, tilted 20° counter-clockwise from +x.
            var hit = new Point2D(10f, -2f);
            Line2D wall = Line2D.FromPointAndAngle(hit, 20f * MathF.PI / 180f);
            Vector2D n = wall.Normal; // unit, left of the wall's direction (pointing up here)

            ctx.Segment(wall.GetPoint(-3.8f), wall.GetPoint(3.8f), Palette.Ink, 4f);
            ctx.Label("wall (Line2D)", wall.GetPoint(3.8f), Palette.Ink, -6f, -22f, SKTextAlign.Right);

            ctx.Line(new Line2D(hit, n), Palette.Muted, 1.2f, dashed: true);
            ctx.Vector(hit, n * 1.5f, Palette.Muted, "n", width: 2f, labelOnRight: true);

            var d = new Vector2D(3f, -3f);
            Vector2D r = d.Reflect(n);
            ctx.Vector(hit - d, d, Palette.Red, "incoming d " + Format.Vec(d), labelOnRight: false);
            ctx.Vector(hit, r, Palette.Green, "reflected " + Format.Vec(r), labelOnRight: true);

            // Equal angles on each side of the normal.
            Vector2D back = -d;
            float incidence = n.SignedAngleTo(back);
            float reflection = n.SignedAngleTo(r);
            ctx.Arc(hit, 0.9f, n.Angle, incidence, Palette.Red, 2f);
            ctx.Arc(hit, 1.05f, n.Angle, reflection, Palette.Green, 2f);
            ctx.Label(Format.Deg(MathF.Abs(incidence)), hit + Vector2D.FromAngle(n.Angle + 0.5f * incidence) * 1.4f, Palette.Red, 0f, -5f, SKTextAlign.Center);
            ctx.Label(Format.Deg(MathF.Abs(reflection)), hit + Vector2D.FromAngle(n.Angle + 0.5f * reflection) * 1.55f, Palette.Green, 0f, -5f, SKTextAlign.Center);
            ctx.Point(hit, Palette.Ink, "H", 8f, -20f, radius: 4f);
        }
    }
}
