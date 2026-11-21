using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp
{
    /// <summary>
    /// Draws Euclid2D Core primitives onto an <see cref="SKCanvas"/> that is in world coordinates
    /// (inside a <see cref="SkiaWorldScope"/> for the same <see cref="SkiaViewport"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Coordinates.</b> Geometry is given in y-up world coordinates, with angles in radians
    /// counter-clockwise from +x. The canvas must already carry the viewport's world transform; pass
    /// the same viewport here so the helpers can convert pixel sizes.
    /// </para>
    /// <para>
    /// <b>Pixel sizes.</b> Stroke widths (<see cref="SKPaint.StrokeWidth"/>), point-marker radii,
    /// arrowhead sizes, font sizes, and text offsets are in screen pixels and stay the same at any
    /// zoom. Each helper draws in a local frame anchored at a world point with the zoom divided
    /// out, so the caller's paint is never modified. "Pixels" means units of the canvas the scope
    /// was pushed onto; if that canvas already has a device scale, sizes are in those units.
    /// </para>
    /// <para>
    /// <b>Allocation.</b> The helpers take caller-owned <see cref="SKPaint"/>, <see cref="SKPath"/>,
    /// and <see cref="SKFont"/> objects and allocate nothing per call, apart from
    /// <c>DrawTextUpright</c> with a <see cref="string"/>, where SkiaSharp itself builds a temporary
    /// text blob; use the <see cref="SKTextBlob"/> overload for allocation-free text. Every helper
    /// leaves the canvas matrix and save count as it found them.
    /// </para>
    /// <para>
    /// <b>Threading.</b> SkiaSharp canvases, paints, and paths are not thread-safe; use each from
    /// one thread at a time.
    /// </para>
    /// </remarks>
    public static partial class SkiaDraw
    {
        /// <summary>
        /// Draws a line segment, clipped to the visible area.
        /// </summary>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="segment">The segment, in world coordinates. Must be valid; a zero-length segment draws only what the paint's stroke cap produces.</param>
        /// <param name="paint">The stroke paint; its <see cref="SKPaint.StrokeWidth"/> is in pixels (0 draws a one-pixel hairline).</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="segment"/> is not valid.</exception>
        public static void DrawSegment(SKCanvas canvas, in SkiaViewport viewport, in LineSegment2D segment, SKPaint paint)
        {
            ValidateCommon(canvas, viewport, paint);
            if (viewport.TryClipToVisible(segment, ClipMarginPixels(paint), out LineSegment2D visible))
            {
                StrokeClipped(canvas, viewport.PixelsPerUnit, visible, paint);
            }
        }

        /// <summary>
        /// Draws an infinite line across the visible area.
        /// </summary>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="line">The line, in world coordinates. Must be valid.</param>
        /// <param name="paint">The stroke paint; its <see cref="SKPaint.StrokeWidth"/> is in pixels (0 draws a one-pixel hairline).</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="line"/> is not valid.</exception>
        public static void DrawLine(SKCanvas canvas, in SkiaViewport viewport, in Line2D line, SKPaint paint)
        {
            ValidateCommon(canvas, viewport, paint);
            if (viewport.TryClipToVisible(line, ClipMarginPixels(paint), out LineSegment2D visible))
            {
                StrokeClipped(canvas, viewport.PixelsPerUnit, visible, paint);
            }
        }

        /// <summary>
        /// Draws a ray from its origin to the edge of the visible area.
        /// </summary>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="ray">The ray, in world coordinates. Must be valid.</param>
        /// <param name="paint">The stroke paint; its <see cref="SKPaint.StrokeWidth"/> is in pixels (0 draws a one-pixel hairline).</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="ray"/> is not valid.</exception>
        public static void DrawRay(SKCanvas canvas, in SkiaViewport viewport, in Ray2D ray, SKPaint paint)
        {
            ValidateCommon(canvas, viewport, paint);
            if (viewport.TryClipToVisible(ray, ClipMarginPixels(paint), out LineSegment2D visible))
            {
                StrokeClipped(canvas, viewport.PixelsPerUnit, visible, paint);
            }
        }

        /// <summary>
        /// Draws a circular point marker whose radius is in pixels, independent of zoom.
        /// </summary>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="point">The marker center, in world coordinates. Must be finite.</param>
        /// <param name="radiusPixels">The marker radius in pixels. Must be finite and non-negative.</param>
        /// <param name="paint">The paint; use <see cref="SKPaintStyle.Fill"/> for a dot or <see cref="SKPaintStyle.Stroke"/> for a ring (stroke width in pixels).</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="point"/> is not valid, or <paramref name="radiusPixels"/> is NaN or infinite.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radiusPixels"/> is negative.</exception>
        public static void DrawPoint(SKCanvas canvas, in SkiaViewport viewport, Point2D point, float radiusPixels, SKPaint paint)
        {
            ValidateCommon(canvas, viewport, paint);
            ValidatePoint(point, nameof(point));
            ValidateNonNegative(radiusPixels, nameof(radiusPixels));

            int restoreCount = PushPixelFrame(canvas, point, viewport.PixelsPerUnit);
            canvas.DrawCircle(0f, 0f, radiusPixels, paint);
            canvas.RestoreToCount(restoreCount);
        }

        /// <summary>
        /// Creates the default arrowhead for <see cref="DrawVector"/>: a filled triangle in the unit
        /// arrowhead frame.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Call this once at startup and keep the path; it is never modified by the helpers.
        /// </para>
        /// <para>
        /// The unit arrowhead frame is y-up with the tip at (0, 0) pointing along +x, the base at
        /// x = −1, and the full width spanning y = −0.5 to 0.5. <see cref="DrawVector"/> scales it
        /// by the head length and width in pixels and rotates it to the vector's direction. A custom
        /// arrowhead (barbed, open, and so on) can be drawn in the same frame and passed instead.
        /// </para>
        /// </remarks>
        /// <returns>A new path that the caller owns and disposes.</returns>
        /// <exception cref="InvalidOperationException">SkiaSharp could not build the path (not expected).</exception>
        public static SKPath CreateUnitArrowHeadPath() =>
            SKPath.ParseSvgPathData("M 0 0 L -1 0.5 L -1 -0.5 Z")
            ?? throw new InvalidOperationException("SkiaSharp failed to parse the arrowhead path.");

        /// <summary>
        /// Draws a vector as an arrow from <paramref name="origin"/> to
        /// <paramref name="origin"/> + <paramref name="vector"/>. The shaft scales with zoom; the
        /// arrowhead size is in pixels.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The arrowhead's tip is exactly at the vector's end. The shaft stops at the arrowhead's
        /// base so a wide stroke does not poke through the tip. If the arrow is shorter on screen
        /// than <paramref name="headLengthPixels"/>, only a shortened arrowhead is drawn. A vector
        /// shorter than about a thousandth of a pixel draws nothing.
        /// </para>
        /// <para>
        /// The arrowhead is <paramref name="arrowHeadPath"/> drawn through a scale and rotation, so
        /// the path is built once and never modified (SkiaSharp 4 paths are immutable underneath;
        /// rebuilding one per frame would cost native work). Because the scale is non-uniform, the
        /// head is meant to be filled; a stroked head would have a distorted outline.
        /// </para>
        /// </remarks>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="origin">The tail of the arrow, in world coordinates. Must be finite.</param>
        /// <param name="vector">The displacement from tail to tip, in world units. Must be finite.</param>
        /// <param name="shaftPaint">The stroke paint for the shaft; stroke width in pixels.</param>
        /// <param name="headPaint">The paint for the arrowhead, normally <see cref="SKPaintStyle.Fill"/>. May be the same object as <paramref name="shaftPaint"/> only if that paint fills.</param>
        /// <param name="arrowHeadPath">A caller-owned arrowhead in the unit arrowhead frame, normally from <see cref="CreateUnitArrowHeadPath"/>. It is not modified.</param>
        /// <param name="headLengthPixels">The arrowhead length along the vector, in pixels. Must be finite and non-negative.</param>
        /// <param name="headWidthPixels">The arrowhead width across its base, in pixels. Must be finite and non-negative.</param>
        /// <exception cref="ArgumentNullException">A canvas, paint, or path argument is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="viewport"/>, <paramref name="origin"/>, or <paramref name="vector"/> is not
        /// valid, or a head size is NaN or infinite.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">A head size is negative.</exception>
        public static void DrawVector(
            SKCanvas canvas,
            in SkiaViewport viewport,
            Point2D origin,
            Vector2D vector,
            SKPaint shaftPaint,
            SKPaint headPaint,
            SKPath arrowHeadPath,
            float headLengthPixels = 12f,
            float headWidthPixels = 9f)
        {
            ValidateCommon(canvas, viewport, shaftPaint);
            if (headPaint is null)
            {
                ThrowNull(nameof(headPaint));
            }

            if (arrowHeadPath is null)
            {
                ThrowNull(nameof(arrowHeadPath));
            }

            ValidatePoint(origin, nameof(origin));
            if (!vector.IsValid)
            {
                ThrowInvalid(nameof(vector));
            }

            ValidateNonNegative(headLengthPixels, nameof(headLengthPixels));
            ValidateNonNegative(headWidthPixels, nameof(headWidthPixels));

            // Work in a y-up pixel frame anchored at the tail.
            float s = viewport.PixelsPerUnit;
            float tipX = vector.X * s;
            float tipY = vector.Y * s;
            float length = MathF.Sqrt(tipX * tipX + tipY * tipY);
            if (!(length > MinArrowLengthPixels))
            {
                return;
            }

            float head = MathF.Min(headLengthPixels, length);
            float shaft = length - head;

            int restoreCount = PushPixelFrame(canvas, origin, s);
            if (shaft > 0f)
            {
                float k = shaft / length;
                canvas.DrawLine(0f, 0f, tipX * k, tipY * k, shaftPaint);
            }

            if (head > 0f && headWidthPixels > 0f)
            {
                // Move to the tip, turn +x toward the vector (counter-clockwise radians in this
                // y-up frame), then size the unit arrowhead.
                canvas.Translate(tipX, tipY);
                canvas.RotateRadians(MathF.Atan2(tipY, tipX));
                canvas.Scale(head, headWidthPixels);
                canvas.DrawPath(arrowHeadPath, headPaint);
            }

            canvas.RestoreToCount(restoreCount);
        }

        // Arrows shorter than this on screen have no reliable direction.
        private const float MinArrowLengthPixels = 1e-3f;

        // Extra clip margin beyond the stroke width, covering square and round caps and antialiasing.
        private const float ClipSlackPixels = 2f;

        /// <summary>
        /// Saves the canvas and switches to a y-up frame whose origin is the world point
        /// <paramref name="anchor"/> and whose unit is one pixel.
        /// </summary>
        /// <returns>The count to pass to <c>SKCanvas.RestoreToCount</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int PushPixelFrame(SKCanvas canvas, Point2D anchor, float pixelsPerUnit)
        {
            int restoreCount = canvas.Save();
            canvas.Translate(anchor.X, anchor.Y);
            float unitsPerPixel = 1f / pixelsPerUnit;
            canvas.Scale(unitsPerPixel, unitsPerPixel);
            return restoreCount;
        }

        // Strokes an already clipped segment in a pixel frame anchored at its start, so the stroke
        // width is in pixels and the coordinates stay small.
        private static void StrokeClipped(SKCanvas canvas, float pixelsPerUnit, in LineSegment2D visible, SKPaint paint)
        {
            Vector2D d = visible.Displacement;
            int restoreCount = PushPixelFrame(canvas, visible.Start, pixelsPerUnit);
            canvas.DrawLine(0f, 0f, d.X * pixelsPerUnit, d.Y * pixelsPerUnit, paint);
            canvas.RestoreToCount(restoreCount);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float ClipMarginPixels(SKPaint paint)
        {
            float width = paint.StrokeWidth;
            return (float.IsFinite(width) && width > 0f ? width : 0f) + ClipSlackPixels;
        }

        private static void ValidateCommon(SKCanvas canvas, in SkiaViewport viewport, SKPaint paint)
        {
            if (canvas is null)
            {
                ThrowNull(nameof(canvas));
            }

            if (paint is null)
            {
                ThrowNull(nameof(paint));
            }

            if (!viewport.IsValid)
            {
                ThrowInvalid(nameof(viewport));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ValidatePoint(Point2D point, string paramName)
        {
            if (!point.IsValid)
            {
                ThrowInvalid(paramName);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ValidateNonNegative(float value, string paramName)
        {
            if (!float.IsFinite(value))
            {
                ThrowNotFinite(paramName);
            }

            if (value < 0f)
            {
                ThrowNegative(paramName);
            }
        }

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNull(string paramName) => throw new ArgumentNullException(paramName);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowInvalid(string paramName) =>
            throw new ArgumentException("Value is not valid (see its IsValid property).", paramName);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotFinite(string paramName) =>
            throw new ArgumentException("Value must be finite (not NaN or infinity).", paramName);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNegative(string paramName) =>
            throw new ArgumentOutOfRangeException(paramName, "Value must not be negative.");
    }
}
