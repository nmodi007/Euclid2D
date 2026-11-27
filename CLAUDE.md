# CLAUDE.md — Euclid2D.Core

## Purpose & Scope
`Euclid2D.Core` is a high-performance, zero-allocation, thread-safe 2D computational geometry and math library in pure C#. Its primary consumer is SkiaSharp rendering (through `Euclid2D.SkiaSharp`), used by the PhysicsLessons site (git submodule at `external/Euclid2D`). It also serves physics simulations and collision detection. A game engine host (Unity 7) is an optional future consumer: the engine-free rules below keep it possible, but nothing is built for it now.

## Non-Negotiable Constraints
1. **C# 14.0 on .NET 10 (`<LangVersion>14.0</LangVersion>`, `<TargetFramework>net10.0</TargetFramework>`)**:
    - Both are set once in the root `Directory.Build.props`, together with `ImplicitUsings`, `Nullable`, and `TreatWarningsAsErrors`. Do not override them per project.
    - Prefer modern idioms where they help: file-scoped namespaces (`namespace Euclid2D.Core;`), `readonly record struct`, collection expressions (`[...]`), the `field` keyword in properties, target-typed `new()`, and pattern matching (`is`, `and`, `or`, relational and list patterns).
    - Value types are **nominal** `readonly record struct`s (no positional parameter list). A positional record would expose an unvalidated public constructor and would force every other constructor (including the private unchecked one behind `CreateUnchecked`) to chain to it.
    - Use primary constructors only where no invariant can be bypassed (for example, internal helper types with no validation). Never add `init` or `set` accessors to validated types: `with { X = float.NaN }` must not compile.
    - Records generate `==`, `!=`, and `Equals(object)`. Do not declare them (CS0111). Do declare a public `bool Equals(T other)` (the generated members delegate to it), an `override GetHashCode()` that passes every `float` through `Math2D.NormalizeForHash`, and an `override ToString()` in the type's invariant-culture format (`(x, y)` for points, `<x, y>` for vectors). The generated `==` follows `Equals`: NaN equals NaN and -0 equals +0.
2. **Zero External Dependencies**:
    - Never add NuGet packages or third-party references to `Euclid2D.Core`.
    - Use only standard .NET BCL namespaces (`System`, `System.Numerics`, `System.Runtime.CompilerServices`, `System.Runtime.InteropServices`).
    - Keep Unity-specific or SkiaSharp-specific code out of `Euclid2D.Core`.
3. **Immutability & Thread Safety**:
    - All math primitives, lines/rays/segments, and shapes must be `readonly record struct` (or `readonly ref struct` when wrapping a `ReadOnlySpan<T>`, such as `PolygonView2D`, since a ref struct cannot be a record).
    - Never mutate state in place or rely on mutable static fields. All operations must be deterministic and safe for multi-threaded execution (such as Unity C# Job System).
4. **Memory Layout & Zero Heap Allocations**:
    - Decorate value structs with `[StructLayout(LayoutKind.Sequential)]` where appropriate for predictable memory layout and interop.
    - Pass structs of **16 bytes or more** as `in` parameters (`in Matrix2D`, `in Rectangle2D`, `in LineSegment2D`, `in OrientedRectangle2D`, etc.). Pass smaller structs (`Point2D`, `Vector2D`, `Circle2D`) by value; `in` gives no benefit for them and can be slower. The one exception is the record-generated `==` / `!=`, which take their operands by value.
    - Annotate small, hot-path methods, operators, and properties with `[MethodImpl(MethodImplOptions.AggressiveInlining)]`.
    - Avoid heap allocations in hot paths: no `new` class allocations, boxing, LINQ (implicit usings import `System.Linq`; do not use it in Core or adapter code), closures/capturing lambdas, or unbounded array/list allocations.
    - Use `Span<T>` and `ReadOnlySpan<T>` for variable-length outputs (polygon vertices, hull points, triangulation indices, OBB corners).
5. **Documentation & Validation**:
    - Follow `docs/COORDINATE-AND-WINDING-CONVENTIONS.md` (y-up, radians counter-clockwise from +x, counter-clockwise winding positive, `float` scalars, default tolerance 1e-5f) and `docs/UNITY7-AND-SKIASHARP-INTEGRATION.md`.
    - Every public type, property, method, constructor, and parameter must include clear XML doc comments (`/// <summary>`, `<param>`, `<returns>`), explicitly stating angle units, coordinate/handedness assumptions, and winding conventions.
    - Validate invariants (`NaN`/`Infinity` checks via `IsFinite`/`IsValid`, non-negative radii, valid bounds) cleanly and deterministically.

## Working Guidelines for Claude Code
- Before editing existing files, inspect surrounding types and naming conventions in `Euclid2D.Core`.
- Add or update corresponding unit tests in `tests/Euclid2D.Core.Tests` (including degenerate cases and allocation checks) whenever adding or modifying geometry behavior.
- Keep changes focused, modular, and compliant with C# 14.0 and net10.0. See `src/Euclid2D.Core/CLAUDE.md` for the Core type-authoring checklist.
