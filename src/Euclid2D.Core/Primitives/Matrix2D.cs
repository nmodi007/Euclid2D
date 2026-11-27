using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable 2D affine transformation (rotation, scale, shear, and translation), stored as
/// the top two rows of a 3×3 matrix whose last row is (0, 0, 1).
/// </summary>
/// <remarks>
/// <para>
/// <b>Column-vector convention.</b> A point is transformed as <c>p′ = M · p</c>:
/// </para>
/// <code>
/// | x′ |   | M11 M12 M13 |   | x |        x′ = M11·x + M12·y + M13
/// | y′ | = | M21 M22 M23 | · | y |        y′ = M21·x + M22·y + M23
/// | 1  |   |  0   0   1  |   | 1 |
/// </code>
/// <para>
/// The first two columns are the images of the unit vectors +x and +y, and (<see cref="M13"/>,
/// <see cref="M23"/>) is the translation. The fields map one-to-one onto SkiaSharp's
/// <c>SKMatrix</c> (ScaleX, SkewX, TransX / SkewY, ScaleY, TransY) and onto Unity's column-vector
/// matrices. This differs from <see cref="System.Numerics.Matrix3x2"/>, which uses row vectors.
/// </para>
/// <para>
/// <b>Composition order.</b> <c>A * B</c> applies <c>B</c> first, then <c>A</c>:
/// <c>(A * B).TransformPoint(p) == A.TransformPoint(B.TransformPoint(p))</c>.
/// <see cref="CreateTRS"/> is therefore <c>Translation * Rotation * Scale</c>: scale first,
/// then rotate, then translate.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up, with rotation angles in
/// radians and positive angles rotating counter-clockwise. A transform with a negative
/// <see cref="Determinant"/> mirrors the plane and reverses winding order.
/// </para>
/// <para>
/// Equality (<c>==</c>, <see cref="Equals(Matrix2D)"/>, <see cref="GetHashCode"/>) is exact. Use
/// <see cref="ApproximatelyEquals(in Matrix2D)"/> to compare computed values. The struct is 24
/// bytes, so methods take it by <see langword="in"/>. <c>default(Matrix2D)</c> is the all-zero
/// matrix, not the identity; use <see cref="Identity"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Matrix2D
{
    /// <summary>Row 1, column 1: the x-component of the transformed +x unit vector.</summary>
    public float M11 { get; }

    /// <summary>Row 1, column 2: the x-component of the transformed +y unit vector.</summary>
    public float M12 { get; }

    /// <summary>Row 1, column 3: the x-translation.</summary>
    public float M13 { get; }

    /// <summary>Row 2, column 1: the y-component of the transformed +x unit vector.</summary>
    public float M21 { get; }

    /// <summary>Row 2, column 2: the y-component of the transformed +y unit vector.</summary>
    public float M22 { get; }

    /// <summary>Row 2, column 3: the y-translation.</summary>
    public float M23 { get; }

    /// <summary>
    /// Creates a matrix from its six elements, in row-major order.
    /// </summary>
    /// <param name="m11">Row 1, column 1. Must be finite.</param>
    /// <param name="m12">Row 1, column 2. Must be finite.</param>
    /// <param name="m13">Row 1, column 3 (x-translation). Must be finite.</param>
    /// <param name="m21">Row 2, column 1. Must be finite.</param>
    /// <param name="m22">Row 2, column 2. Must be finite.</param>
    /// <param name="m23">Row 2, column 3 (y-translation). Must be finite.</param>
    /// <exception cref="ArgumentException">An element is NaN or infinite.</exception>
    public Matrix2D(float m11, float m12, float m13, float m21, float m22, float m23)
    {
        Math2D.ValidateFinite(m11, nameof(m11));
        Math2D.ValidateFinite(m12, nameof(m12));
        Math2D.ValidateFinite(m13, nameof(m13));
        Math2D.ValidateFinite(m21, nameof(m21));
        Math2D.ValidateFinite(m22, nameof(m22));
        Math2D.ValidateFinite(m23, nameof(m23));

        M11 = m11;
        M12 = m12;
        M13 = m13;
        M21 = m21;
        M22 = m22;
        M23 = m23;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Matrix2D(float m11, float m12, float m13, float m21, float m22, float m23, bool _)
    {
        M11 = m11;
        M12 = m12;
        M13 = m13;
        M21 = m21;
        M22 = m22;
        M23 = m23;
    }

    /// <summary>
    /// Creates a matrix without validating its elements. Intended for internal code whose
    /// results are already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Matrix2D CreateUnchecked(float m11, float m12, float m13, float m21, float m22, float m23) =>
        new(m11, m12, m13, m21, m22, m23, false);

    // ---- Factories ----

    /// <summary>The identity transform, which leaves every point and vector unchanged.</summary>
    public static Matrix2D Identity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => CreateUnchecked(1f, 0f, 0f, 0f, 1f, 0f);
    }

    /// <summary>Creates a translation by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>A matrix that moves every point by <paramref name="offset"/> and leaves vectors unchanged.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D CreateTranslation(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(1f, 0f, offset.X, 0f, 1f, offset.Y);
    }

    /// <summary>
    /// Creates a rotation about the origin by <paramref name="radians"/>; positive angles rotate
    /// counter-clockwise.
    /// </summary>
    /// <param name="radians">The rotation angle in radians (positive = counter-clockwise). Must be finite.</param>
    /// <returns>The matrix <c>[cos θ, −sin θ, 0; sin θ, cos θ, 0]</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D CreateRotation(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return CreateUnchecked(cos, -sin, 0f, sin, cos, 0f);
    }

    /// <summary>
    /// Creates a rotation about <paramref name="pivot"/> by <paramref name="radians"/>; positive
    /// angles rotate counter-clockwise. The pivot is left fixed.
    /// </summary>
    /// <param name="radians">The rotation angle in radians (positive = counter-clockwise). Must be finite.</param>
    /// <param name="pivot">The fixed point of the rotation. Must be finite.</param>
    /// <returns>The matrix <c>T(pivot) · R(θ) · T(−pivot)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> or <paramref name="pivot"/> is not finite.</exception>
    public static Matrix2D CreateRotation(float radians, Point2D pivot)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        Math2D.ValidateFinite(pivot, nameof(pivot));
        (float sin, float cos) = MathF.SinCos(radians);
        return CreateUnchecked(
            cos, -sin, pivot.X - (cos * pivot.X - sin * pivot.Y),
            sin, cos, pivot.Y - (sin * pivot.X + cos * pivot.Y));
    }

    /// <summary>Creates a uniform scale about the origin.</summary>
    /// <param name="scale">The scale factor for both axes. Must be finite. Negative values mirror through the origin (a rotation by π); 0 collapses the plane.</param>
    /// <returns>The matrix <c>[s, 0, 0; 0, s, 0]</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="scale"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D CreateScale(float scale)
    {
        Math2D.ValidateFinite(scale, nameof(scale));
        return CreateUnchecked(scale, 0f, 0f, 0f, scale, 0f);
    }

    /// <summary>Creates a non-uniform scale about the origin.</summary>
    /// <param name="scaleX">The scale factor along x. Must be finite. A negative value mirrors across the y-axis.</param>
    /// <param name="scaleY">The scale factor along y. Must be finite. A negative value mirrors across the x-axis.</param>
    /// <returns>The matrix <c>[sx, 0, 0; 0, sy, 0]</c>.</returns>
    /// <exception cref="ArgumentException">A scale factor is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D CreateScale(float scaleX, float scaleY)
    {
        Math2D.ValidateFinite(scaleX, nameof(scaleX));
        Math2D.ValidateFinite(scaleY, nameof(scaleY));
        return CreateUnchecked(scaleX, 0f, 0f, 0f, scaleY, 0f);
    }

    /// <summary>Creates a non-uniform scale about <paramref name="pivot"/>, which is left fixed.</summary>
    /// <param name="scaleX">The scale factor along x. Must be finite.</param>
    /// <param name="scaleY">The scale factor along y. Must be finite.</param>
    /// <param name="pivot">The fixed point of the scale. Must be finite.</param>
    /// <returns>The matrix <c>T(pivot) · S · T(−pivot)</c>.</returns>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    public static Matrix2D CreateScale(float scaleX, float scaleY, Point2D pivot)
    {
        Math2D.ValidateFinite(scaleX, nameof(scaleX));
        Math2D.ValidateFinite(scaleY, nameof(scaleY));
        Math2D.ValidateFinite(pivot, nameof(pivot));
        return CreateUnchecked(
            scaleX, 0f, pivot.X - scaleX * pivot.X,
            0f, scaleY, pivot.Y - scaleY * pivot.Y);
    }

    /// <summary>
    /// Creates a shear about the origin: <c>x′ = x + shearX · y</c>, <c>y′ = shearY · x + y</c>.
    /// </summary>
    /// <param name="shearX">How much x shifts per unit of y. Must be finite.</param>
    /// <param name="shearY">How much y shifts per unit of x. Must be finite.</param>
    /// <returns>The matrix <c>[1, shx, 0; shy, 1, 0]</c>.</returns>
    /// <exception cref="ArgumentException">A shear factor is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D CreateShear(float shearX, float shearY)
    {
        Math2D.ValidateFinite(shearX, nameof(shearX));
        Math2D.ValidateFinite(shearY, nameof(shearY));
        return CreateUnchecked(1f, shearX, 0f, shearY, 1f, 0f);
    }

    /// <summary>
    /// Creates a translate-rotate-scale transform: scale by <paramref name="scale"/>, then rotate
    /// counter-clockwise by <paramref name="radians"/>, then translate by
    /// <paramref name="translation"/>. This is the usual local-to-world transform of a scene object.
    /// </summary>
    /// <param name="translation">The final translation (the object's position). Must be finite.</param>
    /// <param name="radians">The rotation in radians (positive = counter-clockwise). Must be finite.</param>
    /// <param name="scale">The scale along the object's local x and y axes. Must be finite.</param>
    /// <returns>The matrix <c>T · R · S</c>.</returns>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    public static Matrix2D CreateTRS(Vector2D translation, float radians, Vector2D scale)
    {
        Math2D.ValidateFinite(translation, nameof(translation));
        Math2D.ValidateFinite(radians, nameof(radians));
        Math2D.ValidateFinite(scale, nameof(scale));
        (float sin, float cos) = MathF.SinCos(radians);
        return CreateUnchecked(
            cos * scale.X, -sin * scale.Y, translation.X,
            sin * scale.X, cos * scale.Y, translation.Y);
    }

    // ---- Properties ----

    /// <summary><see langword="true"/> if all six elements are finite.</summary>
    /// <remarks>Matrices built with the public constructor or the factories are always valid.</remarks>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => float.IsFinite(M11) && float.IsFinite(M12) && float.IsFinite(M13)
            && float.IsFinite(M21) && float.IsFinite(M22) && float.IsFinite(M23);
    }

    /// <summary><see langword="true"/> if this is exactly the identity transform.</summary>
    public bool IsIdentity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => M11 == 1f && M12 == 0f && M13 == 0f && M21 == 0f && M22 == 1f && M23 == 0f;
    }

    /// <summary>
    /// The determinant of the linear part, <c>M11·M22 − M12·M21</c>: the factor by which the
    /// transform scales areas. Negative when the transform mirrors the plane (reversing winding).
    /// </summary>
    public float Determinant
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => M11 * M22 - M12 * M21;
    }

    /// <summary>The translation part, &lt;<see cref="M13"/>, <see cref="M23"/>&gt;: where the origin is moved to.</summary>
    public Vector2D Translation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Vector2D.CreateUnchecked(M13, M23);
    }

    // ---- Composition & inversion ----

    /// <summary>
    /// Returns the product <c>left · right</c>: the transform that applies
    /// <paramref name="right"/> first, then <paramref name="left"/>.
    /// </summary>
    /// <param name="left">The transform applied second.</param>
    /// <param name="right">The transform applied first.</param>
    /// <returns>The composed transform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D Multiply(in Matrix2D left, in Matrix2D right) => CreateUnchecked(
        left.M11 * right.M11 + left.M12 * right.M21,
        left.M11 * right.M12 + left.M12 * right.M22,
        left.M11 * right.M13 + left.M12 * right.M23 + left.M13,
        left.M21 * right.M11 + left.M22 * right.M21,
        left.M21 * right.M12 + left.M22 * right.M22,
        left.M21 * right.M13 + left.M22 * right.M23 + left.M23);

    /// <summary>
    /// Returns the product <c>left · right</c>: the transform that applies
    /// <paramref name="right"/> first, then <paramref name="left"/>. Same as <see cref="Multiply"/>.
    /// </summary>
    /// <param name="left">The transform applied second.</param>
    /// <param name="right">The transform applied first.</param>
    /// <returns>The composed transform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix2D operator *(in Matrix2D left, in Matrix2D right) => Multiply(left, right);

    /// <summary>
    /// Attempts to compute the inverse transform.
    /// </summary>
    /// <remarks>
    /// The matrix is treated as singular when either basis column (the images of +x and +y) is
    /// shorter than <see cref="Math2D.DefaultTolerance"/>, or when the columns are nearly parallel:
    /// <c>|det| ≤ ε · |col1| · |col2|</c>. This is the scale-independent collinearity test from
    /// <c>docs/COORDINATE-AND-WINDING-CONVENTIONS.md</c>, so a uniformly scaled rotation is
    /// invertible at any reasonable scale.
    /// </remarks>
    /// <param name="inverse">When this method returns <see langword="true"/>, the inverse; otherwise <c>default</c> (the all-zero matrix).</param>
    /// <returns><see langword="true"/> if the matrix is invertible.</returns>
    public bool TryInvert(out Matrix2D inverse)
    {
        float col1LengthSquared = M11 * M11 + M21 * M21;
        float col2LengthSquared = M12 * M12 + M22 * M22;
        const float minLengthSquared = Math2D.DefaultTolerance * Math2D.DefaultTolerance;
        float det = Determinant;

        if (!(col1LengthSquared >= minLengthSquared && col2LengthSquared >= minLengthSquared)
            || !(MathF.Abs(det) > Math2D.DefaultTolerance * MathF.Sqrt(col1LengthSquared * col2LengthSquared)))
        {
            inverse = default;
            return false;
        }

        float invDet = 1f / det;
        float i11 = M22 * invDet;
        float i12 = -M12 * invDet;
        float i21 = -M21 * invDet;
        float i22 = M11 * invDet;
        Matrix2D result = CreateUnchecked(
            i11, i12, -(i11 * M13 + i12 * M23),
            i21, i22, -(i21 * M13 + i22 * M23));

        if (!result.IsValid)
        {
            inverse = default;
            return false;
        }

        inverse = result;
        return true;
    }

    /// <summary>
    /// Returns the inverse transform, which undoes this one.
    /// </summary>
    /// <returns>The matrix <c>M⁻¹</c> such that <c>M⁻¹ * M</c> is (approximately) the identity.</returns>
    /// <exception cref="InvalidOperationException">The matrix is singular (see <see cref="TryInvert"/>).</exception>
    public Matrix2D Invert()
    {
        if (!TryInvert(out Matrix2D inverse))
        {
            ThrowSingular();
        }

        return inverse;
    }

    // ---- Applying the transform ----

    /// <summary>Transforms a point, applying the linear part and the translation.</summary>
    /// <remarks>Not validated: an overflow produces a point whose <see cref="Point2D.IsValid"/> is <see langword="false"/>.</remarks>
    /// <param name="point">The point to transform.</param>
    /// <returns><c>M · (x, y, 1)</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D TransformPoint(Point2D point) => Point2D.CreateUnchecked(
        M11 * point.X + M12 * point.Y + M13,
        M21 * point.X + M22 * point.Y + M23);

    /// <summary>
    /// Transforms a vector by the linear part only; translation does not affect displacements
    /// or directions.
    /// </summary>
    /// <remarks>
    /// Directions are not renormalized: under scaling or shearing, a unit vector may change
    /// length. Not validated against overflow.
    /// </remarks>
    /// <param name="vector">The vector to transform.</param>
    /// <returns><c>M · (x, y, 0)</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D TransformVector(Vector2D vector) => Vector2D.CreateUnchecked(
        M11 * vector.X + M12 * vector.Y,
        M21 * vector.X + M22 * vector.Y);

    /// <summary>
    /// Returns the axis-aligned bounding rectangle of <paramref name="rectangle"/> after this
    /// transform: the smallest AABB containing all four transformed corners.
    /// </summary>
    /// <remarks>
    /// Under rotation or shear the result is larger than the rectangle itself. Not validated
    /// against overflow.
    /// </remarks>
    /// <param name="rectangle">The rectangle to transform.</param>
    /// <returns>The bounding rectangle of the transformed rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Rectangle2D TransformBounds(in Rectangle2D rectangle)
    {
        Point2D center = TransformPoint(rectangle.Center);
        float halfWidth = rectangle.Width * 0.5f;
        float halfHeight = rectangle.Height * 0.5f;
        var extent = Vector2D.CreateUnchecked(
            MathF.Abs(M11) * halfWidth + MathF.Abs(M12) * halfHeight,
            MathF.Abs(M21) * halfWidth + MathF.Abs(M22) * halfHeight);
        return Rectangle2D.CreateUnchecked(center - extent, center + extent);
    }

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if every element differs from the corresponding element of
    /// <paramref name="other"/> by less than <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The matrix to compare with.</param>
    /// <returns><see langword="true"/> if the matrices are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Matrix2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if every element differs from the corresponding element of
    /// <paramref name="other"/> by less than <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The matrix to compare with.</param>
    /// <param name="tolerance">The maximum per-element difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the matrices are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Matrix2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in Matrix2D other, float tolerance) =>
        MathF.Abs(M11 - other.M11) < tolerance && MathF.Abs(M12 - other.M12) < tolerance
        && MathF.Abs(M13 - other.M13) < tolerance && MathF.Abs(M21 - other.M21) < tolerance
        && MathF.Abs(M22 - other.M22) < tolerance && MathF.Abs(M23 - other.M23) < tolerance;

    // ---- Equality, formatting ----

    /// <summary>
    /// Returns <see langword="true"/> if all six elements are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Matrix2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The matrix to compare with.</param>
    /// <returns><see langword="true"/> if the matrices are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Matrix2D other) =>
        M11.Equals(other.M11) && M12.Equals(other.M12) && M13.Equals(other.M13)
        && M21.Equals(other.M21) && M22.Equals(other.M22) && M23.Equals(other.M23);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Matrix2D)"/>.</summary>
    /// <returns>A hash code for this matrix.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(M11), Math2D.NormalizeForHash(M12), Math2D.NormalizeForHash(M13),
        Math2D.NormalizeForHash(M21), Math2D.NormalizeForHash(M22), Math2D.NormalizeForHash(M23));

    /// <summary>
    /// Returns the matrix formatted as
    /// <c>Matrix2D { M11 = a, M12 = b, M13 = c, M21 = d, M22 = e, M23 = f }</c> using the
    /// invariant culture.
    /// </summary>
    /// <returns>A string representation of the matrix.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "Matrix2D {{ M11 = {0}, M12 = {1}, M13 = {2}, M21 = {3}, M22 = {4}, M23 = {5} }}",
        M11, M12, M13, M21, M22, M23);

    // ---- Throw helpers ----

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowSingular() =>
        throw new InvalidOperationException("The matrix is singular (it collapses the plane) and cannot be inverted.");
}
