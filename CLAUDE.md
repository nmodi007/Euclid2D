# CLAUDE.md — Euclid2D.Core

## Purpose & Scope
`Euclid2D.Core` is a high-performance, zero-allocation, thread-safe 2D computational geometry and math library in pure C#. It targets rendering pipelines (including SkiaSharp), physics simulations, collision detection, and game engines (including Unity 6).

## Non-Negotiable Constraints
1. **C# 9.0 Only (`<LangVersion>9.0</LangVersion>`)**:
    - Do **not** use C# 10+ syntax such as file-scoped namespaces, global `using` directives, `record struct`, or `required` members.
    - Use standard block-scoped `namespace Euclid2D.Core... { ... }`.
    - Prefer C# 9 idioms where helpful: `readonly struct`, target-typed `new()`, and pattern matching (`is`, `and`, `or`, relational patterns).
    - Do **not** use `init`-only setters or records: Unity 6 does not support them. Immutable types are built through constructors.
2. **Zero External Dependencies**:
    - Never add NuGet packages or third-party references to `Euclid2D.Core`.
    - Use only standard .NET BCL namespaces (`System`, `System.Numerics`, `System.Runtime.CompilerServices`, `System.Runtime.InteropServices`).
    - Keep Unity-specific or SkiaSharp-specific code out of `Euclid2D.Core`.
3. **Immutability & Thread Safety**:
    - All math primitives, lines/rays/segments, and shapes must be `readonly struct` (or `readonly ref struct` when wrapping a `ReadOnlySpan<T>`).
    - Never mutate state in place or rely on mutable static fields. All operations must be deterministic and safe for multi-threaded execution (such as Unity C# Job System).
4. **Memory Layout & Zero Heap Allocations**:
    - Decorate value structs with `[StructLayout(LayoutKind.Sequential)]` where appropriate for predictable memory layout and interop.
    - Pass structs of **16 bytes or more** as `in` parameters (`in Matrix2D`, `in Rectangle2D`, `in LineSegment2D`, `in OrientedRectangle2D`, etc.). Pass smaller structs (`Point2D`, `Vector2D`, `Circle2D`) by value; `in` gives no benefit for them and can be slower.
    - Annotate small, hot-path methods, operators, and properties with `[MethodImpl(MethodImplOptions.AggressiveInlining)]`.
    - Avoid heap allocations in hot paths: no `new` class allocations, boxing, LINQ, closures/capturing lambdas, or unbounded array/list allocations.
    - Use `Span<T>` and `ReadOnlySpan<T>` for variable-length outputs (polygon vertices, hull points, triangulation indices, OBB corners).
5. **Documentation & Validation**:
    - Follow `docs/COORDINATE-AND-WINDING-CONVENTIONS.md` (y-up, radians counter-clockwise from +x, counter-clockwise winding positive, `float` scalars, default tolerance 1e-5f) and `docs/UNITY6-AND-SKIASHARP-INTEGRATION.md`.
    - Every public type, property, method, constructor, and parameter must include clear XML doc comments (`/// <summary>`, `<param>`, `<returns>`), explicitly stating angle units, coordinate/handedness assumptions, and winding conventions.
    - Validate invariants (`NaN`/`Infinity` checks via `IsFinite`/`IsValid`, non-negative radii, valid bounds) cleanly and deterministically.

## Working Guidelines for Claude Code
- Before editing existing files, inspect surrounding types and naming conventions in `Euclid2D.Core`.
- Add or update corresponding unit tests in `tests/Euclid2D.Core.Tests` (including degenerate cases and allocation checks) whenever adding or modifying geometry behavior.
- Keep changes focused, modular, and strictly compliant with C# 9.0.
