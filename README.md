# Euclid2D

**Euclid2D** is a high-performance, zero-allocation, thread-safe 2D computational geometry and mathematics library written in pure C# 14.0 on .NET 10. It is designed for 2D rendering pipelines (including SkiaSharp), physics simulations, collision detection, and game engines such as Unity 7 (CoreCLR).

## Key Characteristics
- **C# 14.0 on .NET 10 (`net10.0`, `<LangVersion>14.0</LangVersion>`)**: Immutable, validated `readonly record struct` value types (nominal, constructor-validated, custom hashing and formatting), file-scoped namespaces, collection expressions, and modern pattern matching.
- **Zero External Dependencies in Core**: `Euclid2D.Core` targets `net10.0` and relies solely on standard .NET Base Class Library (BCL) APIs.
- **Immutability & Thread Safety**: Immutable value types with no shared mutable static state, safe for concurrent simulation loops and multi-threaded job systems (such as Unity C# Job System).
- **Zero Heap Allocations in Hot Paths**: Uses `[StructLayout(LayoutKind.Sequential)]`, `in` parameters for non-trivial structs, `[MethodImpl(MethodImplOptions.AggressiveInlining)]`, and `Span<T>` / `ReadOnlySpan<T>` buffers.
- **Optional SkiaSharp Companion**: `Euclid2D.SkiaSharp` provides conversions and `SKCanvas` / `SKPath` helpers while keeping `Euclid2D.Core` dependency-free.

## Solution Structure
- `src/Euclid2D.Core`: Core 2D math (`Math2D` scalar, interpolation, and angle helpers; `Easing` rate functions for animation), primitives (`Point2D`, `Vector2D`, `Matrix2D` column-vector affine transforms, `Line2D`, `Ray2D`, `LineSegment2D`), shapes implementing `IShape2D` (`Rectangle2D`, `OrientedRectangle2D`, `Circle2D`, `Ellipse2D`, `Triangle2D`, `Capsule2D`, and the span-backed `PolygonView2D`), curves and paths implementing `ICurve2D` (`Arc2D`, `QuadraticBezier2D`, `CubicBezier2D`, and the span-backed `PathView2D`) with arc-length parameterization for Manim-style animation, `Intersection2D` queries (overlap tests, contact manifolds, raycasts, swept collision for moving circles and rectangles, segment intersection, closest points) with minimum enclosing circles, and `Tessellation2D` routines (error-driven sampling of shapes, curves, and paths; triangle fans; ear-clipping triangulation; convex hulls), all writing into caller-provided spans. See `docs/ARCHITECTURE.md` §6 for the roadmap.
- `src/Euclid2D.SkiaSharp`: Optional SkiaSharp adapter: conversions (`SKPoint`, zero-copy point spans, `SKRect`, `SKMatrix`), `SkiaViewport` (zoom/pan, world ↔ screen, visible bounds and culling), `SkiaWorldScope` (y-up canvas transform), `SkiaDraw` helpers with pixel-sized strokes (segments, lines, rays, markers, arrows, upright text, every Core shape, arcs, polylines, world-space paths), and `SkiaPaths` for building `SKPath`s from Core shapes, Bézier curves, paths, and tessellation output.
- `samples/Euclid2D.Samples.Desktop`: Renders a demo scene to PNG and SVG files (no window).
- `tests/Euclid2D.Core.Tests`: Unit, degenerate-case, interop, and heap-allocation tests.
- `benchmarks/Euclid2D.Benchmarks`: BenchmarkDotNet performance and allocation benchmarks.
- `docs/`: Specifications, architecture notes, coordinate/winding conventions, and integration guides.

## Building, Testing & Benchmarking
```bash
dotnet build Euclid2D.sln
dotnet test Euclid2D.sln
dotnet run --project samples/Euclid2D.Samples.Desktop -- ./output   # writes euclid2d-demo.png and .svg
dotnet run -c Release --project benchmarks/Euclid2D.Benchmarks/Euclid2D.Benchmarks.csproj
```

## Unity compatibility
Euclid2D targets the .NET 10 / C# 14 scripting runtime that Unity 7 adopts with CoreCLR. Early Unity 7 alphas and Unity 6.x still use the .NET Standard 2.1 API and C# 9, and cannot load `net10.0` assemblies. See [docs/UNITY7-AND-SKIASHARP-INTEGRATION.md](docs/UNITY7-AND-SKIASHARP-INTEGRATION.md).
