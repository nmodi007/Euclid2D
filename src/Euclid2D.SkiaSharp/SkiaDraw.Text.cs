using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp
{
    public static partial class SkiaDraw
    {
        /// <summary>
        /// Draws text upright (not mirrored by the world transform's y-flip) with its baseline
        /// origin at a world point. The font size and offsets are in pixels.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Inside a <see cref="SkiaWorldScope"/> the canvas is y-up, so text drawn directly would be
        /// upside-down. This helper re-flips locally around <paramref name="anchor"/>: it saves the
        /// canvas, moves to the anchor, divides out the zoom, flips y back to SkiaSharp's y-down text
        /// space, draws, and restores the canvas.
        /// </para>
        /// <para>
        /// SkiaSharp 4 removed the text members of <see cref="SKPaint"/>; size, typeface, and other
        /// text settings live on <see cref="SKFont"/>. A parameterless <see cref="SKFont"/> uses an
        /// empty typeface and draws nothing, so assign a typeface (for example,
        /// <see cref="SKTypeface.Default"/>) when creating the font.
        /// </para>
        /// <para>
        /// SkiaSharp builds a temporary text blob from the string on every call, which allocates.
        /// For allocation-free text, create an <see cref="SKTextBlob"/> once and use the overload
        /// that takes it. To center text vertically, offset by half the font's cap height (from
        /// <c>SKFont.Metrics</c>).
        /// </para>
        /// </remarks>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="text">The text to draw. An empty string draws nothing.</param>
        /// <param name="anchor">The world point where the text's baseline origin is placed (before the pixel offset). Must be finite.</param>
        /// <param name="font">The font; <see cref="SKFont.Size"/> is in pixels.</param>
        /// <param name="paint">The paint (color, antialiasing).</param>
        /// <param name="align">Horizontal alignment of the text relative to the anchor.</param>
        /// <param name="offsetXPixels">Horizontal pixel offset from the anchor, positive to the right. Must be finite.</param>
        /// <param name="offsetYPixels">Vertical pixel offset from the anchor, positive <b>upward</b> (matching world y). Must be finite.</param>
        /// <exception cref="System.ArgumentNullException">An argument other than <paramref name="viewport"/> or a scalar is <see langword="null"/>.</exception>
        /// <exception cref="System.ArgumentException"><paramref name="viewport"/> or <paramref name="anchor"/> is not valid, or an offset is NaN or infinite.</exception>
        public static void DrawTextUpright(
            SKCanvas canvas,
            in SkiaViewport viewport,
            string text,
            Point2D anchor,
            SKFont font,
            SKPaint paint,
            SKTextAlign align = SKTextAlign.Left,
            float offsetXPixels = 0f,
            float offsetYPixels = 0f)
        {
            ValidateCommon(canvas, viewport, paint);
            if (text is null)
            {
                ThrowNull(nameof(text));
            }

            if (font is null)
            {
                ThrowNull(nameof(font));
            }

            ValidatePoint(anchor, nameof(anchor));
            ValidateOffset(offsetXPixels, nameof(offsetXPixels));
            ValidateOffset(offsetYPixels, nameof(offsetYPixels));
            if (text.Length == 0)
            {
                return;
            }

            int restoreCount = PushTextFrame(canvas, anchor, viewport.PixelsPerUnit);
            canvas.DrawText(text, offsetXPixels, -offsetYPixels, align, font, paint);
            canvas.RestoreToCount(restoreCount);
        }

        /// <summary>
        /// Draws a prepared text blob upright with its origin at a world point, allocating nothing.
        /// The blob's glyph positions and the offsets are in pixels.
        /// </summary>
        /// <remarks>
        /// Create the blob once (for example, with <c>SKTextBlob.Create(text, font)</c>) and reuse it
        /// every frame. Alignment is baked into the blob's glyph positions; to center it, create the
        /// blob with an origin of minus half its measured width. See the string overload for how the
        /// upright re-flip works.
        /// </remarks>
        /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
        /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
        /// <param name="textBlob">The caller-owned text blob. It is not modified.</param>
        /// <param name="anchor">The world point where the blob's origin is placed (before the pixel offset). Must be finite.</param>
        /// <param name="paint">The paint (color, antialiasing).</param>
        /// <param name="offsetXPixels">Horizontal pixel offset from the anchor, positive to the right. Must be finite.</param>
        /// <param name="offsetYPixels">Vertical pixel offset from the anchor, positive <b>upward</b> (matching world y). Must be finite.</param>
        /// <exception cref="System.ArgumentNullException">An argument other than <paramref name="viewport"/> or a scalar is <see langword="null"/>.</exception>
        /// <exception cref="System.ArgumentException"><paramref name="viewport"/> or <paramref name="anchor"/> is not valid, or an offset is NaN or infinite.</exception>
        public static void DrawTextUpright(
            SKCanvas canvas,
            in SkiaViewport viewport,
            SKTextBlob textBlob,
            Point2D anchor,
            SKPaint paint,
            float offsetXPixels = 0f,
            float offsetYPixels = 0f)
        {
            ValidateCommon(canvas, viewport, paint);
            if (textBlob is null)
            {
                ThrowNull(nameof(textBlob));
            }

            ValidatePoint(anchor, nameof(anchor));
            ValidateOffset(offsetXPixels, nameof(offsetXPixels));
            ValidateOffset(offsetYPixels, nameof(offsetYPixels));

            int restoreCount = PushTextFrame(canvas, anchor, viewport.PixelsPerUnit);
            canvas.DrawText(textBlob, offsetXPixels, -offsetYPixels, paint);
            canvas.RestoreToCount(restoreCount);
        }

        // Saves the canvas and switches to a y-down pixel frame at the world point: the pixel frame
        // from PushPixelFrame with y flipped back, which is SkiaSharp's native text orientation.
        private static int PushTextFrame(SKCanvas canvas, Point2D anchor, float pixelsPerUnit)
        {
            int restoreCount = canvas.Save();
            canvas.Translate(anchor.X, anchor.Y);
            float unitsPerPixel = 1f / pixelsPerUnit;
            canvas.Scale(unitsPerPixel, -unitsPerPixel);
            return restoreCount;
        }

        private static void ValidateOffset(float value, string paramName)
        {
            if (!float.IsFinite(value))
            {
                ThrowNotFinite(paramName);
            }
        }
    }
}
