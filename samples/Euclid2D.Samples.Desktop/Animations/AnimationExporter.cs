using System.Globalization;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Animations;

/// <summary>
/// Writes an animated scene to disk: a keyframe summary sheet (PNG and vector SVG) and,
/// optionally, a numbered PNG frame sequence. Video assembly is left to ffmpeg, which is never
/// run automatically; the exact Windows command is printed instead.
/// </summary>
internal static class AnimationExporter
{
    private const int SheetColumns = 3;
    private const int SheetRows = 2;
    private const float CellScale = 0.5f;
    private const float CellGap = 12f;
    private const float CellLabel = 24f;

    /// <summary>Renders the keyframe sheet as <c>&lt;id&gt;-keyframes.png</c> and <c>.svg</c> in <paramref name="directory"/>.</summary>
    /// <returns>The two file paths.</returns>
    public static (string Png, string Svg) ExportKeyframeSheet(AnimatedScene scene, string directory, float duration, float scale)
    {
        Directory.CreateDirectory(directory);
        string png = Path.Combine(directory, scene.Id + "-keyframes.png");
        string svg = Path.Combine(directory, scene.Id + "-keyframes.svg");

        float cellWidth = FrameRenderer.Width * CellScale;
        float cellHeight = FrameRenderer.Height * CellScale;
        float sheetWidth = SheetColumns * cellWidth + (SheetColumns + 1) * CellGap;
        float sheetHeight = SheetRows * (cellHeight + CellLabel) + (SheetRows + 1) * CellGap;
        int count = SheetColumns * SheetRows;

        using var renderer = new FrameRenderer(scale);
        using var labelPaint = new SKPaint { IsAntialias = true, Color = Palette.Ink };
        using var font = new SKFont(SKTypeface.Default, 15f);
        using var border = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = Palette.SheetBorder, StrokeWidth = 1f };

        // PNG: render each keyframe at full resolution, then draw it scaled into its cell.
        var info = new SKImageInfo((int)MathF.Ceiling(sheetWidth * scale), (int)MathF.Ceiling(sheetHeight * scale), SKColorType.Rgba8888, SKAlphaType.Premul);
        using (SKSurface sheet = SKSurface.Create(info) ?? throw new InvalidOperationException("Could not create the sheet surface."))
        {
            SKCanvas canvas = sheet.Canvas;
            canvas.Clear(Palette.Surface);
            canvas.Scale(scale);
            var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

            for (int i = 0; i < count; i++)
            {
                float t = KeyTime(i, count, duration);
                SKRect cell = Cell(i, cellWidth, cellHeight);
                renderer.RenderFrame(scene, t);
                using SKImage image = renderer.Snapshot();
                canvas.DrawImage(image, cell, sampling, null);
                canvas.DrawRect(cell, border);
                canvas.DrawText(TimeLabel(t), cell.Left, cell.Bottom + 18f, SKTextAlign.Left, font, labelPaint);
            }

            PngWriter.Save(sheet, png);
        }

        // SVG: the same frames as vector graphics, each drawn through a cell transform.
        using (FileStream stream = File.Create(svg))
        using (SKCanvas canvas = SKSvgCanvas.Create(new SKRect(0f, 0f, sheetWidth, sheetHeight), stream))
        {
            canvas.Clear(Palette.Surface);
            for (int i = 0; i < count; i++)
            {
                float t = KeyTime(i, count, duration);
                SKRect cell = Cell(i, cellWidth, cellHeight);
                int restore = canvas.Save();
                canvas.Translate(cell.Left, cell.Top);
                canvas.Scale(CellScale);
                canvas.ClipRect(new SKRect(0f, 0f, FrameRenderer.Width, FrameRenderer.Height));
                using (var background = new SKPaint { Color = Palette.Background })
                {
                    canvas.DrawRect(0f, 0f, FrameRenderer.Width, FrameRenderer.Height, background);
                }

                renderer.Draw(canvas, scene, t);
                canvas.RestoreToCount(restore);
                canvas.DrawRect(cell, border);
                canvas.DrawText(TimeLabel(t), cell.Left, cell.Bottom + 18f, SKTextAlign.Left, font, labelPaint);
            }
        }

        return (png, svg);
    }

    /// <summary>
    /// Renders <paramref name="duration"/> seconds at <paramref name="fps"/> into
    /// <c>&lt;directory&gt;\&lt;id&gt;_0000.png</c>, … (zero-based, ffmpeg's default numbering).
    /// Older frames of the same scene in that folder are removed first so a shorter export never
    /// leaves stale frames behind.
    /// </summary>
    /// <returns>The number of frames written.</returns>
    public static int ExportFrames(AnimatedScene scene, string directory, float duration, int fps, float scale)
    {
        Directory.CreateDirectory(directory);
        foreach (string stale in Directory.EnumerateFiles(directory, scene.Id + "_*.png"))
        {
            File.Delete(stale);
        }

        int frames = Math.Max(1, (int)MathF.Round(duration * fps));
        using var renderer = new FrameRenderer(scale);
        for (int i = 0; i < frames; i++)
        {
            renderer.RenderFrame(scene, i / (float)fps);
            renderer.SavePng(FramePath(directory, scene.Id, i));
            if ((i + 1) % fps == 0 || i == frames - 1)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "    {0}/{1} frames", i + 1, frames));
            }
        }

        return frames;
    }

    /// <summary>The path of frame <paramref name="index"/> (zero-based).</summary>
    public static string FramePath(string directory, string id, int index) =>
        Path.Combine(directory, string.Format(CultureInfo.InvariantCulture, "{0}_{1:0000}.png", id, index));

    /// <summary>
    /// Prints ready-to-run Windows commands (quoted absolute paths) for stitching the frames into
    /// an MP4 and a GIF with ffmpeg. Nothing is executed.
    /// </summary>
    public static void PrintFfmpegCommands(string framesDirectory, string outputDirectory, string id, int fps)
    {
        string input = Path.Combine(Path.GetFullPath(framesDirectory), id + "_%04d.png");
        string mp4 = Path.Combine(Path.GetFullPath(outputDirectory), id + ".mp4");
        string gif = Path.Combine(Path.GetFullPath(outputDirectory), id + ".gif");
        string rate = fps.ToString(CultureInfo.InvariantCulture);

        Console.WriteLine("  To make a video, run (ffmpeg is not run automatically; install with: winget install Gyan.FFmpeg):");
        Console.WriteLine($"    ffmpeg -y -framerate {rate} -i \"{input}\" -c:v libx264 -pix_fmt yuv420p -vf \"pad=ceil(iw/2)*2:ceil(ih/2)*2\" \"{mp4}\"");
        Console.WriteLine($"    ffmpeg -y -framerate {rate} -i \"{input}\" -vf \"fps={rate},scale=880:-1:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse\" \"{gif}\"");
    }

    private static float KeyTime(int index, int count, float duration) => duration * index / (count - 1);

    private static SKRect Cell(int index, float width, float height)
    {
        int column = index % SheetColumns;
        int row = index / SheetColumns;
        float left = CellGap + column * (width + CellGap);
        float top = CellGap + row * (height + CellLabel + CellGap);
        return new SKRect(left, top, left + width, top + height);
    }

    private static string TimeLabel(float t) => string.Format(CultureInfo.InvariantCulture, "t = {0:0.00} s", t);
}
