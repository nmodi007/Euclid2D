using System;
using System.Collections.Generic;
using System.IO;
using Euclid2D.Samples.Desktop.Samples;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>
    /// Renders each sample scene to a PNG file.
    /// </summary>
    /// <remarks>
    /// Usage: <c>dotnet run --project samples/Euclid2D.Samples.Desktop -- [--out DIR] [NAME ...]</c>.
    /// With no names, every sample is rendered. A name matches any sample whose name contains it
    /// (case-insensitive), so <c>dot</c> renders <c>04-dot-projection</c>. Files go to
    /// <c>./output</c> unless <c>--out</c> is given.
    /// </remarks>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string outputDir = "output";
            var filters = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--out" && i + 1 < args.Length)
                {
                    outputDir = args[++i];
                }
                else
                {
                    filters.Add(args[i]);
                }
            }

            outputDir = Path.GetFullPath(outputDir);
            Directory.CreateDirectory(outputDir);

            ISample[] samples =
            {
                new PointsSample(),
                new VectorArithmeticSample(),
                new DotProjectionSample(),
                new CrossPerpendicularSample(),
                new RotationReflectionSample(),
                new LinesRaysSegmentsSample(),
            };

            Console.WriteLine("Euclid2D Desktop Samples");
            Console.WriteLine("Output: " + outputDir);

            int rendered = 0;
            if (Matches(MinimalExample.Name, filters))
            {
                Report(MinimalExample.Render(outputDir));
                rendered++;
            }

            foreach (ISample sample in samples)
            {
                if (Matches(sample.Name, filters))
                {
                    Report(SampleRenderer.Render(sample, outputDir));
                    rendered++;
                }
            }

            if (rendered == 0)
            {
                Console.Error.WriteLine("No sample matched: " + string.Join(", ", filters));
                return 1;
            }

            return 0;
        }

        private static bool Matches(string name, List<string> filters)
        {
            if (filters.Count == 0)
            {
                return true;
            }

            foreach (string filter in filters)
            {
                if (name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Report(string path) => Console.WriteLine("  wrote " + Path.GetFileName(path));
    }
}
