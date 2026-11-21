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
