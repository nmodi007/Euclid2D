using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// The contact manifold of two overlapping shapes: the collision normal, the penetration depth,
/// and one or two contact points.
/// </summary>
/// <remarks>
/// <para>
/// Produced by the <c>Intersection2D.TryIntersect</c> methods. <see cref="Normal"/> is a unit
/// vector pointing from the <b>first</b> shape argument (A) toward the <b>second</b> (B). Moving
/// B by <c>Normal · Depth</c> (or A by the opposite) separates the shapes; splitting the
/// correction between them works too.
/// </para>
/// <para>
/// Shapes are closed regions, so touching shapes produce a manifold with <see cref="Depth"/> 0.
/// Polygon pairs report up to two contact points, which lie on the boundary of the incident
/// shape (Box2D-style clipping); circle pairs report one. When <see cref="ContactCount"/> is 1,
/// <see cref="Contact2"/> equals <see cref="Contact1"/>.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions (y-up). The struct is 32 bytes, so methods take
/// it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Manifold2D
{
    /// <summary>The unit collision normal, pointing from the first shape toward the second.</summary>
    public Vector2D Normal { get; }

    /// <summary>The first contact point.</summary>
    public Point2D Contact1 { get; }

    /// <summary>The second contact point; equal to <see cref="Contact1"/> when <see cref="ContactCount"/> is 1.</summary>
    public Point2D Contact2 { get; }

    /// <summary>The non-negative penetration depth along <see cref="Normal"/>; 0 for shapes that only touch.</summary>
    public float Depth { get; }

    /// <summary>The number of contact points: 1 or 2.</summary>
    public int ContactCount { get; }

    /// <summary>Creates a manifold with one contact point.</summary>
    /// <param name="normal">The collision normal from the first shape to the second. Must be finite and unit length.</param>
    /// <param name="depth">The penetration depth. Must be finite and non-negative.</param>
    /// <param name="contact">The contact point. Must be finite.</param>
    /// <exception cref="ArgumentException">An argument is not finite, or <paramref name="normal"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="depth"/> is negative.</exception>
    public Manifold2D(Vector2D normal, float depth, Point2D contact)
        : this(normal, depth, contact, contact, 1, validate: true)
    {
    }

    /// <summary>Creates a manifold with two contact points.</summary>
    /// <param name="normal">The collision normal from the first shape to the second. Must be finite and unit length.</param>
    /// <param name="depth">The penetration depth. Must be finite and non-negative.</param>
    /// <param name="contact1">The first contact point. Must be finite.</param>
    /// <param name="contact2">The second contact point. Must be finite.</param>
    /// <exception cref="ArgumentException">An argument is not finite, or <paramref name="normal"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="depth"/> is negative.</exception>
    public Manifold2D(Vector2D normal, float depth, Point2D contact1, Point2D contact2)
        : this(normal, depth, contact1, contact2, 2, validate: true)
    {
    }

    private Manifold2D(Vector2D normal, float depth, Point2D contact1, Point2D contact2, int count, bool validate)
    {
        if (validate)
        {
            Math2D.ValidateUnitLength(normal, nameof(normal));
            Math2D.ValidateFinite(depth, nameof(depth));
            if (depth < 0f)
            {
                ThrowNegativeDepth(depth);
            }

            Math2D.ValidateFinite(contact1, count == 1 ? "contact" : nameof(contact1));
            Math2D.ValidateFinite(contact2, nameof(contact2));
        }

        Normal = normal;
        Depth = depth;
        Contact1 = contact1;
        Contact2 = contact2;
        ContactCount = count;
    }

    /// <summary>Creates a one-contact manifold without validation, for query code.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Manifold2D CreateUnchecked(Vector2D normal, float depth, Point2D contact) =>
        new(normal, depth, contact, contact, 1, validate: false);

    /// <summary>Creates a two-contact manifold without validation, for query code.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Manifold2D CreateUnchecked(Vector2D normal, float depth, Point2D contact1, Point2D contact2) =>
        new(normal, depth, contact1, contact2, 2, validate: false);

    /// <summary><see langword="true"/> if all fields are finite, the depth is non-negative, the normal is unit length, and the count is 1 or 2.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Normal.IsValid && Normal.IsNormalized && float.IsFinite(Depth) && Depth >= 0f
            && Contact1.IsValid && Contact2.IsValid && ContactCount is 1 or 2;
    }

    /// <summary>Returns contact point <paramref name="index"/> (0 or 1).</summary>
    /// <param name="index">The contact index, in [0, <see cref="ContactCount"/>).</param>
    /// <returns>The contact point.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside [0, <see cref="ContactCount"/>).</exception>
    public Point2D GetContact(int index)
    {
        if ((uint)index >= (uint)ContactCount)
        {
            ThrowContactIndex(index, ContactCount);
        }

        return index == 0 ? Contact1 : Contact2;
    }

    /// <summary>
    /// Returns the manifold as seen from the other shape: the normal negated, the depth and
    /// contacts unchanged. Used to answer a query with its arguments swapped.
    /// </summary>
    /// <returns>The flipped manifold.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Manifold2D Flip() => new(-Normal, Depth, Contact1, Contact2, ContactCount, validate: false);

    /// <summary>
    /// Returns <see langword="true"/> if the counts match and the normals, depths, and corresponding
    /// contacts each differ by less than <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The manifold to compare with.</param>
    /// <returns><see langword="true"/> if the manifolds are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Manifold2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if the counts match and the normals, depths, and corresponding
    /// contacts each differ by less than <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The manifold to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the manifolds are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Manifold2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in Manifold2D other, float tolerance) =>
        ContactCount == other.ContactCount
        && (Normal - other.Normal).MagnitudeSquared < tolerance * tolerance
        && MathF.Abs(Depth - other.Depth) < tolerance
        && Contact1.DistanceSquaredTo(other.Contact1) < tolerance * tolerance
        && Contact2.DistanceSquaredTo(other.Contact2) < tolerance * tolerance;

    /// <summary>Returns <see langword="true"/> if all fields are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Manifold2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The manifold to compare with.</param>
    /// <returns><see langword="true"/> if the manifolds are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Manifold2D other) =>
        ContactCount == other.ContactCount && Normal.Equals(other.Normal) && Depth.Equals(other.Depth)
        && Contact1.Equals(other.Contact1) && Contact2.Equals(other.Contact2);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Manifold2D)"/>.</summary>
    /// <returns>A hash code for this manifold.</returns>
    public override int GetHashCode() => HashCode.Combine(
        HashCode.Combine(Math2D.NormalizeForHash(Normal.X), Math2D.NormalizeForHash(Normal.Y), Math2D.NormalizeForHash(Depth), ContactCount),
        Math2D.NormalizeForHash(Contact1.X), Math2D.NormalizeForHash(Contact1.Y),
        Math2D.NormalizeForHash(Contact2.X), Math2D.NormalizeForHash(Contact2.Y));

    /// <summary>
    /// Returns the manifold formatted as
    /// <c>Manifold2D { Normal = &lt;x, y&gt;, Depth = d, ContactCount = n, Contact1 = (x, y), Contact2 = (x, y) }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the manifold.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "Manifold2D {{ Normal = {0}, Depth = {1}, ContactCount = {2}, Contact1 = {3}, Contact2 = {4} }}",
        Normal, Depth, ContactCount, Contact1, Contact2);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeDepth(float depth) =>
        throw new ArgumentOutOfRangeException(nameof(depth), depth, "Depth must be non-negative.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowContactIndex(int index, int count) =>
        throw new ArgumentOutOfRangeException(nameof(index), index, $"Contact index must be in [0, {count}).");
}
