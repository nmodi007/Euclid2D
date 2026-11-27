using System.Globalization;
using Euclid2D.Samples.Desktop.Animations;
using Euclid2D.Samples.Desktop.Demos;
using Euclid2D.Samples.Desktop.Samples;

namespace Euclid2D.Samples.Desktop;

/// <summary>
/// Renders the still sample scenes to PNG files and, with <c>--scene</c>, the animated
/// Manim-style scenes to keyframe sheets (PNG and SVG) and optional PNG frame sequences.
/// </summary>
/// <remarks>Run with <c>--help</c> for usage.</remarks>
internal static class Program
{
    private const string Usage = """
        Euclid2D desktop samples

        Still images (default):
          dotnet run --project samples\Euclid2D.Samples.Desktop
          dotnet run --project samples\Euclid2D.Samples.Desktop -- .\output
          dotnet run --project samples\Euclid2D.Samples.Desktop -- --out D:\renders dot points

        Animations:
          dotnet run --project samples\Euclid2D.Samples.Desktop -- --scene all
          dotnet run --project samples\Euclid2D.Samples.Desktop -- --scene epicycles --frames --fps 60 --scale 2

        Options:
          --out DIR        Output folder (default: .\output). A bare argument that looks like a
                           path (contains \ or /, or starts with .) is also taken as the folder.
          NAME ...         Still samples to render (substring match, e.g. "dot").
          --scene NAME     Animated scene: epicycles, transforms, raycast, hull, or all.
                           Writes NAME-keyframes.png and NAME-keyframes.svg to OUT\animations.
          --frames         Also write the PNG frame sequence to OUT\animations\NAME\frames and
                           print the ffmpeg commands to turn it into an .mp4 or .gif.
          --fps N          Frames per second for --frames (default 30).
          --seconds S      Length to render (default: the scene's own duration).
          --scale K        High-DPI multiplier (default 1; 2 gives 2200 x 1520 frames).
          --help           Show this text.
        """;

    private static int Main(string[] args)
    {
        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (FormatException ex)
        {
            Console.Error.WriteLine("Error: " + ex.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine(Usage);
            return 1;
        }

        if (options.Help)
        {
            Console.WriteLine(Usage);
            return 0;
        }

        string outputDir = Path.GetFullPath(options.OutputDirectory);
        Directory.CreateDirectory(outputDir);
        Console.WriteLine("Euclid2D Desktop Samples");
        Console.WriteLine("Output: " + outputDir);

        int rendered = 0;
        if (options.Scenes.Count == 0 || options.Filters.Count > 0)
        {
            rendered += RenderStills(outputDir, options.Filters);
        }

        foreach (AnimatedScene scene in options.Scenes)
        {
            RenderAnimation(scene, outputDir, options);
            rendered++;
        }

        if (rendered == 0)
        {
            Console.Error.WriteLine("No sample matched: " + string.Join(", ", options.Filters));
            return 1;
        }

        return 0;
    }

    private static int RenderStills(string outputDir, List<string> filters)
    {
        ISample[] samples =
        {
            new PointsSample(),
            new VectorArithmeticSample(),
            new DotProjectionSample(),
            new CrossPerpendicularSample(),
            new RotationReflectionSample(),
            new LinesRaysSegmentsSample(),
            new ShapesCurvesTessellationSample(),
        };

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

        return rendered;
    }

    private static void RenderAnimation(AnimatedScene scene, string outputDir, Options options)
    {
        string animationsDir = Path.Combine(outputDir, "animations");
        float seconds = options.Seconds ?? scene.Duration;
        Console.WriteLine(string.Format(
            CultureInfo.InvariantCulture, "Scene '{0}' ({1:0.##} s, scale {2:0.##})", scene.Id, seconds, options.Scale));

        (string png, string svg) = AnimationExporter.ExportKeyframeSheet(scene, animationsDir, seconds, options.Scale);
        Console.WriteLine("  wrote " + png);
        Console.WriteLine("  wrote " + svg);

        if (options.Frames)
        {
            string framesDir = Path.Combine(animationsDir, scene.Id, "frames");
            int count = AnimationExporter.ExportFrames(scene, framesDir, seconds, options.Fps, options.Scale);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  wrote {0} frames to {1}", count, framesDir));
            AnimationExporter.PrintFfmpegCommands(framesDir, animationsDir, scene.Id, options.Fps);
        }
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

    private static AnimatedScene[] AllScenes() => [new EpicyclesDemo(), new TransformsDemo(), new RaycastDemo(), new HullDemo()];

    /// <summary>Parsed command-line options.</summary>
    private sealed class Options
    {
        public string OutputDirectory { get; private set; } = "output";
        public List<string> Filters { get; } = [];
        public List<AnimatedScene> Scenes { get; } = [];
        public bool Frames { get; private set; }
        public int Fps { get; private set; } = 30;
        public float? Seconds { get; private set; }
        public float Scale { get; private set; } = 1f;
        public bool Help { get; private set; }

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                switch (arg)
                {
                    case "--help" or "-h" or "/?":
                        o.Help = true;
                        break;
                    case "--out":
                        o.OutputDirectory = Next(args, ref i, arg);
                        break;
                    case "--scene":
                        AddScenes(o, Next(args, ref i, arg));
                        break;
                    case "--frames":
                        o.Frames = true;
                        break;
                    case "--fps":
                        o.Fps = (int)ParseNumber(Next(args, ref i, arg), arg, 1f, 240f);
                        break;
                    case "--seconds":
                        o.Seconds = ParseNumber(Next(args, ref i, arg), arg, 0.1f, 600f);
                        break;
                    case "--scale":
                        o.Scale = ParseNumber(Next(args, ref i, arg), arg, 0.25f, 8f);
                        break;
                    default:
                        if (arg.StartsWith("--", StringComparison.Ordinal))
                        {
                            throw new FormatException("Unknown option '" + arg + "'.");
                        }

                        if (LooksLikePath(arg))
                        {
                            o.OutputDirectory = arg;
                        }
                        else
                        {
                            o.Filters.Add(arg);
                        }

                        break;
                }
            }

            if (o.Frames && o.Scenes.Count == 0)
            {
                throw new FormatException("--frames needs --scene.");
            }

            return o;
        }

        private static void AddScenes(Options o, string name)
        {
            AnimatedScene[] all = AllScenes();
            if (name.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                o.Scenes.AddRange(all);
                return;
            }

            foreach (AnimatedScene scene in all)
            {
                if (scene.Id.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    o.Scenes.Add(scene);
                    return;
                }
            }

            throw new FormatException("Unknown scene '" + name + "'. Use epicycles, transforms, raycast, hull, or all.");
        }

        private static string Next(string[] args, ref int i, string option) =>
            i + 1 < args.Length ? args[++i] : throw new FormatException(option + " needs a value.");

        private static float ParseNumber(string text, string option, float min, float max)
        {
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || value < min || value > max)
            {
                throw new FormatException(string.Format(
                    CultureInfo.InvariantCulture, "{0} must be a number from {1} to {2}, but was '{3}'.", option, min, max, text));
            }

            return value;
        }

        // ".\output", "./output", "out\renders", "C:\renders" are folders; "dot" is a sample filter.
        private static bool LooksLikePath(string arg) =>
            arg.StartsWith('.') || arg.Contains('\\') || arg.Contains('/') || Path.IsPathRooted(arg);
    }
}
