# ARCHITECTURE.md — Euclid2D Architecture

## 1. Architectural Vision
Euclid2D follows a **layered, zero-allocation, data-oriented value-type architecture** designed for deterministic 2D math, simulation, and rendering across environments such as Unity 6 (`netstandard2.1` / modern .NET) and SkiaSharp.

## 2. Layered Dependency Model
```text
[ Benchmarks ] ──► [ Tests ]
                       │
                       ▼
[ Euclid2D.SkiaSharp ] ──► [ Euclid2D.Core ] ──► (.NET BCL Only)
```

- **Core Layer (`Euclid2D.Core`)**: Self-contained math, primitives, shapes, intersections, and tessellation. Zero third-party dependencies.
- **Interop Layer (`Euclid2D.SkiaSharp`)**: Translates core primitives to/from SkiaSharp types (`SKPoint`, `SKRect`, `SKMatrix`) and draws onto `SKCanvas` / `SKPath` while keeping `Euclid2D.Core` clean.
- **Verification Layer (`Euclid2D.Core.Tests` & `Euclid2D.Benchmarks`)**: Validates mathematical accuracy, edge/degenerate cases, thread safety, and zero-allocation hot paths.

## 3. Domain Modules Inside `Euclid2D.Core`
- **`Math/`**: `Math2D` scalar helpers, epsilon equality, angle wrapping/conversions, interpolation (`Lerp`, `InverseLerp`, `SmoothStep`), and precision guards.
- **`Primitives/`**:
    - `Point2D` (position) vs. `Vector2D` (displacement/direction)—kept distinct so `Point2D - Point2D = Vector2D` and `Point2D + Vector2D = Point2D`, while `Point2D + Point2D` is prevented by design.
    - `Matrix2D` affine 2D transforms (`CreateTranslation`, `CreateRotation`, `CreateScale`, `CreateTRS`, `TryInvert`, point/vector transforms). Named `Matrix2D` rather than `Matrix3x2` to avoid colliding with `System.Numerics.Matrix3x2`.
    - Linear primitives: `Line2D`, `Ray2D`, `LineSegment2D`.
- **`Shapes/`**: Immutable value shapes (`Rectangle2D`, `OrientedRectangle2D`, `Circle2D`, `Ellipse2D`, `Triangle2D`, `Capsule2D`, and span-backed `PolygonView2D`).
- **`Queries/`**: `Intersection2D`, contact manifolds/results, raycasting, overlap/distance/closest-point queries, bounding volumes, and swept collision (CCD) helpers.
- **`Tessellation/`**: `Tessellation2D` span-writing curve discretization, polygon triangulation, and convex hull routines.

## 4. Key Design Trade-Offs
- **`readonly struct` over `class` or `record struct`**: Guarantees stack/inline storage, immutability, and C# 9.0 compatibility (`record struct` requires C# 10+).
- **Span-based APIs (`Span<T>` / `ReadOnlySpan<T>`)**: Avoids per-frame `List<T>` or `T[]` allocations during polygon queries, tessellation, and collision contact collection.
- **Separate Companion Assembly for SkiaSharp**: Prevents forcing SkiaSharp onto simulation-only or Unity projects that do not need it.

## 5. Type Design Rules

### 5.1 Construction & Validation
Euclid2D uses a **hybrid validation policy**:
- **Public constructors validate and throw.** Non-finite values (`NaN`, `Infinity`) throw `ArgumentException`; violated invariants (negative radius, `Min > Max`) throw `ArgumentOutOfRangeException`. Bugs surface at the line that caused them.
- **No silent normalization.** A constructor never "fixes" its input; a negative radius caused by a sign error is reported, not hidden.
- **Normalization is opt-in through named factories.** For example, `Rectangle2D.FromCorners(a, b)` accepts any two corners (such as a rectangle dragged up and to the left) and orders them into `Min`/`Max`.
- **`IsValid` for non-throwing checks.** Callers that receive values from untrusted sources can test before constructing or using a value.
- **Internal unchecked paths.** Code inside Core that already guarantees valid results (intersection outputs, transformed shapes) constructs types through internal constructors that skip validation, keeping hot paths free of redundant checks.
- **Cost:** a validation check is a single comparison, and an exception allocates only when thrown, so the policy is compatible with zero-allocation hot paths.

### 5.2 Equality & Hashing
- **`==`, `!=`, and `Equals` are exact.** They compare components exactly, so `==`, `Equals`, and `GetHashCode` are always consistent and types work correctly as `Dictionary` keys and in `HashSet`s. This matches `System.Numerics.Vector2` and SkiaSharp's `SKPoint`.
- **`ApproximatelyEquals` for computed values.** Every primitive and shape provides `ApproximatelyEquals(other)` using the default tolerance (1e-5f) and an overload taking a caller-supplied tolerance. Tolerance-based equality is never used for `==` or hashing, because it is not transitive and cannot be hashed consistently.
- **Float edge cases follow .NET.** `Equals` follows `float.Equals` semantics (`NaN` equals `NaN`, keeping `Equals` reflexive); `==` follows IEEE semantics (`NaN != NaN`). `GetHashCode` combines component hashes with `System.HashCode`.
- **Core algorithms use tolerance internally.** Intersection, containment, and collinearity tests apply the tolerance rules from `COORDINATE-AND-WINDING-CONVENTIONS.md`, so callers rarely compare computed points by hand.
- **Documentation:** the XML doc on `==` states: "Exact comparison; use `ApproximatelyEquals` for computed values."
