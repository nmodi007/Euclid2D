using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable oriented (rotated) rectangle, or OBB, stored as its center, half-extents along
/// its own axes, and a unit x-axis.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. The rectangle's local
/// x-axis is <see cref="AxisX"/>, a unit vector equal to (cos θ, sin θ) for the rotation θ
/// (radians, counter-clockwise from +x). Its local y-axis <see cref="AxisY"/> is
/// <see cref="AxisX"/> rotated +π/2, so the local frame is right-handed like the world frame.
/// See <c>docs/ARCHITECTURE.md</c> §5.6 for why the orientation is stored as an axis rather than
/// an angle.
/// </para>
/// <para>
/// The public constructor validates and does not normalize: <see cref="AxisX"/> must already be
/// unit length and the half-extents must be non-negative. Use <see cref="FromAngle"/> to build one
/// from an angle. <c>default(OrientedRectangle2D)</c> has a zero axis and is not valid.
/// </para>
/// <para>
/// Equality (<c>==</c>, <see cref="Equals(OrientedRectangle2D)"/>, <see cref="GetHashCode"/>)
/// is exact and compares the stored fields, so the same region described with an axis rotated by
/// π (and the same extents) is not equal. Use
/// <see cref="ApproximatelyEquals(in OrientedRectangle2D)"/> to compare computed values. The
/// struct is 24 bytes, so methods take it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct OrientedRectangle2D : IShape2D
{
    /// <summary>The center of the rectangle.</summary>
    public Point2D Center { get; }

    /// <summary>
    /// Half the width (<c>X</c>, along <see cref="AxisX"/>) and half the height (<c>Y</c>, along
    /// <see cref="AxisY"/>). Both are non-negative for a valid rectangle.
    /// </summary>
    public Vector2D HalfExtents { get; }

    /// <summary>The unit-length local x-axis: (cos θ, sin θ) for the rotation θ.</summary>
    public Vector2D AxisX { get; }

    /// <summary>
    /// Creates an oriented rectangle from its center, half-extents, and unit x-axis.
    /// </summary>
    /// <param name="center">The center. Must be finite.</param>
    /// <param name="halfExtents">Half the width and height along the local axes. Must be finite and non-negative.</param>
    /// <param name="axisX">The local x-axis. Must be finite and unit length (see <see cref="Vector2D.IsNormalized"/>).</param>
    /// <exception cref="ArgumentException">An argument is not finite, or <paramref name="axisX"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A component of <paramref name="halfExtents"/> is negative.</exception>
    public OrientedRectangle2D(Point2D center, Vector2D halfExtents, Vector2D axisX)
    {
        Math2D.ValidateFinite(center, nameof(center));
        ValidateHalfExtents(halfExtents);
        Math2D.ValidateUnitLength(axisX, nameof(axisX));

        Center = center;
        HalfExtents = halfExtents;
        AxisX = axisX;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private OrientedRectangle2D(Point2D center, Vector2D halfExtents, Vector2D axisX, bool _)
    {
        Center = center;
        HalfExtents = halfExtents;
        AxisX = axisX;
    }

    /// <summary>
    /// Creates an oriented rectangle without validation. Intended for internal code whose
    /// results are already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static OrientedRectangle2D CreateUnchecked(Point2D center, Vector2D halfExtents, Vector2D axisX) =>
        new(center, halfExtents, axisX, false);

    // ---- Factories ----

    /// <summary>
    /// Creates an oriented rectangle rotated by <paramref name="radians"/>, measured
    /// counter-clockwise from +x.
    /// </summary>
    /// <param name="center">The center. Must be finite.</param>
    /// <param name="halfExtents">Half the width and height along the local axes. Must be finite and non-negative.</param>
    /// <param name="radians">The rotation in radians (positive = counter-clockwise). Must be finite.</param>
    /// <returns>The rectangle with <c>AxisX = (cos θ, sin θ)</c>.</returns>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A component of <paramref name="halfExtents"/> is negative.</exception>
    public static OrientedRectangle2D FromAngle(Point2D center, Vector2D halfExtents, float radians)
    {
        Math2D.ValidateFinite(center, nameof(center));
        ValidateHalfExtents(halfExtents);
        Math2D.ValidateFinite(radians, nameof(radians));

        (float sin, float cos) = MathF.SinCos(radians);
        return CreateUnchecked(center, halfExtents, Vector2D.CreateUnchecked(cos, sin));
    }

    /// <summary>
    /// Creates the unrotated oriented rectangle covering the same region as an axis-aligned
    /// rectangle (<c>AxisX = +x</c>).
    /// </summary>
    /// <param name="rectangle">The axis-aligned rectangle.</param>
    /// <returns>The equivalent oriented rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OrientedRectangle2D FromRectangle(in Rectangle2D rectangle) =>
        CreateUnchecked(rectangle.Center, rectangle.Size * 0.5f, Vector2D.UnitX);

    // ---- Properties ----

    /// <summary>
    /// <see langword="true"/> if all fields are finite, the half-extents are non-negative, and
    /// <see cref="AxisX"/> is unit length.
    /// </summary>
    /// <remarks><c>default(OrientedRectangle2D)</c>, whose axis is zero, is not valid.</remarks>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center.IsValid && HalfExtents.IsValid && HalfExtents.X >= 0f && HalfExtents.Y >= 0f
            && AxisX.IsValid && AxisX.IsNormalized;
    }

    /// <summary>The unit local y-axis: <see cref="AxisX"/> rotated +π/2 (counter-clockwise).</summary>
    public Vector2D AxisY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AxisX.PerpendicularLeft();
    }

    /// <summary>The rotation in radians, counter-clockwise from +x, in the range (−π, π].</summary>
    public float Rotation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AxisX.Angle;
    }

    /// <summary>The full extent along <see cref="AxisX"/>: <c>2 · HalfExtents.X</c>.</summary>
    public float Width
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 2f * HalfExtents.X;
    }

    /// <summary>The full extent along <see cref="AxisY"/>: <c>2 · HalfExtents.Y</c>.</summary>
    public float Height
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 2f * HalfExtents.Y;
    }

    /// <summary>The area, <c>Width · Height</c>.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 4f * HalfExtents.X * HalfExtents.Y;
    }

    /// <summary>The perimeter, <c>2 · (Width + Height)</c>.</summary>
    public float Perimeter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 4f * (HalfExtents.X + HalfExtents.Y);
    }

    /// <summary>The centroid, which is the <see cref="Center"/>.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center;
    }

    /// <summary>The smallest axis-aligned rectangle containing the oriented rectangle.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            Vector2D axisY = AxisY;
            var extent = Vector2D.CreateUnchecked(
                MathF.Abs(AxisX.X) * HalfExtents.X + MathF.Abs(axisY.X) * HalfExtents.Y,
                MathF.Abs(AxisX.Y) * HalfExtents.X + MathF.Abs(axisY.Y) * HalfExtents.Y);
            return Rectangle2D.CreateUnchecked(Center - extent, Center + extent);
        }
    }

    // ---- Local frame ----

    /// <summary>
    /// Converts a world point to the rectangle's local frame: coordinates along
    /// <see cref="AxisX"/> and <see cref="AxisY"/>, relative to <see cref="Center"/>.
    /// </summary>
    /// <param name="point">The world point.</param>
    /// <returns>The local coordinates as a vector from the center; inside the rectangle when <c>|x| ≤ HalfExtents.X</c> and <c>|y| ≤ HalfExtents.Y</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D ToLocal(Point2D point)
    {
        Vector2D offset = point - Center;
        return Vector2D.CreateUnchecked(Vector2D.Dot(offset, AxisX), Vector2D.Dot(offset, AxisY));
    }

    /// <summary>Converts local coordinates (see <see cref="ToLocal"/>) back to a world point.</summary>
    /// <param name="local">The coordinates along <see cref="AxisX"/> and <see cref="AxisY"/>, relative to the center.</param>
    /// <returns>The world point <c>Center + local.X · AxisX + local.Y · AxisY</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D FromLocal(Vector2D local) => Center + AxisX * local.X + AxisY * local.Y;

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the rectangle or on
    /// its boundary.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the point's local coordinates are within the half-extents.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Point2D point)
    {
        Vector2D local = ToLocal(point);
        return MathF.Abs(local.X) <= HalfExtents.X && MathF.Abs(local.Y) <= HalfExtents.Y;
    }

    /// <summary>
    /// Returns the point of the rectangle nearest to <paramref name="point"/>: the point itself if
    /// it is inside, otherwise the nearest point on the boundary.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D ClosestPoint(Point2D point)
    {
        Vector2D local = ToLocal(point);
        float x = local.X;
        float y = local.Y;
        if (MathF.Abs(x) <= HalfExtents.X && MathF.Abs(y) <= HalfExtents.Y)
        {
            return point;
        }

        return FromLocal(Vector2D.CreateUnchecked(
            Math2D.Clamp(x, -HalfExtents.X, HalfExtents.X),
            Math2D.Clamp(y, -HalfExtents.Y, HalfExtents.Y)));
    }

    /// <summary>
    /// Writes the four corners into <paramref name="destination"/> in counter-clockwise order,
    /// starting at the corner at local (−x, −y): local bottom-left, bottom-right, top-right,
    /// top-left.
    /// </summary>
    /// <remarks>The corners form a counter-clockwise polygon with positive signed area.</remarks>
    /// <param name="destination">The buffer to write to. Must have room for at least 4 points; only the first 4 are written.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is shorter than 4.</exception>
    public void GetCorners(Span<Point2D> destination)
    {
        if (destination.Length < 4)
        {
            ThrowCornersTooShort(destination.Length);
        }

        Vector2D x = AxisX * HalfExtents.X;
        Vector2D y = AxisY * HalfExtents.Y;
        destination[0] = Center - x - y;
        destination[1] = Center + x - y;
        destination[2] = Center + x + y;
        destination[3] = Center - x + y;
    }

    // ---- Transformations ----

    /// <summary>Returns this rectangle moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated rectangle, with the same extents and rotation.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public OrientedRectangle2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(Center + offset, HalfExtents, AxisX);
    }

    /// <summary>
    /// Returns this rectangle rotated about its center by <paramref name="radians"/>; positive
    /// angles rotate counter-clockwise.
    /// </summary>
    /// <remarks>The new axis is renormalized, so repeated rotation does not drift from unit length.</remarks>
    /// <param name="radians">The rotation angle in radians. Must be finite.</param>
    /// <returns>The rotated rectangle.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    public OrientedRectangle2D Rotate(float radians) =>
        CreateUnchecked(Center, HalfExtents, AxisX.Rotate(radians).Normalize());

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the centers, half-extents, and axes each differ by less
    /// than <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns><see langword="true"/> if the stored fields are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in OrientedRectangle2D other) =>
        Center.ApproximatelyEquals(other.Center)
        && HalfExtents.ApproximatelyEquals(other.HalfExtents)
        && AxisX.ApproximatelyEquals(other.AxisX);

    /// <summary>
    /// Returns <see langword="true"/> if the centers, half-extents, and axes each differ by less
    /// than <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the stored fields are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in OrientedRectangle2D other, float tolerance) =>
        Center.ApproximatelyEquals(other.Center, tolerance)
        && HalfExtents.ApproximatelyEquals(other.HalfExtents, tolerance)
        && AxisX.ApproximatelyEquals(other.AxisX, tolerance);

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the rectangle into its stored fields.</summary>
    /// <param name="center">The center.</param>
    /// <param name="halfExtents">The half-extents.</param>
    /// <param name="axisX">The unit local x-axis.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D center, out Vector2D halfExtents, out Vector2D axisX)
    {
        center = Center;
        halfExtents = HalfExtents;
        axisX = AxisX;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the centers, half-extents, and axes are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in OrientedRectangle2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns><see langword="true"/> if the rectangles are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(OrientedRectangle2D other) =>
        Center.Equals(other.Center) && HalfExtents.Equals(other.HalfExtents) && AxisX.Equals(other.AxisX);

    /// <summary>Returns a hash code consistent with <see cref="Equals(OrientedRectangle2D)"/>.</summary>
    /// <returns>A hash code for this rectangle.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Center.X), Math2D.NormalizeForHash(Center.Y),
        Math2D.NormalizeForHash(HalfExtents.X), Math2D.NormalizeForHash(HalfExtents.Y),
        Math2D.NormalizeForHash(AxisX.X), Math2D.NormalizeForHash(AxisX.Y));

    /// <summary>
    /// Returns the rectangle formatted as
    /// <c>OrientedRectangle2D { Center = (x, y), HalfExtents = &lt;x, y&gt;, AxisX = &lt;x, y&gt; }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the rectangle.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "OrientedRectangle2D {{ Center = {0}, HalfExtents = {1}, AxisX = {2} }}",
        Center, HalfExtents, AxisX);

    // ---- Validation & throw helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateHalfExtents(Vector2D halfExtents)
    {
        Math2D.ValidateFinite(halfExtents, nameof(halfExtents));
        if (halfExtents.X < 0f || halfExtents.Y < 0f)
        {
            ThrowNegativeHalfExtents(halfExtents);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeHalfExtents(Vector2D halfExtents) =>
        throw new ArgumentOutOfRangeException(
            nameof(halfExtents), $"Half-extents must be non-negative, but was {halfExtents}.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowCornersTooShort(int length) =>
        throw new ArgumentException($"Destination must have room for 4 corners, but its length is {length}.", "destination");
}
