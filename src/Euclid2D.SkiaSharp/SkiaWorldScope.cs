using System;
using SkiaSharp;

namespace Euclid2D.SkiaSharp
{
    /// <summary>
    /// A scope that puts an <see cref="SKCanvas"/> into y-up world coordinates for a
    /// <see cref="SkiaViewport"/> and restores the canvas when disposed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the canvas-transform y-flip (Option A in
    /// <c>docs/UNITY6-AND-SKIASHARP-INTEGRATION.md</c>). <see cref="Push"/> saves the canvas and
    /// concatenates the viewport's <see cref="SkiaViewport.WorldToScreenMatrix"/> onto the current
    /// matrix, so any transform already on the canvas (for example, a device-pixel-ratio scale) is
    /// kept underneath. Inside the scope, Core coordinates are passed to SkiaSharp unchanged, and a
    /// positive (counter-clockwise) angle in Core appears counter-clockwise on screen.
    /// </para>
    /// <para>
    /// Text and images drawn directly inside the scope appear upside-down; draw text with the
    /// <c>DrawTextUpright</c> overloads of <see cref="SkiaDraw"/>. The <see cref="SkiaDraw"/>
    /// helpers all expect to be called inside this scope.
    /// </para>
    /// <para>
    /// The scope is a <see langword="ref"/> struct and allocates nothing. Use it with a
    /// <see langword="using"/> statement:
    /// </para>
    /// <code>
    /// using (SkiaWorldScope.Push(canvas, viewport))
    /// {
    ///     SkiaDraw.DrawSegment(canvas, viewport, segment, paint);
    /// }
    /// </code>
    /// </remarks>
    public readonly ref struct SkiaWorldScope
    {
        private readonly SKCanvas? _canvas;
        private readonly int _restoreCount;

        private SkiaWorldScope(SKCanvas canvas, int restoreCount)
        {
            _canvas = canvas;
            _restoreCount = restoreCount;
        }

        /// <summary>
        /// Saves <paramref name="canvas"/> and applies the world-to-screen transform of
        /// <paramref name="viewport"/> on top of its current matrix.
        /// </summary>
        /// <param name="canvas">The canvas to transform. It is restored to its prior state when the scope is disposed.</param>
        /// <param name="viewport">The viewport whose y-up world coordinates the canvas should accept. Must be valid.</param>
        /// <returns>A scope that restores the canvas when disposed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="viewport"/> is not valid.</exception>
        public static SkiaWorldScope Push(SKCanvas canvas, in SkiaViewport viewport)
        {
            if (canvas is null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (!viewport.IsValid)
            {
                throw new ArgumentException("Viewport is not valid.", nameof(viewport));
            }

            int restoreCount = canvas.Save();

            // Translate, then scale with a negative y: a world point p lands at
            // (s·p.x + tx, −s·p.y + ty), which is SkiaViewport.WorldToScreen.
            canvas.Translate(viewport.TranslateX, viewport.TranslateY);
            canvas.Scale(viewport.PixelsPerUnit, -viewport.PixelsPerUnit);
            return new SkiaWorldScope(canvas, restoreCount);
        }

        /// <summary>
        /// Restores the canvas to the state it had before <see cref="Push"/>, including any saves
        /// left unbalanced inside the scope. Does nothing for a <c>default</c> scope.
        /// </summary>
        public void Dispose()
        {
            _canvas?.RestoreToCount(_restoreCount);
        }
    }
}
