# ARCHITECTURE.md — Euclid2D Architecture

## 1. Architectural Vision
Euclid2D follows a **layered, zero-allocation, data-oriented value-type architecture** designed for deterministic 2D math, simulation, and rendering across environments such as Unity 7 (CoreCLR, `net10.0` / C# 14) and SkiaSharp.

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
- **Interop Layer (`Euclid2D.SkiaSharp`)**: Translates core primitives to/from SkiaSharp types (`SKPoint`, `SKRect`, `SKMatrix`) and draws onto `SKCanvas` / `SKPath` while keeping `Euclid2D.Core` clean. It flips y with a canvas transform (`SkiaViewport` + `SkiaWorldScope`) and draws with pixel-sized strokes, markers, arrowheads, and upright text; see `UNITY7-AND-SKIASHARP-INTEGRATION.md` §4.
- **Unity Adapter (Unity project side)**: Converts Core types to and from Unity types, converts radians to degrees, and provides Inspector-editable mirror types. Not part of this solution.
- **Samples (`Euclid2D.Samples.Desktop`)**: Desktop demonstrations using Core and the SkiaSharp adapter.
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
  - `Bounds` (returning `Rectangle2D`) is deferred until `Rectangle2D` exists.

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
