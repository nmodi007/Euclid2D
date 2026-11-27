# Unity 7 and SkiaSharp Integration

This document describes how **Euclid2D.Core** is consumed by Unity 7 and by SkiaSharp, and what each adapter is responsible for. **SkiaSharp is the primary, actively used adapter** (section 4); the PhysicsLessons site consumes it. **The Unity 7 adapter (section 3) is an optional future design**: nothing is built for it now, and it stays possible because Core never references an engine. The coordinate, angle, winding, and tolerance rules referenced here are defined in [COORDINATE-AND-WINDING-CONVENTIONS.md](COORDINATE-AND-WINDING-CONVENTIONS.md).

## 1. Principles

- **Core is renderer-agnostic.** It holds pure mathematical types and algorithms. It never references `UnityEngine`, `SkiaSharp`, or any other rendering library.
- **Adapters convert at the boundary.** Each adapter maps Core values to its target's types and conventions. Conversion logic lives only in the adapter, never in Core and never scattered through application code.
- **Dependencies point inward.** Adapters depend on Core; Core depends on nothing beyond the .NET 10 base class library.

```
            Euclid2D.Core  (net10.0, no dependencies)
              ▲                         ▲
              │                         │
   Euclid2D.SkiaSharp            Unity adapter
   (net10.0 + SkiaSharp)         (Unity-side, UnityEngine)
```

## 2. Build targets and language version

| Project | Target | Notes |
|---|---|---|
| Euclid2D.Core | `net10.0` | Consumed by Unity 7 and SkiaSharp. |
| Euclid2D.SkiaSharp | `net10.0` | References Core and SkiaSharp 4.157.0 (pinned in `Directory.Packages.props`). |
| Samples, tests, benchmarks | `net10.0` | Never shipped to Unity. |

- **Target framework and language version** are set once in the root `Directory.Build.props`: `net10.0`, `LangVersion` 14.0, implicit usings and nullable reference types enabled, warnings as errors.
- **Why .NET 10 / C# 14:** Unity 7 replaces Mono with CoreCLR, and Unity has announced .NET 10 and C# 14 as its scripting runtime and language level, alongside MSBuild-based builds and the standard .NET debugger. Euclid2D targets that baseline directly instead of the old `netstandard2.1` / C# 9 ceiling.
- **Unity 7 alpha builds may lag.** The transition is staged: the first Unity 7.0 alphas ship the Mono-free CoreCLR editor but still expose the .NET Standard 2.1 API and C# 9, and Unity has not committed to a date for the .NET 10 / C# 14 switch. A `net10.0` assembly cannot be loaded by those builds, nor by Unity 6.x (Mono or the experimental CoreCLR player). Before importing `Euclid2D.Core.dll`, check the editor's scripting runtime and API Compatibility Level; if it is still .NET Standard 2.1, stay on the last `netstandard2.1` release of Euclid2D (commit `31155f9`).
- **C# 14 features are allowed** (file-scoped namespaces, `readonly record struct`, primary constructors where no invariant can be bypassed, collection expressions, the `field` keyword, extended pattern matching). Value types are nominal `readonly record struct`s; see `ARCHITECTURE.md` §3 and §5.
- Core uses `System.MathF` for `float` math, never `UnityEngine.Mathf`.

## 3. Unity 7 adapter

### Packaging (decided for now)

**Current approach: prebuilt DLL.**

- Unity consumes Core as a managed plug-in: the compiled `Euclid2D.Core.dll` is copied into the Unity project under `Assets/Plugins/Euclid2D/`.
- Copy `Euclid2D.Core.xml` alongside it so IntelliSense shows the documentation comments, and `Euclid2D.Core.pdb` for debugging.
- The DLL is re-copied by hand after each change to Core. Unity does not recompile it, which keeps script reloads fast.
- The Unity adapter requires `UnityEngine`, which is not available as a NuGet package, so it lives as scripts in the Unity project (for example, under `Assets/Euclid2D/Adapter/`) rather than in this .NET solution.
- `Euclid2D.SkiaSharp` is **not** imported into Unity.

**Planned: Unity Package Manager (UPM) package.**

- Later, Core and the Unity adapter move into a single versioned UPM package, referenced from a local folder during development and installable from a Git URL once the repository is accessible to other users (for example, course students).
- Triggers for switching: other people need to install the library, or hand-copying the DLL becomes a frequent source of stale builds.

