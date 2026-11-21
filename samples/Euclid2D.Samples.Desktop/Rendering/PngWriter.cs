using System;
using System.IO;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>Saves the contents of a SkiaSharp surface as a PNG file.</summary>
    internal static class PngWriter
    {
        /// <summary>Encodes <paramref name="surface"/> as PNG and writes it to <paramref name="path"/>, replacing any existing file.</summary>
        public static void Save(SKSurface surface, string path)
        {
            using SKImage image = surface.Snapshot();
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidOperationException("PNG encoding failed.");
            using FileStream stream = File.Create(path);
            data.SaveTo(stream);
        }
    }
}
