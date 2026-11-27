# Software Requirements Specification (SRS)
## Pure C# 2D Computational Geometry & Math Library

### 1. Project Overview & Goals
* **Purpose:** A high-performance, zero-allocation, thread-safe 2D geometry and mathematics library written exclusively in pure C#.
* **Target Domains:** 2D rendering/drawing pipelines (including **SkiaSharp** canvas/path/geometry workflows), physics simulations, spatial partitioning, collision detection, Manim-style animation timelines and scene layout (parametric curves, easing, affine transforms), and, optionally in the future, game engines (**Unity 7** on CoreCLR). SkiaSharp is the primary consumer today.
* **Constraints:**
    * **Language Version & Target Framework:** **C# 14.0** (`<LangVersion>14.0</LangVersion>`) on **.NET 10** (`net10.0`), set once in the root `Directory.Build.props`.
    * **Dependencies:** Zero third-party or external dependencies. Relies strictly on standard .NET Base Class Library (BCL) primitives (`System`, `System.Numerics`, `System.Runtime.CompilerServices`, `System.Runtime.InteropServices`).
    * **Dependency Isolation & Companion Interop:** The **Core Geometry Assembly** MUST remain strictly independent with zero external/third-party dependencies, relying only on standard .NET Base Class Library (BCL) types. **SkiaSharp** support MUST be provided only through the dedicated optional companion assembly `Euclid2D.SkiaSharp`, so consumers who do not use SkiaSharp incur no dependency or overhead. Compile-time symbols (such as `#if SKIASHARP`) MUST NOT be used in Core.
    * **Architecture:** Production-ready, deterministic, memory-efficient, and inherently thread-safe.

---

### 2. Core Architectural & Non-Functional Requirements