### Coordinates

- Unity's 2D plane (XY, viewed from −z) is y-up with counter-clockwise-positive rotation, matching Core. **No coordinate flip is needed.**
- Core points and vectors map directly to `Vector2`, or to the XY components of `Vector3` with z set by the caller.
- Both Core and Unity use `float`, so conversion is exact.

### Angles

- Core angles are in **radians**. Unity's `Transform` rotations and `Quaternion.Euler` use **degrees**.
- The adapter converts radians to degrees when setting a rotation about z. The direction needs no change: positive is counter-clockwise in both.

### Equality

- Core's default tolerance (1e-5f) matches Unity's `Vector2` equality threshold, so a point that is "the same" in Core is also "the same" in Unity.

### Serialization (decided)

Core types are **not** designed around Unity's serializer. Inspector editing is handled on the Unity side.

- Unity only serializes public (or `[SerializeField]`), non-readonly fields. Making Core types fit that would force mutable public fields and let invalid values (a negative radius, a non-unit "unit" vector) bypass validation. Core types therefore stay free to be immutable, validated value types, with the same design for every consumer.
- **Plain Unity fields first.** Where a component needs an editable shape, it holds Unity-serializable fields (for example, `Vector2 center` and `float radius`) and builds the Core type when it needs one. No extra type is required.
- **Mirror types when reuse warrants it.** When the same editable shape appears in several components, the Unity adapter provides a small `[Serializable]` mirror type with a conversion to and from the Core type.
- **Inspector values use Inspector-friendly units.** Angles are shown in degrees and converted to radians when building Core types. Fields use attributes such as `[Min(0)]`, `[Range]`, and `[Tooltip]` where they help.
- Mirror types are added on demand, only for shapes actually edited in the Inspector.

### Responsibilities

The Unity adapter provides:

- conversions between Core points/vectors and `Vector2` / `Vector3`
- radian ↔ degree conversion for rotations
- Inspector-editable mirror types, added on demand (see Serialization)
- helpers that turn Core shapes into Unity drawing input (for example, sampled outline points for a `LineRenderer`, or vertices for a mesh)

## 4. SkiaSharp adapter

### Coordinates

- SkiaSharp's canvas is **y-down** with the origin at the top-left, so the adapter flips y.
- SkiaSharp uses `float` (`SKPoint`), so conversion is exact apart from the flip.

### Choosing how to flip

There are two ways to flip; the adapter uses one consistently. **Option A is the decided approach** (confirmed after prototyping the upright-text helper; see "Implementation" below).

**Option A — Canvas transform (chosen)**

- Before drawing geometry, the adapter applies a view transform to the canvas: scale y by −1, translate by the drawing height, plus any zoom/pan.
- Core coordinates are then passed to SkiaSharp unchanged.
- Positive sweep angles in SkiaSharp arc calls appear counter-clockwise on screen, matching Core.
- **Text and bitmaps draw upside-down** under this transform. The adapter draws them through a helper that re-flips locally around the anchor point, then restores the canvas.

**Option B — Per-point mapping**

- The adapter maps each point as `y_screen = height − y` and leaves the canvas untransformed.
- Text and bitmaps draw upright with no extra work.
- Every angle passed to SkiaSharp must be **negated**, since a counter-clockwise angle in Core is clockwise in y-down screen space.

Option A was chosen because it keeps all geometry and angle conversion in one transform, which is harder to get wrong than negating angles at every call site. Text handling is isolated in a single helper, and the prototype showed the helper needs only a local save / translate / scale / restore per call.

### Angles

- SkiaSharp arc, rotation, and matrix APIs take **degrees**. The adapter converts from Core's radians.
- Under Option A, the direction needs no change. Under Option B, it is negated.

### Shape mapping

