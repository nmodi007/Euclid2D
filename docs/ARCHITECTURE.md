# ARCHITECTURE.md — Euclid2D Architecture

## 1. Architectural Vision
Euclid2D follows a **layered, zero-allocation, data-oriented value-type architecture** designed for deterministic 2D math, simulation, and rendering. SkiaSharp is the primary rendering target (the PhysicsLessons site consumes Core and the SkiaSharp adapter). Unity 7 (CoreCLR, `net10.0` / C# 14) is an optional future host that the engine-free design keeps possible.

## 2. Layered Dependency Model
```text
Project                     Depends on
─────────────────────────   ──────────────────────────────────────
Euclid2D.Core               .NET BCL only
Euclid2D.SkiaSharp          Euclid2D.Core, SkiaSharp
Unity adapter               Euclid2D.Core, UnityEngine  (Unity project side)
Euclid2D.Core.Tests         Euclid2D.Core, Euclid2D.SkiaSharp
Euclid2D.Samples.Desktop    Euclid2D.Core, Euclid2D.SkiaSharp
Euclid2D.Benchmarks         Euclid2D.Core
```
Dependencies point inward: nothing depends on the adapters except samples and tests, and Core depends on nothing. The Unity adapter lives in the Unity project, not in this solution (see `UNITY7-AND-SKIASHARP-INTEGRATION.md`).

- **Core Layer (`Euclid2D.Core`)**: Self-contained math, primitives, shapes, intersections, and tessellation. Zero third-party dependencies.
- **Interop Layer (`Euclid2D.SkiaSharp`)**: Translates core primitives to/from SkiaSharp types (`SKPoint`, `SKRect`, `SKMatrix`) and draws onto `SKCanvas` / `SKPath` while keeping `Euclid2D.Core` clean. It flips y with a canvas transform (`SkiaViewport` + `SkiaWorldScope`), draws every Core shape, arc, and polyline with pixel-sized strokes (plus markers, arrowheads, and upright text), and builds world-space paths from Core shapes, curves, and tessellation output (`SkiaPaths`); see `UNITY7-AND-SKIASHARP-INTEGRATION.md` §4.
- **Unity Adapter (Unity project side)**: Converts Core types to and from Unity types, converts radians to degrees, and provides Inspector-editable mirror types. Not part of this solution.
- **Samples (`Euclid2D.Samples.Desktop`)**: Desktop demonstrations using Core and the SkiaSharp adapter.
- **Verification Layer (`Euclid2D.Core.Tests` & `Euclid2D.Benchmarks`)**: Validates mathematical accuracy, edge/degenerate cases, thread safety, and zero-allocation hot paths.

## 3. Domain Modules Inside `Euclid2D.Core`
- **`Math/`**: `Math2D` (a `static partial class` split into `Math2D.cs` for validation and hashing helpers, `Math2D.Scalar.cs` for constants, clamping, interpolation, and approximate comparison, and `Math2D.Angles.cs` for degree/radian conversion, wrapping, and angle interpolation) and `Easing` (animation rate functions).
- **`Primitives/`**:
    - `Point2D` (position) vs. `Vector2D` (displacement/direction)—kept distinct so `Point2D - Point2D = Vector2D` and `Point2D + Vector2D = Point2D`, while `Point2D + Point2D` is prevented by design.
    - `Matrix2D` affine 2D transforms (`CreateTranslation`, `CreateRotation`, `CreateScale`, `CreateTRS`, `TryInvert`, point/vector transforms). Named `Matrix2D` rather than `Matrix3x2` to avoid colliding with `System.Numerics.Matrix3x2`.
    - Linear primitives: `Line2D`, `Ray2D`, `LineSegment2D`.
- **`Shapes/`**: Immutable value shapes (`Rectangle2D`, `OrientedRectangle2D`, `Circle2D`, `Ellipse2D`, `Triangle2D`, `Capsule2D`, and span-backed `PolygonView2D`), all implementing `IShape2D`, plus the `WindingOrder` enum.
- **`Queries/`**: `Intersection2D` (a static partial class split into `Intersection2D.cs` for the shared algorithms, `.Circle.cs`, `.Polygon.cs`, `.Linear.cs`, and `.Raycast.cs`), the result types `Manifold2D`, `RaycastHit2D`, `SweepHit2D`, and `SegmentIntersection2D` (with `SegmentIntersectionKind`), and the swept collision (CCD) queries in `Intersection2D.Sweep.cs`. Bounding-volume factories live on the shapes (`Rectangle2D.FromPoints`, `Circle2D.FromPoints`).
- **`Curves/`**: the `ICurve2D` contract, `Arc2D`, `QuadraticBezier2D`, `CubicBezier2D`, and span-backed `PathView2D` with `t` and arc-length evaluation, the Manim-style animation path model (see §5.9). Shared numerics live in the internal `CurveMath`.
- **`Tessellation/`**: `Tessellation2D` span-writing curve and outline sampling (by maximum chord error or by count), triangle fans, ear-clipping triangulation, and monotone-chain convex hulls (see §5.12).

## 4. Key Design Trade-Offs
- **`readonly record struct` over `class` or plain `readonly struct`**: Guarantees stack/inline storage and immutability, and the compiler generates `IEquatable<T>`, `Equals(object)`, `==`, and `!=` from the type's own `Equals(T)`, so equality cannot drift out of sync. Records add no fields, so the layout stays sequential and the sizes stay at 8 bytes (`Point2D`, `Vector2D`) and 16 bytes (`Line2D`, `Ray2D`, `LineSegment2D`).
- **Nominal records, not positional**: A positional record (`record struct Point2D(float X, float Y)`) would generate an unvalidated public constructor and `init` accessors, and would force every other constructor to chain to it, which rules out the private unchecked constructor behind `CreateUnchecked`. Euclid2D records therefore declare get-only properties and explicit constructors; `with` expressions do not compile against them, so they cannot bypass validation.
- **Generated `==` takes operands by value**: Records cannot declare their own `==`, so the 16-byte rule for `in` parameters (§5) does not apply to equality operators. Named methods still take large structs by `in`.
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
- **Float edge cases follow .NET.** `Equals` follows `float.Equals` semantics (`NaN` equals `NaN`, keeping `Equals` reflexive); `==` and `!=` are generated by the record and call `Equals`, so they share its semantics (`NaN == NaN`, `-0 == +0`). This differs from IEEE `float ==`, which only matters for invalid values from unchecked arithmetic; public constructors reject `NaN`. `GetHashCode` combines component hashes with `System.HashCode`.
- **Core algorithms use tolerance internally.** Intersection, containment, and collinearity tests apply the tolerance rules from `COORDINATE-AND-WINDING-CONVENTIONS.md`, so callers rarely compare computed points by hand.
- **Documentation:** the XML doc on `Equals(T)` states that the comparison is exact, points to `ApproximatelyEquals` for computed values, and notes that the generated `==`, `!=`, and `Equals(object)` delegate to it.

### 5.3 Variable-Length Outputs (Span Buffers)
Methods that produce results write into a caller-supplied `Span<T>` rather than allocating. Two rules apply, depending on whether the result size varies.

**Variable-size outputs: size first, then fill with `Try`.**
- **Sizing helper.** Each variable-output method has a companion that returns the maximum number of items it can produce for a given input (for example, `GetMaxConvexHullCount(int inputCount)`, `GetTriangulationIndexCount(int vertexCount)`). This is a worst-case bound, not the exact count, and lets callers allocate a buffer once and reuse it every frame.
- **`Try` pattern.** The method follows the standard .NET shape: `bool TryX(..., Span<T> destination, out int written)`.
  - Returns `true` and sets `written` to the number of items written; only the first `written` items are meaningful.
  - Returns `false` (and sets `written` to 0) if `destination` is too small. It does not throw for buffer size.
- **Typical usage.** Allocate the buffer once at startup using the sizing helper, then call the `Try` method each frame with zero allocations.

**Fixed-size outputs: throw on a short buffer.**
- When the result size never varies (for example, the 4 corners of a rectangle or oriented rectangle), there is no sizing helper and no `Try` method.
- The method requires a buffer of at least that size and throws `ArgumentException` if it is shorter, since a short buffer can only be a programming error. This matches the validation policy in 5.1.

### 5.4 Where Operations Live
Operations are placed by **how many shapes they involve**.

- **One shape (optionally with a point, vector, or scalar): instance member.** Examples: `circle.Area`, `circle.Bounds`, `circle.Contains(Point2D)`, `circle.ClosestPoint(Point2D)`, `circle.Translate(Vector2D)`. These belong to the shape and do not multiply with the number of shape types.
- **Two shapes: static `Intersection2D`.** Overlap tests (`Intersects`), contact queries (`TryIntersect`), and raycasts against shapes live in the static `Intersection2D` class.
  - Each shape pair's algorithm is implemented **once**, with overloads in both argument orders (for example, `Intersects(Circle2D, in Rectangle2D)` and `Intersects(in Rectangle2D, Circle2D)`) forwarding to the single implementation.
  - Shared algorithms (such as the Separating Axis Theorem) live alongside the queries that use them.
  - Shapes do not reference each other's types for pairwise queries, keeping each shape type small and independent.
- **File organization.** `Intersection2D` is a `static partial class` split across files by shape (for example, `Intersection2D.Circle.cs`, `Intersection2D.Rectangle.cs`).
- **Same-type relations are instance members.** Operations between two values of the same shape type that are part of that type's own algebra (`Rectangle2D.Union`, `Rectangle2D.TryIntersect`, `Rectangle2D.Overlaps(in Rectangle2D)`, `Rectangle2D.Contains(in Rectangle2D)`, `Circle2D.Overlaps(Circle2D)`) stay on the type, as the SRS specifies. Every mixed-type pair goes to `Intersection2D`. `Intersection2D` still covers same-type pairs so collision code has one entry point: their `Intersects` forwards to the instance method, and their `TryIntersect` computes the manifold.
- **Instance forwarders are deferred.** Convenience members such as `circle.Intersects(in Rectangle2D)` that forward to `Intersection2D` may be added later for discoverability; they are not part of the initial API, to avoid doubling the documented surface.

### 5.5 Line Representation (`Line2D`)
- **Stored fields:** `Origin` (`Point2D`) and `Direction` (unit-length `Vector2D`). This matches `Ray2D`, which stores the same fields with travel limited to `t ≥ 0`, and converts naturally to and from `LineSegment2D`.
- **Validation:** consistent with §5.1, the public constructor does not normalize. It requires a finite, unit-length `Direction` (length within the default tolerance of 1) and throws otherwise. Factories such as `FromPoints` and `FromPointAndDirection(point, direction)` accept any non-zero direction and normalize it explicitly; a zero-length direction throws.
- **Lines are oriented.** `Direction` defines which side is left. Reversing it swaps left and right, which affects `SideOf`, `SignedDistance`, and half-plane clipping.
- **Factories:** `FromPoints(a, b)`, `FromPointAndDirection(point, direction)`, `FromPointAndAngle(point, radians)`, and `FromImplicit(a, b, c)` for the form `ax + by + c = 0`.
- **Computed members:**
  - `GetPoint(t) = Origin + t · Direction`
  - `Normal`: the left perpendicular of `Direction`
  - `SignedDistance(p) = cross(Direction, p − Origin)`, positive on the left (consistent with counter-clockwise-positive conventions); because `Direction` is unit length, this costs a single cross product
  - `SideOf(p)`: left / right / on the line, using the tolerance rules
  - `ClosestPoint(p)`, `DistanceTo(p)`
  - `ToImplicit()`: returns the `(a, b, c)` coefficients with `(a, b)` equal to `Normal`
- **Equality:** `==` and `ApproximatelyEquals` compare the stored fields, as for all types (§5.2). `IsCoincident(other)` tests whether two lines are the same geometric line regardless of origin, with an option to ignore direction.
- **Side classification:** `SideOf` returns the `LineSide` enum (`Right = -1`, `On = 0`, `Left = 1`), whose values equal the sign of `SignedDistance`. A point is `On` when `|SignedDistance| ≤ tolerance`, so a tolerance of 0 gives the exact sign.
- **`Reverse()`** returns the same origin with the negated direction.
- **`IsValid`** checks the constructor's full invariant (finite fields *and* unit-length `Direction`), so `default(Line2D)`, whose direction is zero, is not valid. `Ray2D` follows the same rule.

### 5.5.1 `Ray2D` and `LineSegment2D`
- **`Ray2D`** stores the same fields and follows the same validation and factories as `Line2D` (`FromPoints(origin, through)`, `FromPointAndDirection`, `FromPointAndAngle`). `GetPoint(distance)` throws `ArgumentOutOfRangeException` for a negative distance. `ClosestPoint` clamps to the origin. `ToLine()` converts without validation.
- **`LineSegment2D`** stores `Start` and `End`; a zero-length segment is allowed and valid.
  - `IsDegenerate` is true when the length is below the default tolerance. A degenerate segment's `Direction` and `Normal` are `Vector2D.Zero` (matching `NormalizeSafe`), its `ClosestPoint` is `Start`, and `ToLine()` throws `InvalidOperationException` (matching `Normalize`).
  - `Displacement` is the unnormalized `End − Start`; `Direction` is unit length; `Normal` is the left normal (inward for a counter-clockwise polygon edge).
  - `GetPoint(t)` uses the normalized parameter (0 at `Start`, 1 at `End`) and does not clamp, matching `Lerp`. `ClosestPoint` returns the endpoints exactly when the projection falls beyond them.
  - Equality and `ApproximatelyEquals` are order-sensitive: a segment does not equal its `Reverse()`.
  - `Bounds` returns the `Rectangle2D` spanned by the endpoints; it is independent of direction.

### 5.6 Rotated Shapes (`OrientedRectangle2D`, `Ellipse2D`)
All rotated shapes store their orientation as a unit axis vector rather than an angle.

#### `OrientedRectangle2D`
- **Stored fields:** `Center` (`Point2D`), `HalfExtents` (`Vector2D`), and `AxisX` (unit `Vector2D`, equal to (cos θ, sin θ) for rotation θ). `AxisY` is the left perpendicular of `AxisX` and is computed, not stored.
- **Why an axis instead of an angle:** containment, corner, and Separating Axis Theorem queries use the axes directly as dot products, with no trigonometry per query. Trigonometry happens once, when the rectangle is built. Axes also avoid angle-wrap ambiguity (0 vs 2π).
- **Factories:** `FromAngle(center, halfExtents, radians)` is the everyday way to build one; the angle is measured counter-clockwise from +x.
- **Computed members:** `AxisY`, and `Rotation`, which returns the angle in radians via `atan2` in the range (−π, π].
- **Validation:** consistent with §5.1 and `Line2D` (§5.5), the public constructor requires a finite, unit-length `AxisX` (length within the default tolerance of 1) and non-negative `HalfExtents`, and throws otherwise.

#### `Ellipse2D`
- **Stored fields:** `Center` (`Point2D`), `RadiusX` and `RadiusY` (`float`, along the ellipse's local x and y axes), and `AxisX` (unit `Vector2D`). `AxisY` is the left perpendicular of `AxisX` and is computed, not stored.
- **Why:** point containment and other queries transform the point into the ellipse's local frame with dot products instead of trigonometry, matching `OrientedRectangle2D`.
- **Factories:** `FromAngle(center, radiusX, radiusY, radians)`, with the angle measured counter-clockwise from +x.
- **Computed members:** `AxisY`, and `Rotation` in radians, in the range (−π, π].
- **Validation:** the public constructor requires a finite, unit-length `AxisX` and non-negative radii, and throws otherwise.

### 5.7 Implementation Conventions
These conventions were established while implementing `Point2D` and `Vector2D`. New types follow them; those two files are the reference examples.

#### Namespaces and files
- All public types live in the single namespace `Euclid2D.Core`, so consumers need only one `using`. Folders (`Math/`, `Primitives/`, `Shapes/`, ...) organize files only and do not create namespaces.
- One public type per file, named after the type.

#### Validation details (extends §5.1)
- **Constructors** validate every argument (`Math2D.ValidateFinite`, invariant checks) and throw.
- **Unchecked construction:** each type has an `internal static CreateUnchecked(...)` factory backed by a private constructor, used for results Core already knows are valid.
- **Arithmetic operators are not validated**, matching ordinary `float` arithmetic. Overflow or division by zero produces a value whose `IsValid` is `false` instead of throwing.
- **Named methods validate their arguments.** Non-finite scalars (such as an interpolation `t` or a rotation angle) throw `ArgumentException`; tolerances that are negative or NaN throw `ArgumentOutOfRangeException` (`Math2D.ValidateTolerance`).
- **Operations that need a direction** reject nearly zero vectors (length below the default tolerance):
  - `Vector2D.Normalize()` throws `InvalidOperationException`; `Vector2D.NormalizeSafe()` returns `Vector2D.Zero` instead.
  - Methods taking a direction argument (such as `ProjectOnto`) throw `ArgumentException`.
- **Methods requiring a unit vector** (such as `Reflect`'s normal) check `IsNormalized` and throw `ArgumentException` if it is false.
- **Throw helpers** are separate `[MethodImpl(MethodImplOptions.NoInlining)]` methods so the hot path stays small enough to inline.

#### Common members
- Every primitive and shape provides `IsValid` (all components finite), exact `Equals`/`==`/`GetHashCode`, `ApproximatelyEquals` (default and custom tolerance), and `ToString`.
- Small value types provide `Deconstruct`.
- `GetHashCode` passes each `float` through `Math2D.NormalizeForHash`, so -0/+0 and all NaNs hash consistently on every runtime, including Unity's.
- `ToString` is always overridden with an invariant-culture format: `(x, y)` for points, `<x, y>` for vectors, `TypeName { Field = value, ... }` for composites (nested values use their own formats).
- `Lerp` methods do not clamp `t`; values outside [0, 1] extrapolate.
- Symmetric binary operations (`Vector2D.Dot`, `Vector2D.Cross`) are static; operations on one value are instance members.

#### Scalar helpers (`Math2D`, `Easing`)
- Pure `float` helpers behave like `MathF`: they do not validate value arguments, so NaN and infinity propagate. This keeps them usable in tight numeric loops and consistent with ordinary arithmetic.
- Structural arguments are still validated: `Clamp` throws `ArgumentException` when `min > max` (or a bound is NaN), and tolerance overloads throw `ArgumentOutOfRangeException` through `ValidateTolerance`.
- Empty ranges are defined rather than dividing by zero: `InverseLerp(a, a, v)` returns 0; `SmoothStep` and `SmootherStep` with equal edges are a step.
- Angle helpers return canonical values: `WrapAngle` maps into (−π, π] and `WrapAnglePositive` into [0, 2π), both returning +0 for zero.
- `Easing` functions clamp `t` to [0, 1] and return exactly 0 and 1 at the ends, so animations land exactly on their keyframes.

#### Constant tables in hot paths
- Do not use a collection-expression span property (`static ReadOnlySpan<float> X => [ ... ]`) for constant tables on hot paths: in this build it allocated an array on every access (found by the curve allocation tests). Use `const` fields (unrolled, as in `CurveMath`'s Gauss–Legendre rule) or a `static readonly` array created once.

#### Shapes and `IShape2D`
- Every closed shape implements `IShape2D` (`Area`, `Perimeter`, `Centroid`, `Bounds`, `Contains(Point2D)`, `ClosestPoint(Point2D)`). Shapes are closed regions: containment includes the boundary, and `ClosestPoint` treats the shape as solid (a point inside returns itself).
- Generic code consumes shapes as `where T : struct, IShape2D` (and takes `in T`); adding `allows ref struct` also accepts the span-backed `PolygonView2D`, which implements the interface but, being a ref struct, can never be boxed. The JIT specializes these calls, so nothing is boxed; tests verify 0 bytes allocated. A parameter or variable typed `IShape2D` boxes and is not used in Core.
- Shapes provide `Translate(Vector2D)`; rotated shapes (`OrientedRectangle2D`, `Ellipse2D`) also provide `Rotate(radians)` about their center, renormalizing the axis so repeated rotation does not drift. Only `Triangle2D` provides `Transform(in Matrix2D)`, because triangles are closed under affine maps; a rectangle or circle under shear or non-uniform scale is a different shape, so those transforms are left to callers (use `Matrix2D.TransformBounds` for bounding boxes).
- **Degenerate shapes are valid.** Zero radii, zero extents, coincident capsule ends, and collinear triangles are accepted (like zero-length segments). Their queries stay well defined: a collinear triangle contains only points on its edges and has no circumcircle or barycentric coordinates (`Try…` methods return `false`; the throwing variants throw `InvalidOperationException`); a flat ellipse contains and projects onto its segment.
- **Rotated shapes share a local frame.** `OrientedRectangle2D` and `Ellipse2D` expose `ToLocal` / `FromLocal`, which map points to coordinates along `AxisX` and `AxisY` with two dot products. Containment and closest-point queries run in that frame.

#### Documentation enforcement
- `src/Directory.Build.props` turns XML-doc warnings into build errors for the shipped libraries (`Euclid2D.Core`, `Euclid2D.SkiaSharp`): a public member without a doc comment, a `<param>` that doesn't match the signature, or an unresolvable `cref` fails the build. Tests, samples, and benchmarks are exempt.

#### Formatting
- `ToString` uses the invariant culture.
- Points format as `(x, y)`; vectors format as `<x, y>`, so the two are easy to tell apart in the debugger.

#### Constants
- `Vector2D` provides `Zero`, `UnitX`, and `UnitY`, and deliberately **no `One`**: (1, 1) has length √2 and the name invites mistaking it for a unit vector.
- Constants are exposed as static properties returning new values, not `static readonly` fields.

#### Tests
- Each type has a test class in `tests/Euclid2D.Core.Tests` mirroring the source folder (for example, `Primitives/Point2DTests.cs`).
- Tests cover construction and validation, degenerate cases, exact vs. approximate equality, hashing (including -0), invariant-culture formatting, and a zero-allocation check using `GC.GetAllocatedBytesForCurrentThread()` after a warm-up call.

### 5.8 Affine Transforms (`Matrix2D`)
- **Column vectors.** `p′ = M · p`, with elements `M11 M12 M13 / M21 M22 M23`; the first two columns are the images of +x and +y, and `(M13, M23)` is the translation. Chosen over `System.Numerics.Matrix3x2`'s row-vector layout because SkiaSharp (`SKMatrix`: ScaleX, SkewX, TransX / SkewY, ScaleY, TransY), Unity, and Manim/numpy all use column vectors, so adapters copy fields one-to-one with no transpose.
- **Composition.** `A * B` (and `Multiply(in A, in B)`) applies `B` first, then `A`. `CreateTRS(t, θ, s)` is `T · R · S`: scale, then rotate counter-clockwise, then translate. Pivot overloads of `CreateRotation` and `CreateScale` are `T(pivot) · X · T(−pivot)`.
- **Size and passing.** 24 bytes, so passed by `in`. `default(Matrix2D)` is the zero matrix; use `Identity`.
- **Inversion.** `TryInvert` returns `false` and `Invert` throws `InvalidOperationException` when a basis column is shorter than the tolerance or the columns are nearly parallel (`|det| ≤ ε · |col1| · |col2|`), the collinearity rule from the conventions document. The test is scale-independent for well-conditioned matrices, so a small uniform scale is still invertible.
- **Applying.** `TransformPoint` applies translation; `TransformVector` does not and does not renormalize. `TransformBounds` returns the AABB of a transformed rectangle via the center-and-absolute-extents method. Results are unchecked, like arithmetic operators.
- **Orientation.** A negative `Determinant` mirrors the plane and reverses winding order; algorithms that depend on winding must account for it.


### 5.9 Curves (`ICurve2D`)
- **Parameterization.** Every curve maps `t` in [0, 1] from `StartPoint` to `EndPoint`; `t` is not clamped. `Arc2D` maps `t` linearly to angle, so it moves at constant speed. Béziers and paths do not, so constant-speed animation uses arc length: `PointAtLength(distance)` = `PointAt(ParameterAtLength(distance))`, with distances clamped to [0, `Length`].
- **Derivative, tangent, normal.** `DerivativeAt` is the raw velocity `dP/dt`. `TangentAt` normalizes it; where it vanishes it uses the derivative slightly inside the curve (the limiting direction of travel), returning `Vector2D.Zero` only for a curve that does not move. `NormalAt` is the **left** normal (tangent rotated +π/2), matching `LineSegment2D.Normal`: it points toward the center of a counter-clockwise arc.
- **Arc length.** `Arc2D` is exact. Béziers use composite Gauss–Legendre quadrature (4 panels × 8 points), deterministic and allocation-free; `ParameterAtLength` runs a bracketed Newton iteration that integrates only each step. Accuracy degrades gracefully near cusps.
- **Paths.** `PathView2D` uses the Manim/SVG layout of `3n + 1` control points with shared joints and divides the global `t` evenly across segments (so `t` speed varies with segment length). Its arc-length table follows the §5.3 span conventions (`GetArcLengthTableLength` + `TryBuildArcLengthTable`) and makes distance lookup O(log n). `Arc2D.TryWriteCubicBeziers`, `CubicBezier2D.FromLineSegment`, and `QuadraticBezier2D.ToCubic` produce path segments.
- **Bounds.** Curve bounds are tight (from derivative roots or swept axis extremes), not control-point hulls.
- **Transforms.** Béziers provide exact `Transform(in Matrix2D)` (affine invariance). Arcs do not, because a circle under non-uniform scale or shear is not a circle; convert to cubics first.

### 5.10 Queries (`Intersection2D`)
- **One implementation per pair, both orders.** The swapped overload forwards and flips the manifold (`Manifold2D.Flip`). Pairs with no area on one side (circle–segment, rectangle–segment) treat the segment as a two-vertex polygon.
- **Shared algorithms.** All polygon pairs go through one Separating Axis Theorem routine on counter-clockwise vertex spans (corners from `GetCorners`, triangle vertices from `ToCounterClockwise`), with Box2D-style reference/incident edge clipping for up to two contacts. All circle–polygon pairs go through one closest-feature routine (face region, vertex region, or center inside). Degenerate edges are skipped, so zero-size rectangles and collinear triangles work.
- **Manifold contract.** `Normal` is unit and points from the first argument to the second; translating the second shape by `Normal · (Depth + ε)` separates the pair, and by `Normal · (Depth − ε)` does not. Tests check this invariant on random inputs, along with agreement between SAT and a brute-force edge/containment test, and that contacts lie on both shapes.
- **Closed shapes.** Touching counts as intersecting, with depth 0, consistent with `Contains` and `Overlaps`.
- **Raycasts.** `maxDistance` is validated (negative or NaN throws `ArgumentOutOfRangeException`; +∞ is allowed and is the default). Hit normals face the ray. Rays starting inside a shape report a hit at distance 0 with normal `−direction`, matching common engine behavior.
- **Memory.** Polygon vertices are built in `stackalloc` buffers or inline collection expressions; nothing allocates (tests verify 0 bytes).

### 5.11 Swept Collision (`Intersection2D.Sweep`)
- **Model.** The mover translates by `displacement` (`velocity · dt`) over time fraction [0, 1]; the target is static. For two moving shapes, sweep with the relative displacement.
- **Moving circle.** Each target feature is inflated by the circle's radius: edges become capsules (two offset sides plus rounded ends) and the earliest approach time over all features wins. Exact for any polygon, convex or concave, and for circles, capsules, and segments.
- **Moving rectangle.** Swept Separating Axis Theorem over both shapes' edge normals: on each axis the projection intervals give an entry and exit time; contact begins at the latest entry if it precedes the earliest exit. Exact for convex targets; concave polygons are rejected (`ArgumentException`). Against a circle, the circle is swept against the rectangle with the reversed displacement.
- **Contact semantics.** Time of first contact while approaching. Penetration beyond the tolerance at the start reports `Time = 0` with the manifold or closest-point normal. Touching at the start without approaching (resting contact sliding, or separating) reports no hit, so characters can slide along floors and walls; this is deliberately stricter than the closed-shape rule of `Intersects`.
- **Results.** `SweepHit2D.Normal` points from the static shape toward the mover (for sliding: remove the velocity component along `−Normal`). `Point` is the contact at impact; for rectangle sweeps it is the middle of the touching region.
- **Verification.** Random-motion tests check that shapes touch at the reported time, are separated just before it, and never penetrate along the path when no hit is reported.

### 5.12 Tessellation (`Tessellation2D`)
- **Error-driven sampling.** Callers state the maximum distance (`maxError`, length units) between the polyline and the true outline, and get the fewest evenly spaced samples that meet it: arcs use the sagitta bound `r(1 − cos(θ/2)) ≤ maxError` (ellipses with their larger radius, which bounds the chord error of evenly spaced parametric samples), and Béziers use `max|B″| / (8n²) ≤ maxError`. Counts are exact, so `Get…Count` sizes the buffer precisely; they are capped at `MaxSegmentCount`.
- **Output conventions.** Closed outlines are counter-clockwise without a repeated first point, ready for `PolygonView2D` and `TryWriteTriangleFan`; open curves include both end points; triangles are counter-clockwise regardless of input winding.
- **No scratch memory.** Ear clipping keeps its vertex ring packed at the end of the caller's index buffer and writes triangles from the front; the two regions never overlap before the final triangle, whose ring entries are read before it is written. The convex hull copies the input into the destination, heap-sorts it there, and builds the lower and upper chains in place, swapping popped points into a discarded region so the upper chain can use them. The BCL span sort is avoided because it boxes custom comparers.
- **Robustness.** Triangulation drops collinear vertices and rejects zero-area or self-intersecting polygons by returning `false`; the hull reduces degenerate inputs to one or two points.
## 6. Roadmap
Euclid2D.Core grows in increments, each shipped with full tests (validation, degenerate cases, `-0` hashing, invariant formatting, and 0-byte allocation checks):

1. **Foundation (done):** `Math2D` scalar/angle/interpolation helpers, `Easing`, `Matrix2D`, `IShape2D`, `Rectangle2D`, `Circle2D`, `LineSegment2D.Bounds`, and SkiaSharp `SKRect` / `SKMatrix` conversions.
2. **Remaining shapes (done):** `OrientedRectangle2D`, `Ellipse2D`, `Triangle2D` (with `WindingOrder`), `Capsule2D`, and span-backed `PolygonView2D`.
3. **Curves and paths (done):** `Arc2D`, `QuadraticBezier2D`, `CubicBezier2D`, and `PathView2D` with `PointAt` / `TangentAt` / `NormalAt`, `Split`, `Bounds`, `Length`, and arc-length reparameterization (SRS §4.3).
4. **Queries (done):** `Intersection2D` (static partial; one implementation per pair, both argument orders), the result types `Manifold2D`, `RaycastHit2D`, and `SegmentIntersection2D`, raycasts, closest-feature solvers, and bounding volumes (minimum enclosing circle).
5. **Continuous collision (done):** swept `Circle2D` and `Rectangle2D`.
6. **Tessellation (done):** `Tessellation2D` span writers for shape and curve sampling (`Get…Count` + `Try…`), ear-clipping triangulation, and monotone-chain convex hull.
