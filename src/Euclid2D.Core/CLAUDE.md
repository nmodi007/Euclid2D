# CLAUDE.md — src/Euclid2D.Core

Core-specific rules. The repository-wide constraints in the root `CLAUDE.md` still apply (net10.0, C# 14.0, zero dependencies, zero allocations, full XML docs).

## Authoring a value type (primitive or shape)

Follow `Primitives/Point2D.cs` (8-byte, by value), `Shapes/Circle2D.cs` (12-byte shape, by value), or `Shapes/Rectangle2D.cs` (16-byte shape, passed `in`) as the template. Shapes implement `IShape2D`; rotated shapes follow `Shapes/OrientedRectangle2D.cs` (unit `AxisX`, `ToLocal`/`FromLocal`), and span-backed shapes follow `Shapes/PolygonView2D.cs` (a `readonly ref struct` that implements `IShape2D`; generic code adds `allows ref struct`). Curves implement `ICurve2D` and follow `Curves/CubicBezier2D.cs`; reuse `CurveMath` for arc length and tangents. Keep constant tables in `const` fields, not span-literal properties (ARCHITECTURE §5.7). `Primitives/Matrix2D.cs` documents the column-vector transform convention (ARCHITECTURE §5.8).

```csharp
namespace Euclid2D.Core;

[StructLayout(LayoutKind.Sequential)]
public readonly record struct Circle2D          // nominal: no positional parameter list
{
    public Point2D Center { get; }               // get-only: no init/set, so `with` cannot bypass validation
    public float Radius { get; }

    public Circle2D(Point2D center, float radius) // validates and throws
    {
        Math2D.ValidateFinite(radius, nameof(radius));
        if (radius < 0f) { /* throw ArgumentOutOfRangeException via a NoInlining helper */ }
        Center = center;
        Radius = radius;
    }

    private Circle2D(Point2D center, float radius, bool _) { Center = center; Radius = radius; }
    internal static Circle2D CreateUnchecked(Point2D center, float radius) => new(center, radius, false);

    public bool Equals(Circle2D other) => Center.Equals(other.Center) && Radius.Equals(other.Radius);
    public override int GetHashCode() => HashCode.Combine(Center, Math2D.NormalizeForHash(Radius));
    public override string ToString() => string.Format(CultureInfo.InvariantCulture, "Circle2D {{ Center = {0}, Radius = {1} }}", Center, Radius);
}
```

Checklist:
- `readonly record struct`, nominal, with `[StructLayout(LayoutKind.Sequential)]`. Use `readonly ref struct` (not a record) for span-backed types such as `PolygonView2D`.
- The public constructor validates every argument: `Math2D.ValidateFinite` for non-finite values (`ArgumentException`), and invariant checks (negative radius, `Min > Max`, non-unit direction) that throw `ArgumentOutOfRangeException` or `ArgumentException`. Throw from `[MethodImpl(MethodImplOptions.NoInlining)]` helpers.
- Internal fast paths use a private `(…, bool _)` constructor exposed only as `internal static CreateUnchecked`.
- Do **not** declare `==`, `!=`, or `Equals(object)`: the record generates them, and they delegate to your `Equals(T)`. Equality is exact with `float.Equals` semantics (NaN equals NaN, -0 equals +0).
- Override `GetHashCode` with every `float` passed through `Math2D.NormalizeForHash`, and override `ToString` with the invariant culture (`(x, y)` points, `<x, y>` vectors, `TypeName { Field = … }` for composites).
- Provide `IsValid`, `ApproximatelyEquals` (default tolerance and a custom tolerance checked by `Math2D.ValidateTolerance`), and an explicit `Deconstruct` (nominal records do not generate one).
- Pass structs of 16 bytes or more as `in` to methods. Use `[MethodImpl(MethodImplOptions.AggressiveInlining)]` on small hot-path members.
- No LINQ, closures, boxing, or class allocations, even though implicit usings import `System.Linq`. Variable-length results go to caller-provided `Span<T>`.

## Adding a query

- Put two-shape queries in the matching `Queries/Intersection2D.*.cs` partial file, implement the pair once, and add the swapped overload (flip the manifold).
- Reuse `CollideConvex` (polygons as counter-clockwise spans) or `CollideCircleConvex` instead of writing a new SAT or circle test.
- Test new pairs with the resolution invariant (`Normal · (Depth ± ε)`), the swapped-order check, and an allocation check, as in `tests/.../Queries/Intersection2DShapeTests.cs`.

## Tests

Every new type gets tests in `tests/Euclid2D.Core.Tests/Primitives` (or `Shapes`): validation, degenerate inputs, exact and approximate equality, hash consistency for -0/+0, `ToString`, and a `GC.GetAllocatedBytesForCurrentThread()` allocation check. Add the type to `RecordStructSemanticsTests` (size, `Equals(object)`).