#### 2.1 Immutability & Value Semantics
* **Read-Only Value Types:** All primitive mathematical structures and geometric shapes MUST be declared as nominal `readonly record struct` types (no positional parameter list) with get-only properties, a validating public constructor, a user-defined `Equals(T)`, and custom `GetHashCode()` (via `Math2D.NormalizeForHash`) and `ToString()` overrides. `init` and `set` accessors are not used, so `with` expressions cannot bypass validation. Span-backed types remain `readonly ref struct`, since a ref struct cannot be a record.
* **Thread Safety:** Because all core primitives are immutable `readonly record struct` types with no shared mutable static state, all read and mathematical operations are inherently thread-safe for concurrent simulation loops and multi-threaded job systems (e.g., Unity C# Job System).
* **Memory Layout:** Apply `[StructLayout(LayoutKind.Sequential)]` on all primitives to guarantee predictable memory alignment, cache locality, and seamless blittable interop with native rendering/physics buffers.

#### 2.2 Performance & Memory Efficiency
* **Zero Heap Allocations:** Core math, intersections, transformations, and distance queries MUST NOT allocate on the managed heap (no `new class()`, boxing, LINQ, or closures in hot paths).
* **Pass-by-Reference:** Structs of 16 bytes or more (e.g., `Matrix2D`, `Rectangle2D`, `LineSegment2D`, `OrientedRectangle2D`, `Triangle2D`) MUST be accepted as `in` parameters to prevent unnecessary copying. Smaller structs (`Point2D`, `Vector2D`, `Circle2D`) MUST be passed by value, since `in` gives no benefit for them and can be slower.
* **Aggressive Inlining:** Decorate small, high-frequency properties, operators, and helper methods with `[MethodImpl(MethodImplOptions.AggressiveInlining)]`.
* **Buffer Reuse for Variable-Size Shapes:** Shapes with dynamic vertex counts (e.g., `Polygon`, `Polyline`) MUST operate on `ReadOnlySpan<Point2D>` / `Span<Point2D>` or `ReadOnlyMemory<Point2D>` rather than forcing `List<T>` or `T[]` allocations.
* **Span Output Conventions:** Variable-size outputs MUST provide a maximum-count sizing helper and a `TryX(..., Span<T> destination, out int written)` method that returns `false` (not throw) when `destination` is too small. Fixed-size outputs (e.g., rectangle corners) MUST throw `ArgumentException` when the buffer is shorter than required. See `ARCHITECTURE.md` §5.3.

#### 2.3 Unity 7 & Cross-Runtime Compatibility
* **Target Framework:** `net10.0`, matching the .NET 10 / C# 14 scripting baseline Unity 7 adopts with CoreCLR. Unity builds still on the .NET Standard 2.1 API (Unity 6.x and early Unity 7 alphas) cannot load these assemblies; see `UNITY7-AND-SKIASHARP-INTEGRATION.md` §2.
* **Unity Interop:** The core assembly MUST NOT reference `UnityEngine.dll` or contain Unity-conditional code (`#if UNITY_...`); because Core is shipped to Unity as a prebuilt DLL, such code would never be compiled in. Conversions between Core types and Unity types (`Vector2`, `Vector3`), radian/degree conversion, and Inspector-editable mirror types are provided by the Unity-side adapter, as specified in `UNITY7-AND-SKIASHARP-INTEGRATION.md`.

#### 2.4 SkiaSharp Interoperability & Drawing Integration
* **Primitive Conversions (Zero/Minimal Allocation):** Provide explicit or extension conversion helpers between core value types and SkiaSharp structs where applicable, such as:
    * `Point2D` / `Vector2D` <-> `SKPoint`
    * `Rectangle2D` <-> `SKRect`
    * `Matrix2D` <-> `SKMatrix`
* **Canvas & Path Drawing Helpers:**
    * Provide extension methods to draw or append core geometric primitives onto an `SKCanvas` or `SKPath` (e.g., drawing `LineSegment2D`, `Ray2D` clipped to bounds, `Circle2D`, `Ellipse2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `Capsule2D`, and `PolygonView2D` / `ReadOnlySpan<Point2D>`). Implemented as `SkiaDraw` (immediate, allocation-free drawing with pixel-sized strokes, view culling, and `DrawWorldPath` for world-space paths) and `SkiaPaths` (appending shapes, arcs, Béziers, `PathView2D`, polygons, and `Tessellation2D` triangle lists to a caller-owned `SKPathBuilder`, since SkiaSharp 4 makes `SKPath` mutation obsolete).
    * Reuse `Span<Point2D>` / `ReadOnlySpan<SKPoint>` buffers where possible during tessellation and path construction to minimize heap allocations during frame rendering. `SkiaConversions.AsSKPoints` reinterprets a `ReadOnlySpan<Point2D>` as `ReadOnlySpan<SKPoint>` without copying.
* **Coordinate & Winding Awareness:**
    * Document SkiaSharp coordinate conventions clearly in XML comments (such as top-left origin `(0, 0)` with `+Y` downward on `SKCanvas`, and clockwise vs. counter-clockwise path direction semantics when building `SKPath` objects for hit-testing or clipping).
    * Support converting SkiaSharp `SKPath` contour/point data into span-backed views or buffers for simulation, spatial queries, and collision checks without mutating the source `SKPath`.

---

### 3. Functional Requirements: Mathematical Primitives

#### 3.1 Scalar Math & Floating-Point Precision (`Math2D`)
* **Precision:** All Core types and operations use `float` (`Single`) for Unity and SkiaSharp alignment. No `double` overloads are provided.
* **Epsilon Comparisons:** The default tolerance is `1e-5f`, exposed as a named constant, with overloads accepting a caller-supplied tolerance. Length-based comparisons use the tolerance directly; collinearity, parallelism, and zero-area tests scale it by the operands' size, as specified in `COORDINATE-AND-WINDING-CONVENTIONS.md`.
* **Core Utilities:** Constants (`Pi`, `Tau`, `HalfPi`, degree/radian factors); clamping (`Clamp`, `Clamp01`); interpolation (`Lerp`, `InverseLerp`, `Remap`, `SmoothStep`, `SmootherStep`); angle helpers (`DegreesToRadians`, `RadiansToDegrees`, `WrapAngle` into (−π, π], `WrapAnglePositive` into [0, 2π), `DeltaAngle`, `LerpAngle` along the shortest arc); and scalar `ApproximatelyEquals` / `IsNearlyZero`.
* **Scalar NaN Policy:** Pure scalar helpers behave like `MathF`: NaN and infinity in value arguments propagate rather than throw. Structural arguments are validated (`Clamp` throws `ArgumentException` when `min > max`; tolerances throw `ArgumentOutOfRangeException`).
* **Easing (`Easing`):** Static rate functions for animation timelines that map normalized time `t` (clamped to [0, 1]) to an interpolation parameter, exactly 0 at `t = 0` and 1 at `t = 1`: `Linear`, `SmoothStep`, `SmootherStep`, `Quad`/`Cubic`/`Sine`/`Expo` `In`/`Out`/`InOut`, and `ThereAndBack`. They are plain static methods, so they can be selected through function pointers without allocating.

#### 3.2 Points & Vectors
* **`Point2D` (`readonly record struct`):**
    * Represents an absolute position `(x, y)` in 2D Euclidean space.
    * Distinct type from `Vector2D` to enforce semantic correctness:
        * `Point2D - Point2D = Vector2D` (displacement)
        * `Point2D + Vector2D = Point2D` (translation)
        * `Point2D + Point2D` is disallowed (prevents nonsensical coordinate addition).
    * Methods: `DistanceTo`, `DistanceSquaredTo`, `Midpoint`, `Lerp`.
* **`Vector2D` (`readonly record struct`):**
    * Represents direction and magnitude `(x, y)`.
    * Standard constants: `Zero`, `UnitX`, `UnitY`. There is deliberately no `One` constant: (1, 1) has length √2, and the name invites mistaking it for a unit vector. Use `new Vector2D(1f, 1f)` when that value is needed.
    * Factory: `FromAngle(radians)` returns the unit vector at an angle measured counter-clockwise from +x.
    * Operations: Addition, subtraction, scalar multiplication/division, unary negation, `Dot`, `Cross` (2D wedge/perp-dot product returning scalar), `Magnitude`, `MagnitudeSquared`, `Normalize`, `NormalizeSafe` (handles zero-length vectors without `NaN`), `Perpendicular` (CW/CCW), `Reflect`, `ProjectOnto`, `Rotate`, `AngleTo`, `SignedAngleTo`.

#### 3.3 Transformation Matrices
* **`Matrix2D` (`readonly record struct`):**
    * 2D affine transformation matrix supporting translation, rotation, uniform/non-uniform scaling, and shearing. Stored as `M11 M12 M13 / M21 M22 M23` (24 bytes, passed `in`) with the **column-vector** convention `p′ = M · p`; `(M13, M23)` is the translation. This maps one-to-one onto SkiaSharp `SKMatrix` and Unity. `A * B` applies `B` first, then `A`, so `CreateTRS` = `T · R · S`.
    * Methods: `Identity`, `CreateTranslation`, `CreateRotation` (optionally about a pivot), `CreateScale` (uniform, non-uniform, about a pivot), `CreateShear`, `CreateTRS` (Translation-Rotation-Scale), `Determinant`, `Invert` (with `TryInvert` boolean guard), `Multiply`, `TransformPoint(Point2D)`, `TransformVector(Vector2D)` (ignores translation), `TransformBounds(in Rectangle2D)`. Inversion treats the matrix as singular when a basis column is shorter than the tolerance or `|det| ≤ ε · |col1| · |col2|`.

---

### 4. Functional Requirements: Linear & Curved Primitives

#### 4.1 Linear Primitives
* **`Line2D` (`readonly record struct`):** Infinite oriented line stored as `Origin` (`Point2D`) and unit `Direction` (`Vector2D`). Factories: `FromPoints`, `FromPointAndDirection`, `FromPointAndAngle`, `FromImplicit(a, b, c)`. Supports `GetPoint(t)`, `Normal`, `SignedDistance(Point2D)`, `DistanceTo(Point2D)`, `ClosestPoint(Point2D)`, `SideOf(Point2D)` (left/right/collinear classification), `ToImplicit()`, and `IsCoincident(Line2D)`. See `ARCHITECTURE.md` §5.5.
* **`Ray2D` (`readonly record struct`):** Origin `Point2D` and normalized direction `Vector2D`. Supports `GetPoint(float distance)`, `ClosestPoint(Point2D)`, `DistanceTo(Point2D)`.
* **`LineSegment2D` (`readonly record struct`):** Defined by `Start` (`Point2D`) and `End` (`Point2D`). Properties: `Length`, `LengthSquared`, `Midpoint`, `Direction`, `Normal`. Methods: `ClosestPoint(Point2D)`, `DistanceTo(Point2D)`, `Bounds` (returns `Rectangle2D`).

#### 4.2 Closed 2D Shapes (Structs)
All closed shapes MUST implement a common `IShape2D` interface. Generic code MUST consume it through constraints (`where T : struct, IShape2D`, adding `allows ref struct` to accept `PolygonView2D`), which avoids boxing; passing a shape as an `IShape2D`-typed value or parameter boxes it and MUST NOT be used in hot paths. Contract: `Area`, `Perimeter`, `Centroid`, `Bounds` (`Rectangle2D`), `Contains(Point2D)`, and `ClosestPoint(Point2D)`. Shapes are closed regions (containment includes the boundary) and `ClosestPoint` treats them as solid. Orientation is reported by the `WindingOrder` enum (`Clockwise = -1`, `Collinear = 0`, `CounterClockwise = 1`, equal to the sign of the signed area).

* **`Rectangle2D` (AABB - Axis-Aligned Bounding Box, `readonly record struct`):**
    * Defined by `Min` (`Point2D`) and `Max` (`Point2D`), with convenience constructors for `(x, y, width, height)` and `(center, size)`.
    * Operations: `Width`, `Height`, `Center`, `Size`, `Union`, `Intersect` (overlap region), `Expand`, `Contains(in Rectangle2D)`, `Overlaps(in Rectangle2D)`.
* **`OrientedRectangle2D` (OBB, `readonly record struct`):**
    * Defined by `Center` (`Point2D`), `HalfExtents` (`Vector2D`), and unit axis `AxisX` (`Vector2D`); `AxisY` and `Rotation` (radians) are computed. Built from an angle with `FromAngle(center, halfExtents, radians)`. See `ARCHITECTURE.md` §5.6.
    * Also `FromRectangle(in Rectangle2D)`. Operations: `Width`, `Height`, `ToLocal` / `FromLocal` (dot products with the axes, no trigonometry), `GetCorners` (counter-clockwise, into a caller-provided `Span<Point2D>` of length 4; throws if shorter), `Contains(Point2D)`, `ClosestPoint(Point2D)`, `Translate`, and `Rotate(radians)` about the center (axis renormalized).
* **`Circle2D` (`readonly record struct`):**
    * Defined by `Center` (`Point2D`) and `Radius` (`float`).
    * Operations: `Diameter`, `Circumference`, `Area`, `Contains(Point2D)`, `Overlaps(Circle2D)`, `PointAtAngle(float radians)`.
* **`Ellipse2D` (`readonly record struct`):**
    * Defined by `Center` (`Point2D`), `RadiusX` (`float`), `RadiusY` (`float`), and unit axis `AxisX` (`Vector2D`); `AxisY` and `Rotation` (radians) are computed. Built from an angle with `FromAngle(center, radiusX, radiusY, radians)`. See `ARCHITECTURE.md` §5.6.
    * Also `FromCircle(Circle2D)`. Radii may be zero (a segment or point ellipse). Operations: `Area`, `Perimeter` (Ramanujan's second approximation; exact for circles, about 0.04% low for a fully flattened ellipse), `ToLocal` / `FromLocal`, `Contains(Point2D)`, `ClosestPoint(Point2D)` (trig-free iterative projection, float-accurate), `PointAtAngle` / `TangentAtAngle` / `NormalAtAngle` (parametric angle; increasing angle runs counter-clockwise; normal points outward), `Translate`, and `Rotate`.
* **`Triangle2D` (`readonly record struct`):**
    * Defined by vertices `A`, `B`, `C` (`Point2D`).
    * Degenerate (collinear) triangles are valid, using the scale-independent collinearity rule. Properties & Operations: `SignedArea`, `Area`, `WindingOrder`, `IsDegenerate`, `Perimeter`, `Centroid`, `Incenter`, `EdgeAB` / `EdgeBC` / `EdgeCA`, `Circumcircle` (throws `InvalidOperationException` when degenerate) with `TryGetCircumcircle`, `TryGetBarycentricCoordinates(Point2D, out wa, out wb, out wc)` (false when degenerate), `Contains(Point2D)` (either winding), `ClosestPoint(Point2D)`, `GetVertices(Span<Point2D>)` (throws if shorter than 3), `ToCounterClockwise`, `Translate`, and `Transform(in Matrix2D)` (exact: triangles are closed under affine maps).
* **`Capsule2D` (`readonly record struct`):**
    * Defined by `PointA`, `PointB` (`Point2D`), and `Radius` (`float`). Essential for 2D character controllers and swept-circle simulations.
    * Coincident end points give a circle; a zero radius gives a segment. Operations: `Segment`, `SegmentLength`, `Area` (`2rL + πr²`), `Perimeter` (`2L + 2πr`), `Centroid`, `Bounds`, `Contains(Point2D)`, `ClosestPoint(Point2D)`, `Translate`.
* **`PolygonView2D` (`readonly ref struct`):**
    * Operates over `ReadOnlySpan<Point2D>` for zero-allocation queries on arbitrary vertex buffers.
    * Implements `IShape2D` (a ref struct may implement interfaces; it can never be boxed). The constructor requires at least 3 finite vertices; the polygon closes implicitly. Operations: `Count`, indexer, `GetEdge(int)`, `SignedArea` (shoelace, relative to the first vertex for precision), `Area`, `WindingOrder` (zero-area test scaled by size squared), `Perimeter`, `Centroid` (vertex average for zero-area polygons), `Bounds`, `IsConvex` (consistent turn direction and a total turn of ±2π, so star polygons are rejected), `Contains(Point2D)` (nonzero winding rule, boundary within tolerance included), and `ClosestPoint(Point2D)`. As a ref struct it has no value equality.

#### 4.3 Curves & Paths (Manim-style animation core)
All curves implement the `ICurve2D` contract, consumed through `where T : struct, ICurve2D, allows ref struct` (no boxing): `StartPoint`, `EndPoint`, `PointAt(t)`, `DerivativeAt(t)` (velocity `dP/dt`), `TangentAt(t)` (unit direction of travel), `NormalAt(t)` (left normal: the tangent rotated +π/2), `Length` (arc length), tight `Bounds` for `t` in [0, 1], `ParameterAtLength(distance)`, and `PointAtLength(distance)` for constant-speed motion. `t` is 0 at the start and 1 at the end and is not clamped (values outside [0, 1] extrapolate); distances are clamped to [0, `Length`]. Where the derivative vanishes (a Bézier end point whose control point coincides with it), `TangentAt` returns the limiting direction of travel; it returns `Vector2D.Zero` only if the curve does not move. Each concrete curve also provides `Split(t, out first, out second)` (t in [0, 1], else `ArgumentOutOfRangeException`), `Reverse`, and `Translate`.
* **`Arc2D` (`readonly record struct`, 20 bytes):** `Center`, `Radius`, `StartAngle`, and signed `SweepAngle` (radians; positive sweeps counter-clockwise; sweeps beyond a full turn are allowed). `t` maps linearly to the angle, so length (`r·|sweep|`) and arc-length lookup are exact. Also `EndAngle`, `Circle`, and conversion to cubic Béziers: `GetCubicBezierPointCount()` + `TryWriteCubicBeziers(Span<Point2D> destination, out int written)` (one cubic per quarter turn, radial error below 2.7e-4·r), in the `PathView2D` layout.
* **`QuadraticBezier2D` (`readonly record struct`, 24 bytes):** Control points `P0`, `P1`, `P2`. Also `ToCubic()` (exact degree elevation) and `Transform(in Matrix2D)` (exact: Béziers are affine-invariant).
* **`CubicBezier2D` (`readonly record struct`, 32 bytes):** Control points `P0`–`P3`; the building block of animated paths, as in Manim. Also `FromLineSegment` (straight, constant-speed), `FromQuadratic`, and `Transform(in Matrix2D)`.
* **`PathView2D` (`readonly ref struct`):** A piecewise cubic Bézier path over a `ReadOnlySpan<Point2D>` of `3n + 1` control points (segments share end points). The global `t` is divided evenly across segments. Provides `SegmentCount`, `GetSegment(i)`, `IsClosed`, the `ICurve2D` members, and an arc-length table: `GetArcLengthTableLength()` + `TryBuildArcLengthTable(Span<float> destination, out int written)` (cumulative lengths at segment boundaries) with `ParameterAtLength(distance, ReadOnlySpan<float> table)` for O(log n) lookup.
* **Numerics:** Bézier arc length uses composite 8-point Gauss–Legendre quadrature (4 panels, 32 speed samples), accurate to about 1e-5 relative for smooth curves; `ParameterAtLength` uses bracketed Newton iteration on the arc-length function.
---

### 5. Functional Requirements: Computational Geometry & Simulation Engine

#### 5.1 Collision & Intersection Queries (`Intersection2D`)
Single-shape operations (area, bounds, point containment, closest point, transforms) are instance members of each shape. All queries involving two shapes are static members of `Intersection2D`, with each pair implemented once and exposed in both argument orders. See `ARCHITECTURE.md` §5.4.

Provide static, allocation-free boolean overlap tests (`Intersects`) and detailed contact solvers (`TryIntersect` outputting a `readonly record struct` `Manifold2D`: a unit `Normal` pointing from the first argument to the second, a non-negative `Depth` such that moving the second shape by `Normal · Depth` separates them, and one or two contact points). Shapes are closed, so touching shapes intersect with depth 0. Polygon pairs use one Separating Axis Theorem implementation with Box2D-style reference-edge clipping; circle pairs use one closest-feature implementation. Same-type pairs are included (their `Intersects` forwards to the instance `Overlaps`).
* **Raycasting:** `Raycast(in Ray2D, shape, out RaycastHit2D, float maxDistance = ∞)` against `LineSegment2D`, `Circle2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `Ellipse2D` (exact, via the unit-circle mapping), and `PolygonView2D` (convex or concave). `RaycastHit2D` holds the hit `Point`, the `Distance` along the ray, and a unit `Normal` facing back toward the ray. A ray starting inside a shape hits at distance 0 with normal `−direction`; a ray along a collinear segment hits its nearest shared point.
* **Primitive vs. Primitive Overlap & Contact Manifolds:**
    * `Circle2D` vs. `Circle2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `LineSegment2D`, `Capsule2D`.
    * `Rectangle2D` vs. `Rectangle2D`, `Triangle2D`, `LineSegment2D`.
    * `OrientedRectangle2D` vs. `OrientedRectangle2D` (Separating Axis Theorem - SAT).
    * `Triangle2D` vs. `Triangle2D` (SAT).
    * `LineSegment2D` vs. `LineSegment2D`: `Intersect` returns a `SegmentIntersection2D` whose `Kind` (`SegmentIntersectionKind`) is `None`, `Point`, or `Overlap` (a collinear shared sub-segment ordered along the first segment); tolerances are in length units.
    * `Line2D` vs. `Line2D`: `TryIntersect(out Point2D)`; parallel or coincident lines report no single point.

#### 5.2 Swept Collision (Continuous Collision Detection - CCD)
* Linear sweep tests `Intersection2D.Sweep(moving, displacement, target, out SweepHit2D)` for a moving `Circle2D` (against `Circle2D`, `Capsule2D`, `LineSegment2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, and convex or concave `PolygonView2D`) and a moving `Rectangle2D` (against `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `LineSegment2D`, convex `PolygonView2D`, and `Circle2D`), preventing tunneling in high-speed simulations. The displacement is `velocity · dt`.
* `SweepHit2D` reports `Time` (the fraction of the displacement in [0, 1] at first contact), the contact `Point`, and a unit `Normal` pointing from the static shape toward the mover.
* Semantics: the result is the first contact while the shapes move into each other; shapes already penetrating beyond the tolerance report `Time = 0`; shapes that only touch at the start and slide along or separate report no hit, so resting contact does not block motion.

#### 5.3 Drawing & Tessellation Utilities (`Tessellation2D`)
To support rendering pipelines without allocating intermediate arrays, `Tessellation2D` provides `Span<T>` writers, each with a `Get…Count` sizing method and a `Try…(…, Span<T> destination, out int written)` method:
* **Curve & Shape Discretization:** `TrySampleCircle`, `TrySampleEllipse` (closed, counter-clockwise outlines), `TrySampleArc` (open), `TrySampleCapsule` (closed), `TrySampleBezier` (quadratic and cubic, open), and `TrySamplePath` (joints written once), each driven by a maximum chord error `maxError` in length units (sagitta bound for arcs, `max|B″| / (8n²)` for Béziers), plus point-count overloads for circles and ellipses and the angular helper `GetSegmentCount(radius, sweep, maxError)`. Generic `TrySampleCurve<T>` (uniform `t`) and `TrySampleCurveByLength<T>` (equal arc length) accept any `ICurve2D`. Segment counts are capped at `MaxSegmentCount` (65,536).
* **Triangle Fans:** `GetTriangleFanIndexCount` + `TryWriteTriangleFan` for convex outlines.
* **Triangulation:** Ear-clipping triangulation for simple polygons (convex or concave, either winding) into a caller-provided `Span<int>` index buffer (`GetTriangulationIndexCount` + `TryTriangulate`), emitting counter-clockwise triangles, dropping collinear vertices, and returning `false` for self-intersecting or zero-area input. It uses no extra memory: the working vertex ring lives in the unused tail of the index buffer.
* **Convex Hull:** Monotone Chain (`O(n log n)`) convex hull (`GetMaxConvexHullCount` + `TryComputeConvexHull`) writing counter-clockwise vertices from the lowest-leftmost point into an output `Span<Point2D>`, excluding collinear and duplicate points, built in place in the destination (in-place heapsort; no extra memory).

#### 5.4 Spatial Queries (Allocation-Free)
* **Bounding Volume Generation:** `Rectangle2D.FromPoints` (tight AABB) and `Circle2D.FromPoints` (minimum enclosing circle, iterative Welzl's algorithm visiting points in a deterministic pseudo-random order, expected linear time) from a `ReadOnlySpan<Point2D>`.
* **Closest Feature Solvers:** `Intersection2D.ClosestPoints` for two segments and for a circle and a triangle (returning the distance and the closest pair), and `PolygonView2D.ClosestPointOnBoundary(point, out edgeIndex)` for point-to-polygon-edge.

---

### 6. Code Quality, API Design & Verification Standards

#### 6.1 C# 14 Idioms
* Use **file-scoped namespaces** (`namespace Euclid2D.Core;`) and rely on **implicit usings** for common BCL namespaces (but never LINQ in Core or adapter code).
* Declare value types as nominal **`readonly record struct`**; do not declare `==`, `!=`, or `Equals(object)` (the compiler generates them from `Equals(T)`).
* Use **primary constructors** only where no invariant can be bypassed; validated types keep explicit constructors.
* Use **collection expressions** (`[...]`), the **`field`** keyword, and **target-typed `new()`** where they make code clearer.
* Use **pattern matching** (`is`, `and`, `or`, relational and list patterns) for clean geometric classification (e.g., quadrant checks, winding order).

#### 6.2 Defensive Validation & Determinism
* **Input Validation (hybrid policy):**
    * Public constructors MUST throw on invalid input: `ArgumentException` for non-finite values (`NaN`, `Infinity`) and `ArgumentOutOfRangeException` for violated invariants (e.g., negative radius in `Circle2D`, `Min > Max` in `Rectangle2D`), with clear diagnostics.
    * Constructors MUST NOT silently normalize. Normalization is offered only through explicitly named factory methods (e.g., `Rectangle2D.FromCorners(a, b)`, which orders any two corners into `Min`/`Max`).
    * Internal code that already guarantees valid values (e.g., intersection results, transformed shapes) MAY construct types through internal unchecked paths to keep hot paths free of redundant checks.
* **Equality:** `==`, `!=`, `Equals`, and `GetHashCode` MUST be exact and mutually consistent. Every primitive and shape MUST provide `ApproximatelyEquals` with a default-tolerance overload and a caller-supplied-tolerance overload. Tolerance-based comparison MUST NOT be used for `==` or hashing.
* **NaN / Infinity Guards:** Provide `IsValid` / `IsFinite` properties on all primitives to catch simulation instabilities early.
* **XML Documentation:** 100% of public types, methods, properties, and parameters MUST have comprehensive XML doc comments (`/// <summary>`, `<param>`, `<returns>`) explaining coordinate conventions (e.g., right-handed vs. left-handed angle rotation, CCW winding order).

#### 6.3 Testing & Benchmarking Requirements
* **Unit Test Coverage:** At least 95% branch coverage across all primitives, degenerate cases (zero-length segments, collinear triangles, tangent intersections, parallel rays), and floating-point boundary conditions.
* **Allocation Verification:** Automated benchmark/memory tests verifying `0 B` allocated on the managed heap across all intersection, distance, transformation, and span-based tessellation APIs.
* **Interop & Rendering Parity Tests:** Include unit tests verifying round-trip conversions (`Point2D`, `Rectangle2D`, `Matrix2D`), boundary/degenerate values, and `SKPath` / `SKCanvas` drawing helpers when SkiaSharp is referenced, while keeping core library unit tests runnable with zero SkiaSharp dependency.