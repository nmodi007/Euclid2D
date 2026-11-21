using System;
using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>
    /// Thin, sample-only wrappers around <see cref="SkiaDraw"/> that pick paints from the
    /// <see cref="Palette"/>, so each scene reads as geometry rather than paint setup.
    /// </summary>
    /// <remarks>
    /// Every method expects the canvas to be inside a <see cref="SkiaWorldScope"/> for
    /// <see cref="Viewport"/>. Positions are world coordinates (y-up); widths, radii and label
    /// offsets are pixels, with label offsets positive to the right and upward.
    /// <see cref="MinimalExample"/> shows the same adapter calls without these wrappers.
    /// </remarks>
    internal sealed class SampleContext
    {
        private readonly SkiaViewport _viewport;

        public SampleContext(SKCanvas canvas, in SkiaViewport viewport, Palette palette)
        {
            Canvas = canvas;
            _viewport = viewport;
            Palette = palette;
        }

        /// <summary>The canvas, in world coordinates.</summary>
        public SKCanvas Canvas { get; }

        /// <summary>The viewport the world scope was pushed for.</summary>
        public SkiaViewport Viewport => _viewport;

        /// <summary>The shared paints and fonts.</summary>
        public Palette Palette { get; }

        /// <summary>Draws a filled point marker, optionally with a label beside it.</summary>
        public void Point(Point2D p, SKColor color, string? label = null, float dx = 9f, float dy = 7f, float radius = 5f)
        {
            Palette.Fill.Color = color;
            SkiaDraw.DrawPoint(Canvas, _viewport, p, radius, Palette.Fill);
            if (label != null)
            {
                Label(label, p, color, dx, dy, dx < 0f ? SKTextAlign.Right : SKTextAlign.Left);
            }
        }

        /// <summary>
        /// Draws <paramref name="v"/> as an arrow from <paramref name="origin"/>. The label is placed
        /// beside the arrow's midpoint, on its left (counter-clockwise) side, or on its right if
        /// <paramref name="labelOnRight"/> is set.
        /// </summary>
        public void Vector(
            Point2D origin, Vector2D v, SKColor color, string? label = null, float width = 3f, bool labelOnRight = false)
        {
            Palette.Stroke.Color = color;
            Palette.Stroke.StrokeWidth = width;
            Palette.Fill.Color = color;
            SkiaDraw.DrawVector(Canvas, _viewport, origin, v, Palette.Stroke, Palette.Fill, Palette.ArrowHead);

            if (label != null)
            {
                // Core math picks the label offset: a unit perpendicular to the arrow, 14 pixels long.
                // Pixel offsets are y-up like the world, so the world perpendicular works unchanged.
                Vector2D side = labelOnRight ? v.PerpendicularRight() : v.PerpendicularLeft();
                Vector2D offset = side.NormalizeSafe() * 14f;
                Point2D mid = origin + v * 0.5f;
                Label(label, mid, color, offset.X, offset.Y - 5f, SKTextAlign.Center);
            }
        }

        /// <summary>Draws a line segment.</summary>
        public void Segment(in LineSegment2D segment, SKColor color, float width = 2f, bool dashed = false)
        {
            SKPaint paint = PrepareStroke(color, width, dashed);
            SkiaDraw.DrawSegment(Canvas, _viewport, segment, paint);
        }

        /// <summary>Draws a segment between two points.</summary>
        public void Segment(Point2D a, Point2D b, SKColor color, float width = 2f, bool dashed = false) =>
            Segment(new LineSegment2D(a, b), color, width, dashed);

        /// <summary>Draws an infinite line across the visible area.</summary>
        public void Line(in Line2D line, SKColor color, float width = 2f, bool dashed = false)
        {
            SKPaint paint = PrepareStroke(color, width, dashed);
            SkiaDraw.DrawLine(Canvas, _viewport, line, paint);
        }

        /// <summary>Draws a ray from its origin to the edge of the visible area.</summary>
        public void Ray(in Ray2D ray, SKColor color, float width = 2f, bool dashed = false)
        {
            SKPaint paint = PrepareStroke(color, width, dashed);
            SkiaDraw.DrawRay(Canvas, _viewport, ray, paint);
        }

        /// <summary>
        /// Draws a circular arc around <paramref name="center"/>. Angles are radians,
        /// counter-clockwise from +x; a positive sweep runs counter-clockwise.
        /// </summary>
        /// <remarks>
        /// Core has no arc type yet, so the arc is built from Core math: points from
        /// <see cref="Vector2D.FromAngle"/> joined by short segments.
        /// </remarks>
        public void Arc(Point2D center, float radius, float startRadians, float sweepRadians, SKColor color, float width = 2f)
        {
            int steps = Math.Max(8, (int)MathF.Ceiling(MathF.Abs(sweepRadians) / (MathF.PI / 48f)));
            Point2D previous = center + Vector2D.FromAngle(startRadians) * radius;
            for (int i = 1; i <= steps; i++)
            {
                float angle = startRadians + sweepRadians * i / steps;
                Point2D next = center + Vector2D.FromAngle(angle) * radius;
                Segment(previous, next, color, width);
                previous = next;
            }
        }

        /// <summary>Draws upright text anchored at a world point.</summary>
        public void Label(
            string text, Point2D anchor, SKColor color, float dx = 0f, float dy = 0f,
            SKTextAlign align = SKTextAlign.Left, bool small = false)
        {
            Palette.Text.Color = color;
            SKFont font = small ? Palette.SmallFont : Palette.LabelFont;
            SkiaDraw.DrawTextUpright(Canvas, _viewport, text, anchor, font, Palette.Text, align, dx, dy);
        }

        /// <summary>
        /// Fills a polygon given in world coordinates with a translucent color. Fills have no stroke
        /// width, so the world-space path can go straight to SkiaSharp through
        /// <see cref="SkiaConversions"/>.
        /// </summary>
        public void FillPolygon(SKColor color, params Point2D[] vertices)
        {
            if (vertices.Length < 3)
            {
                return;
            }

            using var path = new SKPath();
            path.MoveTo(vertices[0].ToSKPoint());
            for (int i = 1; i < vertices.Length; i++)
            {
                path.LineTo(vertices[i].ToSKPoint());
            }

            path.Close();
            Palette.Fill.Color = color;
            Canvas.DrawPath(path, Palette.Fill);
        }

        private SKPaint PrepareStroke(SKColor color, float width, bool dashed)
        {
            SKPaint paint = dashed ? Palette.DashedStroke : Palette.Stroke;
            paint.Color = color;
            paint.StrokeWidth = width;
            return paint;
        }
    }
}