| Core | Immediate drawing (`SkiaDraw`, allocation-free) | Path building (`SkiaPaths`, into an `SKPathBuilder`) |
|---|---|---|
| Point / vector | `SKPoint` (`ToSKPoint`, zero-copy `AsSKPoints` for spans); `DrawPoint`, `DrawVector` | — |
| Line / ray / segment | `DrawLine`, `DrawRay`, `DrawSegment` (clipped to the view) | `AddLineSegment` |
| `Rectangle2D` | `DrawRectangle` (`SKRect` via `ToSKRect`) | `AddRectangle` |
| `OrientedRectangle2D` | `DrawOrientedRectangle` (rotate, then `DrawRect`) | `AddOrientedRectangle` |
| `Circle2D` | `DrawCircle` | `AddCircle` |
| `Ellipse2D` | `DrawEllipse` (rotate, then `DrawOval`) | `AddEllipse` (four cubics mapped through the axes) |
| `Capsule2D` | `DrawCapsule` (rotate, then `DrawRoundRect`) | `AddCapsule` (two half-circle `ArcTo`s) |
| `Arc2D` | `DrawArc` (radians → degrees, same sign) | `AddArc` (one cubic per quarter turn; multi-turn exact) |
| `Triangle2D`, `PolygonView2D`, point spans | `DrawPolyline` (stroke) | `AddTriangle`, `AddPolygon` (fill) |
| `QuadraticBezier2D`, `CubicBezier2D`, `PathView2D` | `DrawPolyline` of `Tessellation2D` samples | `AddQuadraticBezier`, `AddCubicBezier`, `AddPath` (exact) |
| `Tessellation2D` output | `DrawPolyline` (outlines, hulls) | `AddPolygon`, `AddTriangles` (index lists) |
| `Matrix2D` | `ToSKMatrix` / `ToMatrix2D` (column vectors, copied directly) | — |

Paths built with `SkiaPaths` are in world coordinates; draw them with `SkiaDraw.DrawWorldPath`, which keeps strokes in pixels.

### Implementation

All types live in the namespace `Euclid2D.SkiaSharp`.

| Type | Role |
|---|---|
| `SkiaConversions` | Extension methods: `Point2D` / `Vector2D` ↔ `SKPoint`, `Rectangle2D` ↔ `SKRect` (`Min` → `Left`/`Top`, `Max` → `Right`/`Bottom`; unsorted `SKRect`s are ordered), and `Matrix2D` ↔ `SKMatrix` (both column-vector, so elements copy directly; an `SKMatrix` with perspective throws). Components are copied unchanged (no y-flip), because the canvas transform does the flip. |
| `SkiaViewport` | `readonly record struct` (20 bytes, passed `in`): canvas size in pixels, zoom (`PixelsPerUnit`), and pan (`Center`, the world point at the canvas center). Produces `WorldToScreenMatrix` / `ScreenToWorldMatrix`, maps points and vectors both ways (`WorldToScreen`, `ScreenToWorld`), reports the visible world bounds (`VisibleMin` / `VisibleMax`), and clips lines, rays, and segments to the visible area (`TryClipToVisible`). `FromWorldBounds` fits a world rectangle into the canvas. |
| `SkiaWorldScope` | `readonly ref struct` returned by `SkiaWorldScope.Push(canvas, viewport)`. Saves the canvas, concatenates the world transform onto whatever matrix is already there (such as a device-pixel-ratio scale), and restores to the saved count on `Dispose`. Used with `using`; allocates nothing. |
| `SkiaDraw` | Static draw helpers, called inside a `SkiaWorldScope`: `DrawSegment`, `DrawLine` and `DrawRay` (clipped to the visible area), `DrawPoint` (circular marker), `DrawVector` (arrow), `DrawTextUpright` (string and `SKTextBlob` overloads); the Core shapes `DrawRectangle`, `DrawOrientedRectangle`, `DrawCircle`, `DrawEllipse`, `DrawCapsule`, `DrawArc`; `DrawPolyline` for point spans (such as `Tessellation2D` output); and `DrawWorldPath` for world-space `SKPath`s. |
| `SkiaPaths` | Appends Core shapes, curves, `PathView2D` paths, polygons, and `Tessellation2D` triangle lists to a caller-owned `SKPathBuilder` in world coordinates, for fills, clip paths, and hit testing. |

**Pixel sizes.** Stroke widths, marker radii, arrowhead sizes, font sizes, and text offsets are in screen pixels and do not change with zoom. Each helper saves the canvas, translates to a world anchor point, and scales by `1 / PixelsPerUnit`, so it draws in a local y-up frame where one unit is one pixel; the caller's `SKPaint.StrokeWidth` (and dash intervals) are therefore pixels, and the paint is never modified. Anchoring at a world point also keeps the drawing coordinates small. `StrokeWidth = 0` is a one-pixel hairline. Shaft lengths and positions still scale with zoom.

