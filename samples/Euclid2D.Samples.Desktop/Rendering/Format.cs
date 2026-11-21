using System.Globalization;
using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>Number formatting for labels, independent of the machine's culture.</summary>
    internal static class Format
    {
        /// <summary>The culture used for all label text.</summary>
        public static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        /// <summary>Formats a number with up to two decimals, for example <c>3.5</c> or <c>-1.25</c>.</summary>
        public static string Num(float value) => value.ToString("0.##", Culture);

        /// <summary>Formats a point as <c>(x, y)</c>.</summary>
        public static string Pt(Point2D p) => "(" + Num(p.X) + ", " + Num(p.Y) + ")";

        /// <summary>Formats a vector as <c>&lt;x, y&gt;</c>, the usual physics notation for components.</summary>
        public static string Vec(Vector2D v) => "<" + Num(v.X) + ", " + Num(v.Y) + ">";

        /// <summary>Formats an angle given in radians as whole degrees, for example <c>37°</c>.</summary>
        public static string Deg(float radians) => (radians * (180f / System.MathF.PI)).ToString("0", Culture) + "°";
    }
}
