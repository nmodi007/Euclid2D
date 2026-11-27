using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable axis-aligned rectangle (AABB), stored as its minimum and maximum corners.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up, so <see cref="Min"/> is
/// the bottom-left corner and <see cref="Max"/> is the top-right corner. The rectangle is a
/// closed region: points on its edges are contained, and rectangles that only touch overlap.
/// </para>
/// <para>
/// The public constructor validates and does not normalize: it requires finite corners with
/// <c>Min.X ≤ Max.X</c> and <c>Min.Y ≤ Max.Y</c>. Use <see cref="FromCorners"/> to build a
/// rectangle from any two opposite corners. A zero-width or zero-height rectangle is valid (see
/// <see cref="IsDegenerate"/>); <c>default(Rectangle2D)</c> is the zero-size rectangle at the origin.
/// </para>
/// <para>
/// Equality (<c>==</c>, <see cref="Equals(Rectangle2D)"/>, <see cref="GetHashCode"/>) is exact.
/// Use <see cref="ApproximatelyEquals(in Rectangle2D)"/> to compare computed values. The struct is
/// 16 bytes, so methods take it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Rectangle2D : IShape2D
{
    /// <summary>The minimum (bottom-left, in y-up coordinates) corner.</summary>
    public Point2D Min { get; }

    /// <summary>The maximum (top-right, in y-up coordinates) corner.</summary>
    public Point2D Max { get; }

    /// <summary>
    /// Creates the rectangle with corners <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    /// <param name="min">The minimum (bottom-left) corner. Must be finite.</param>
    /// <param name="max">The maximum (top-right) corner. Must be finite, and not below or left of <paramref name="min"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="min"/> or <paramref name="max"/> is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><c>min.X &gt; max.X</c> or <c>min.Y &gt; max.Y</c>. Use <see cref="FromCorners"/> to order arbitrary corners.</exception>
    public Rectangle2D(Point2D min, Point2D max)
    {
        Math2D.ValidateFinite(min, nameof(min));
        Math2D.ValidateFinite(max, nameof(max));
        if (min.X > max.X || min.Y > max.Y)
        {
            ThrowInverted(min, max);
        }

        Min = min;
        Max = max;
    }

    /// <summary>
    /// Creates the rectangle with minimum corner (<paramref name="x"/>, <paramref name="y"/>) and
    /// the given size.
    /// </summary>
    /// <param name="x">The x-coordinate of the left edge. Must be finite.</param>
    /// <param name="y">The y-coordinate of the bottom edge (y-up). Must be finite.</param>
    /// <param name="width">The extent along +x. Must be finite and non-negative.</param>
    /// <param name="height">The extent along +y. Must be finite and non-negative.</param>
    /// <exception cref="ArgumentException">An argument is not finite, or the far corner overflows to infinity.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is negative.</exception>
    public Rectangle2D(float x, float y, float width, float height)
    {
        Math2D.ValidateFinite(x, nameof(x));
        Math2D.ValidateFinite(y, nameof(y));
        Math2D.ValidateFinite(width, nameof(width));
        Math2D.ValidateFinite(height, nameof(height));
        ValidateNonNegative(width, nameof(width));
        ValidateNonNegative(height, nameof(height));
        Math2D.ValidateFinite(x + width, nameof(width));
        Math2D.ValidateFinite(y + height, nameof(height));

        Min = Point2D.CreateUnchecked(x, y);
        Max = Point2D.CreateUnchecked(x + width, y + height);
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Rectangle2D(Point2D min, Point2D max, bool _)
    {
        Min = min;
        Max = max;
    }

    /// <summary>
    /// Creates a rectangle without validating its corners. Intended for internal code whose
    /// results are already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Rectangle2D CreateUnchecked(Point2D min, Point2D max) => new(min, max, false);

    // ---- Factories ----

    /// <summary>
    /// Creates the rectangle spanned by two opposite corners given in any order.
    /// </summary>
    /// <remarks>
    /// This is the normalizing factory: for example, a rectangle dragged from the top-right to
    /// the bottom-left produces the same result as one dragged the other way.
    /// </remarks>
    /// <param name="a">One corner. Must be finite.</param>
    /// <param name="b">The opposite corner. Must be finite.</param>
    /// <returns>The rectangle with <c>Min</c> = component-wise minimum and <c>Max</c> = component-wise maximum.</returns>
    /// <exception cref="ArgumentException"><paramref name="a"/> or <paramref name="b"/> is not finite.</exception>
    public static Rectangle2D FromCorners(Point2D a, Point2D b)
    {
        Math2D.ValidateFinite(a, nameof(a));
        Math2D.ValidateFinite(b, nameof(b));

        return CreateUnchecked(
            Point2D.CreateUnchecked(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y)),
            Point2D.CreateUnchecked(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y)));
    }

    /// <summary>
    /// Creates the rectangle centered on <paramref name="center"/> with the given width and height.
    /// </summary>
    /// <param name="center">The center point. Must be finite.</param>
    /// <param name="size">The width (<c>X</c>) and height (<c>Y</c>). Both must be finite and non-negative.</param>
    /// <returns>The rectangle from <c>center − size/2</c> to <c>center + size/2</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="center"/> or <paramref name="size"/> is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A component of <paramref name="size"/> is negative.</exception>
    public static Rectangle2D FromCenterAndSize(Point2D center, Vector2D size)
    {
        Math2D.ValidateFinite(center, nameof(center));
        Math2D.ValidateFinite(size, nameof(size));
        if (size.X < 0f || size.Y < 0f)
        {
            ThrowNegativeSize(size);
        }

        Vector2D half = size * 0.5f;
        return CreateUnchecked(center - half, center + half);
    }

    /// <summary>
    /// Returns the smallest rectangle containing every point in <paramref name="points"/> (the
    /// tight axis-aligned bounding box).
    /// </summary>
    /// <param name="points">The points to bound. Must contain at least one point, and every point must be finite.</param>
    /// <returns>The bounding rectangle. A single point gives a zero-size rectangle at that point.</returns>
    /// <exception cref="ArgumentException"><paramref name="points"/> is empty or contains a non-finite point.</exception>
    public static Rectangle2D FromPoints(ReadOnlySpan<Point2D> points)
    {
        if (points.IsEmpty)
        {
            ThrowEmptyPoints();
        }

        Point2D first = points[0];
        Math2D.ValidateFinite(first, nameof(points));
        float minX = first.X, minY = first.Y, maxX = first.X, maxY = first.Y;

        for (int i = 1; i < points.Length; i++)
        {
            Point2D p = points[i];
            Math2D.ValidateFinite(p, nameof(points));
            minX = MathF.Min(minX, p.X);
            minY = MathF.Min(minY, p.Y);
            maxX = MathF.Max(maxX, p.X);
            maxY = MathF.Max(maxY, p.Y);
        }

        return CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
    }

    // ---- Properties ----

    /// <summary>
    /// <see langword="true"/> if both corners are finite and <c>Min ≤ Max</c> on both axes.
    /// </summary>
    /// <remarks>Rectangles built with the public constructor or the factories are always valid.</remarks>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Min.IsValid && Max.IsValid && Min.X <= Max.X && Min.Y <= Max.Y;
    }

    /// <summary>The extent along x: <c>Max.X − Min.X</c>. Never negative for a valid rectangle.</summary>
    public float Width
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Max.X - Min.X;
    }

    /// <summary>The extent along y: <c>Max.Y − Min.Y</c>. Never negative for a valid rectangle.</summary>
    public float Height
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Max.Y - Min.Y;
    }

    /// <summary>The size as a vector: &lt;<see cref="Width"/>, <see cref="Height"/>&gt;, the diagonal from <see cref="Min"/> to <see cref="Max"/>.</summary>
    public Vector2D Size
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Max - Min;
    }

    /// <summary>The center point.</summary>
    public Point2D Center
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Point2D.Midpoint(Min, Max);
    }

    /// <summary>
    /// <see langword="true"/> if the width or height is less than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5), so the rectangle has (nearly) zero area and
    /// behaves as a segment or a point.
    /// </summary>
    public bool IsDegenerate
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Width < Math2D.DefaultTolerance || Height < Math2D.DefaultTolerance;
    }

    /// <summary>The area, <c>Width · Height</c>.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Width * Height;
    }

    /// <summary>The perimeter, <c>2 · (Width + Height)</c>.</summary>
    public float Perimeter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 2f * (Width + Height);
    }

    /// <summary>The centroid, which for a rectangle is its <see cref="Center"/>.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center;
    }

    /// <summary>The bounding rectangle, which is this rectangle itself.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => this;
    }

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the rectangle or on
    /// its boundary.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if <c>Min ≤ point ≤ Max</c> on both axes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Point2D point) =>
        point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;

    /// <summary>
    /// Returns the point of the rectangle nearest to <paramref name="point"/>: the point itself
    /// if it is inside, otherwise the nearest point on the boundary.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The point with each coordinate clamped to the rectangle's extent.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D ClosestPoint(Point2D point) => Point2D.CreateUnchecked(
        point.X < Min.X ? Min.X : point.X > Max.X ? Max.X : point.X,
        point.Y < Min.Y ? Min.Y : point.Y > Max.Y ? Max.Y : point.Y);

    // ---- Rectangle relations ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="other"/> lies entirely inside this
    /// rectangle; shared edges count as inside.
    /// </summary>
    /// <param name="other">The rectangle to test.</param>
    /// <returns><see langword="true"/> if every point of <paramref name="other"/> is contained in this rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(in Rectangle2D other) =>
        other.Min.X >= Min.X && other.Max.X <= Max.X && other.Min.Y >= Min.Y && other.Max.Y <= Max.Y;

    /// <summary>
    /// Returns <see langword="true"/> if the two rectangles share at least one point. Rectangles
    /// that only touch along an edge or at a corner overlap.
    /// </summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns><see langword="true"/> if the closed rectangles intersect.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(in Rectangle2D other) =>
        Min.X <= other.Max.X && other.Min.X <= Max.X && Min.Y <= other.Max.Y && other.Min.Y <= Max.Y;

    /// <summary>
    /// Returns the overlap region of the two rectangles, if they overlap.
    /// </summary>
    /// <param name="other">The other rectangle.</param>
    /// <param name="intersection">
    /// When this method returns <see langword="true"/>, the overlap region; rectangles that only
    /// touch give a zero-width or zero-height rectangle. Otherwise <c>default</c>.
    /// </param>
    /// <returns><see langword="true"/> if the rectangles overlap (see <see cref="Overlaps"/>).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryIntersect(in Rectangle2D other, out Rectangle2D intersection)
    {
        float minX = MathF.Max(Min.X, other.Min.X);
        float minY = MathF.Max(Min.Y, other.Min.Y);
        float maxX = MathF.Min(Max.X, other.Max.X);
        float maxY = MathF.Min(Max.Y, other.Max.Y);
        if (minX > maxX || minY > maxY)
        {
            intersection = default;
            return false;
        }

        intersection = CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
        return true;
    }

    /// <summary>
    /// Returns the smallest rectangle containing both this rectangle and <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns>The union bounding rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Rectangle2D Union(in Rectangle2D other) => CreateUnchecked(
        Point2D.CreateUnchecked(MathF.Min(Min.X, other.Min.X), MathF.Min(Min.Y, other.Min.Y)),
        Point2D.CreateUnchecked(MathF.Max(Max.X, other.Max.X), MathF.Max(Max.Y, other.Max.Y)));

    /// <summary>
    /// Returns the smallest rectangle containing both this rectangle and <paramref name="point"/>.
    /// </summary>
    /// <param name="point">The point to include. Must be finite.</param>
    /// <returns>This rectangle grown, if necessary, to include the point.</returns>
    /// <exception cref="ArgumentException"><paramref name="point"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Rectangle2D Union(Point2D point)
    {
        Math2D.ValidateFinite(point, nameof(point));

        return CreateUnchecked(
            Point2D.CreateUnchecked(MathF.Min(Min.X, point.X), MathF.Min(Min.Y, point.Y)),
            Point2D.CreateUnchecked(MathF.Max(Max.X, point.X), MathF.Max(Max.Y, point.Y)));
    }

    // ---- Transformations ----

    /// <summary>
    /// Returns this rectangle grown by <paramref name="margin"/> on every side (or shrunk, for a
    /// negative margin).
    /// </summary>
    /// <param name="margin">The distance to move each edge outward. Must be finite. May be negative, but not so negative that the rectangle would invert.</param>
    /// <returns>The rectangle from <c>Min − (margin, margin)</c> to <c>Max + (margin, margin)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="margin"/> is not finite, or the result overflows to infinity.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A negative <paramref name="margin"/> exceeds half the width or height.</exception>
    public Rectangle2D Expand(float margin)
    {
        Math2D.ValidateFinite(margin, nameof(margin));

        var offset = Vector2D.CreateUnchecked(margin, margin);
        Point2D min = Min - offset;
        Point2D max = Max + offset;
        Math2D.ValidateFinite(min, nameof(margin));
        Math2D.ValidateFinite(max, nameof(margin));
        if (min.X > max.X || min.Y > max.Y)
        {
            ThrowExpandInverts(margin);
        }

        return CreateUnchecked(min, max);
    }

    /// <summary>
    /// Returns this rectangle moved by <paramref name="offset"/>.
    /// </summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated rectangle, with the same size.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Rectangle2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(Min + offset, Max + offset);
    }

    /// <summary>
    /// Writes the four corners into <paramref name="destination"/> in counter-clockwise order
    /// (y-up), starting at <see cref="Min"/>: bottom-left, bottom-right, top-right, top-left.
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

        destination[0] = Min;
        destination[1] = Point2D.CreateUnchecked(Max.X, Min.Y);
        destination[2] = Max;
        destination[3] = Point2D.CreateUnchecked(Min.X, Max.Y);
    }

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the corresponding corners of the two rectangles are each
    /// closer than <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns><see langword="true"/> if both corners are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Rectangle2D other) =>
        Min.ApproximatelyEquals(other.Min) && Max.ApproximatelyEquals(other.Max);

    /// <summary>
    /// Returns <see langword="true"/> if the corresponding corners of the two rectangles are each
    /// closer than <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <param name="tolerance">The maximum distance, in length units, between corresponding corners. Must be non-negative.</param>
    /// <returns><see langword="true"/> if both corners are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Rectangle2D other, float tolerance) =>
        Min.ApproximatelyEquals(other.Min, tolerance) && Max.ApproximatelyEquals(other.Max, tolerance);

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the rectangle into its corners.</summary>
    /// <param name="min">The minimum (bottom-left) corner.</param>
    /// <param name="max">The maximum (top-right) corner.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D min, out Point2D max)
    {
        min = Min;
        max = Max;
    }

    /// <summary>
    /// Returns <see langword="true"/> if both corners are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Rectangle2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns><see langword="true"/> if the rectangles are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Rectangle2D other) => Min.Equals(other.Min) && Max.Equals(other.Max);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Rectangle2D)"/>.</summary>
    /// <returns>A hash code for this rectangle.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Min.X), Math2D.NormalizeForHash(Min.Y),
        Math2D.NormalizeForHash(Max.X), Math2D.NormalizeForHash(Max.Y));

    /// <summary>
    /// Returns the rectangle formatted as <c>Rectangle2D { Min = (x, y), Max = (x, y) }</c> using
    /// the invariant culture.
    /// </summary>
    /// <returns>A string representation of the rectangle.</returns>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "Rectangle2D {{ Min = {0}, Max = {1} }}", Min, Max);

    // ---- Validation & throw helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateNonNegative(float value, string paramName)
    {
        if (value < 0f)
        {
            ThrowNegative(value, paramName);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegative(float value, string paramName) =>
        throw new ArgumentOutOfRangeException(paramName, value, "Value must be non-negative.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInverted(Point2D min, Point2D max) =>
        throw new ArgumentOutOfRangeException(
            nameof(max),
            $"Max {max} must not be below or left of Min {min}. Use Rectangle2D.FromCorners to order arbitrary corners.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeSize(Vector2D size) =>
        throw new ArgumentOutOfRangeException(nameof(size), $"Size components must be non-negative, but was {size}.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowEmptyPoints() =>
        throw new ArgumentException("At least one point is required.", "points");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowExpandInverts(float margin) =>
        throw new ArgumentOutOfRangeException(
            nameof(margin), margin, "A negative margin must not exceed half the rectangle's width or height.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowCornersTooShort(int length) =>
        throw new ArgumentException($"Destination must have room for 4 corners, but its length is {length}.", "destination");
}