**Upright text.** `DrawTextUpright` uses the same local pixel frame with y flipped back (scale `1 / PixelsPerUnit`, `−1 / PixelsPerUnit`), which is SkiaSharp's native y-down text space, then draws with `SKCanvas.DrawText(…, SKTextAlign, SKFont, SKPaint)` and restores. SkiaSharp 4 removed the text members of `SKPaint`, so size and typeface come from `SKFont`; a parameterless `SKFont` has an empty typeface and draws nothing, so callers assign one (for example `SKTypeface.Default`). The baseline origin sits at the anchor; offsets are pixels with +y **up**, matching world y. The string overload allocates a temporary text blob inside SkiaSharp; the `SKTextBlob` overload allocates nothing. Bitmaps and images can reuse the same re-flip when needed.

**Arrowheads.** In SkiaSharp 4, `SKPath` is immutable underneath and its `MoveTo` / `LineTo` / `Close` are obsolete, so rebuilding an arrowhead path every frame would be both deprecated and wasteful. Instead, `SkiaDraw.CreateUnitArrowHeadPath()` builds a unit arrowhead once (tip at the origin pointing +x, base at x = −1, width from y = −0.5 to 0.5), the caller keeps it, and `DrawVector` places it with translate / rotate / scale. Custom arrowheads drawn in the same unit frame can be passed instead. The shaft stops at the arrowhead's base.

**Allocation.** Helpers take caller-owned `SKPaint`, `SKPath`, `SKPathBuilder`, `SKFont`, and `SKTextBlob` objects, never modify paints, and allocate nothing per call (except the string text overload noted above). Shapes Skia can draw natively (rectangles, round shapes, arcs, polylines) go straight to the canvas in a pixel-unit local frame. Everything else goes through `SkiaPaths` into a builder; producing the `SKPath` (`Detach`/`Snapshot`) creates one path object, so build static geometry once and redraw it every frame with `DrawWorldPath`, which transforms into a caller-owned scratch path and allocates nothing. Tests check all of this with `GC.GetAllocatedBytesForCurrentThread()`.

**Paths in SkiaSharp 4.** `SKPath`'s mutating methods (`MoveTo`, `LineTo`, `AddPoly`, `Rewind`, …) are obsolete, and `DrawPoints`/`DrawVertices` take only exact-size arrays. The adapter therefore builds through `SKPathBuilder` and strokes point spans as individual lines (`DrawPolyline`; use round caps for smooth corners on wide strokes).

**Winding.** `SkiaPaths` adds closed outlines counter-clockwise in the y-up world (positive signed area), which SkiaSharp calls `SKPathDirection.Clockwise` because its names assume a y-down canvas. Polygons keep their given order; triangles are made counter-clockwise.

**Clipping.** `DrawLine` and `DrawRay` clip to the visible area expanded by the stroke width plus 2 px (Liang–Barsky against a closed rectangle), so infinite geometry becomes a finite stroke and off-screen geometry costs nothing. `DrawSegment` clips the same way.

**Visible bounds and culling.** `SkiaViewport.VisibleBounds` returns the visible world `Rectangle2D` (also available as `VisibleMin` / `VisibleMax`), `IsVisible(in Rectangle2D, marginPixels)` tests a shape's bounds against it, and `FromWorldBounds` accepts a `Rectangle2D`. Every shape helper culls with its shape's `Bounds` plus the stroke width, so off-screen shapes cost no native calls.

**Native assets.** The `SkiaSharp` package ships Windows and macOS natives only. Executables that run on Linux (tests, samples) also reference `SkiaSharp.NativeAssets.Linux`; the `Euclid2D.SkiaSharp` library does not, so applications choose their own native package.

### Responsibilities

The SkiaSharp adapter provides:

- the view transform (Option A) and the upright-text helper (bitmaps can reuse the same re-flip when needed)
- conversions from Core types to `SKPoint`, `SKRect`, and `SKPath`
- radian → degree conversion for arcs and rotations

Styling (color, stroke width, fill) belongs to the adapter and application, never to Core.

## 5. Open items

- None. *(Resolved: the SkiaSharp flip uses Option A, the canvas transform. The upright-text helper was prototyped as `SkiaDraw.DrawTextUpright` and needs only a local re-flip per call; see section 4.)*
