# Software Requirements Specification (SRS)
## Pure C# 2D Computational Geometry & Math Library

### 1. Project Overview & Goals
* **Purpose:** A high-performance, zero-allocation, thread-safe 2D geometry and mathematics library written exclusively in pure C#.
* **Target Domains:** 2D rendering/drawing pipelines (including **SkiaSharp** canvas/path/geometry workflows), physics simulations, spatial partitioning, collision detection, and game engines (specifically targeting **Unity 7** on CoreCLR).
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
    * Provide extension methods to draw or append core geometric primitives onto an `SKCanvas` or `SKPath` (e.g., drawing `LineSegment2D`, `Ray2D` clipped to bounds, `Circle2D`, `Ellipse2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `Capsule2D`, and `PolygonView2D` / `ReadOnlySpan<Point2D>`).
    * Reuse `Span<Point2D>` / `ReadOnlySpan<SKPoint>` buffers where possible during tessellation and path construction to minimize heap allocations during frame rendering.
* **Coordinate & Winding Awareness:**
    * Document SkiaSharp coordinate conventions clearly in XML comments (such as top-left origin `(0, 0)` with `+Y` downward on `SKCanvas`, and clockwise vs. counter-clockwise path direction semantics when building `SKPath` objects for hit-testing or clipping).
    * Support converting SkiaSharp `SKPath` contour/point data into span-backed views or buffers for simulation, spatial queries, and collision checks without mutating the source `SKPath`.

---

### 3. Functional Requirements: Mathematical Primitives

#### 3.1 Scalar Math & Floating-Point Precision (`Math2D`)
* **Precision:** All Core types and operations use `float` (`Single`) for Unity and SkiaSharp alignment. No `double` overloads are provided.
* **Epsilon Comparisons:** The default tolerance is `1e-5f`, exposed as a named constant, with overloads accepting a caller-supplied tolerance. Length-based comparisons use the tolerance directly; collinearity, parallelism, and zero-area tests scale it by the operands' size, as specified in `COORDINATE-AND-WINDING-CONVENTIONS.md`.
* **Core Utilities:** Fast clamping, linear interpolation (`Lerp`, `InverseLerp`, `SmoothStep`), angle normalization (`WrapAngle`, `DegreesToRadians`, `RadiansToDegrees`), and deterministic trigonometry helpers.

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
    * 2D affine transformation matrix supporting translation, rotation, uniform/non-uniform scaling, and shearing.
    * Methods: `CreateTranslation`, `CreateRotation`, `CreateScale`, `CreateTRS` (Translation-Rotation-Scale), `Invert` (with `TryInvert` boolean guard), `Multiply`, `TransformPoint(Point2D)`, `TransformVector(Vector2D)`.

---

### 4. Functional Requirements: Linear & Curved Primitives

#### 4.1 Linear Primitives
* **`Line2D` (`readonly record struct`):** Infinite oriented line stored as `Origin` (`Point2D`) and unit `Direction` (`Vector2D`). Factories: `FromPoints`, `FromPointAndDirection`, `FromPointAndAngle`, `FromImplicit(a, b, c)`. Supports `GetPoint(t)`, `Normal`, `SignedDistance(Point2D)`, `DistanceTo(Point2D)`, `ClosestPoint(Point2D)`, `SideOf(Point2D)` (left/right/collinear classification), `ToImplicit()`, and `IsCoincident(Line2D)`. See `ARCHITECTURE.md` §5.5.
* **`Ray2D` (`readonly record struct`):** Origin `Point2D` and normalized direction `Vector2D`. Supports `GetPoint(float distance)`, `ClosestPoint(Point2D)`, `DistanceTo(Point2D)`.
* **`LineSegment2D` (`readonly record struct`):** Defined by `Start` (`Point2D`) and `End` (`Point2D`). Properties: `Length`, `LengthSquared`, `Midpoint`, `Direction`, `Normal`. Methods: `ClosestPoint(Point2D)`, `DistanceTo(Point2D)`, `Bounds` (returns `Rectangle2D`).

#### 4.2 Closed 2D Shapes (Structs)
All closed shapes MUST implement a common `IShape2D` interface. Generic code MUST consume it through constraints (`where T : struct, IShape2D`), which avoids boxing; passing a shape as an `IShape2D`-typed value or parameter boxes it and MUST NOT be used in hot paths. Contract: `Area`, `Perimeter`, `Centroid`, `Bounds` (`Rectangle2D`), `Contains(Point2D)`, and `ClosestPoint(Point2D)`.

* **`Rectangle2D` (AABB - Axis-Aligned Bounding Box, `readonly record struct`):**
    * Defined by `Min` (`Point2D`) and `Max` (`Point2D`), with convenience constructors for `(x, y, width, height)` and `(center, size)`.
    * Operations: `Width`, `Height`, `Center`, `Size`, `Union`, `Intersect` (overlap region), `Expand`, `Contains(in Rectangle2D)`, `Overlaps(in Rectangle2D)`.
* **`OrientedRectangle2D` (OBB, `readonly record struct`):**
    * Defined by `Center` (`Point2D`), `HalfExtents` (`Vector2D`), and unit axis `AxisX` (`Vector2D`); `AxisY` and `Rotation` (radians) are computed. Built from an angle with `FromAngle(center, halfExtents, radians)`. See `ARCHITECTURE.md` §5.6.
    * Operations: `GetCorners` (writes into a caller-provided `Span<Point2D>` of length 4 to avoid heap allocation), `Contains(Point2D)`.
* **`Circle2D` (`readonly record struct`):**
    * Defined by `Center` (`Point2D`) and `Radius` (`float`).
    * Operations: `Diameter`, `Circumference`, `Area`, `Contains(Point2D)`, `Overlaps(Circle2D)`, `PointAtAngle(float radians)`.
* **`Ellipse2D` (`readonly record struct`):**
    * Defined by `Center` (`Point2D`), `RadiusX` (`float`), `RadiusY` (`float`), and unit axis `AxisX` (`Vector2D`); `AxisY` and `Rotation` (radians) are computed. Built from an angle with `FromAngle(center, radiusX, radiusY, radians)`. See `ARCHITECTURE.md` §5.6.
    * Operations: `Area`, `ApproximatePerimeter` (Ramanujan approximation), `Contains(Point2D)`, `PointAtAngle(float radians)`.
* **`Triangle2D` (`readonly record struct`):**
    * Defined by vertices `A`, `B`, `C` (`Point2D`).
    * Properties & Operations: `Area` (signed and unsigned), `WindingOrder` (CW/CCW/Collinear), `Centroid`, `Incenter`, `Circumcircle` (returns `Circle2D`), `BarycentricCoordinates(Point2D)`, `Contains(Point2D)`.
* **`Capsule2D` (`readonly record struct`):**
    * Defined by `PointA`, `PointB` (`Point2D`), and `Radius` (`float`). Essential for 2D character controllers and swept-circle simulations.
* **`PolygonView2D` (`readonly ref struct`):**
    * Operates over `ReadOnlySpan<Point2D>` for zero-allocation queries on arbitrary vertex buffers.
    * Operations: `SignedArea`, `IsConvex`, `Centroid`, `Contains(Point2D)` (winding number / ray-casting), `Bounds`.

---

### 5. Functional Requirements: Computational Geometry & Simulation Engine

#### 5.1 Collision & Intersection Queries (`Intersection2D`)
Single-shape operations (area, bounds, point containment, closest point, transforms) are instance members of each shape. All queries involving two shapes are static members of `Intersection2D`, with each pair implemented once and exposed in both argument orders. See `ARCHITECTURE.md` §5.4.

Provide static, allocation-free boolean overlap tests (`Intersects`) and detailed contact solvers (`TryIntersect` outputting a `readonly record struct` `IntersectionResult2D` or `Manifold2D` containing contact points, surface normal, and penetration depth):
* **Raycasting:** `Ray2D` against `LineSegment2D`, `Circle2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `Ellipse2D`, and `PolygonView2D` (returning hit distance `t`, hit `Point2D`, and surface `Normal`).
* **Primitive vs. Primitive Overlap & Contact Manifolds:**
    * `Circle2D` vs. `Circle2D`, `Rectangle2D`, `OrientedRectangle2D`, `Triangle2D`, `LineSegment2D`, `Capsule2D`.
    * `Rectangle2D` vs. `Rectangle2D`, `Triangle2D`, `LineSegment2D`.
    * `OrientedRectangle2D` vs. `OrientedRectangle2D` (Separating Axis Theorem - SAT).
    * `Triangle2D` vs. `Triangle2D` (SAT).
    * `LineSegment2D` vs. `LineSegment2D` (exact intersection point and collinear overlap handling).

#### 5.2 Swept Collision (Continuous Collision Detection - CCD)
* Linear sweep tests for moving `Circle2D` and `Rectangle2D` along a velocity `Vector2D` over `dt` against static primitives to prevent tunneling in high-speed simulations.

#### 5.3 Drawing & Tessellation Utilities (`Tessellation2D`)
To support rendering pipelines without allocating intermediate arrays, provide `Span<Point2D>` writer methods:
* **Curve & Shape Discretization:** Sample `Circle2D`, `Ellipse2D`, `Capsule2D`, and `Arc2D` into line segments or triangle fans written directly into a caller-supplied `Span<Point2D>` based on angular step or maximum chord error tolerance.
* **Triangulation:** Ear-clipping triangulation for simple polygons into a caller-provided `Span<int>` index buffer.
* **Convex Hull:** Monotone Chain (`O(n log n)`) convex hull generation writing vertices into an output `Span<Point2D>`.

#### 5.4 Spatial Queries (Allocation-Free)
* **Bounding Volume Generation:** Compute tight bounding `Rectangle2D` or minimum bounding `Circle2D` (Welzl's algorithm) from a `ReadOnlySpan<Point2D>`.
* **Closest Feature Solvers:** Closest points between any two line segments, point-to-polygon edge, and circle-to-triangle.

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