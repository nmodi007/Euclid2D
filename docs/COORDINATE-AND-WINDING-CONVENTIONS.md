# Coordinate and Winding Conventions

This document defines the coordinate system, angle, and winding conventions used by **Euclid2D.Core**. Every type and algorithm in Core follows these rules. Rendering adapters (Unity, SkiaSharp) are responsible for converting to their target's conventions; Core never adapts to a renderer.

## Summary

> Core uses a right-handed, **y-up** coordinate system. Angles are in **radians**, measured **counter-clockwise** from the +x axis. **Positive signed area means counter-clockwise winding.** Rendering adapters convert to their target's coordinate system.

## 1. Coordinate system

- **+x** points right.
- **+y** points up.
- The origin has no fixed meaning in Core; it is wherever the caller places it.
- Coordinates are unitless. Core does not know about pixels, meters, or screen size.

This is the standard Cartesian plane used in mathematics and physics, so formulas from textbooks apply without sign changes.

## 2. Angles and rotation

- Angles are expressed in **radians**.
- An angle of 0 points along **+x**.
- **Positive angles rotate counter-clockwise** (from +x toward +y).
- Rotating a vector by +π/2 turns +x into +y.
- The angle of a vector (x, y) is `atan2(y, x)`, in the range (−π, π].
- With the column-vector convention used by `Matrix2D` (`p′ = M · p`), rotation by θ is the matrix `[cos θ, −sin θ; sin θ, cos θ]`. Composed transforms apply right to left: `A * B` applies `B` first.

## 3. Cross product and orientation

For vectors **a** and **b**, the 2D cross product (perp-dot product) is:

    cross(a, b) = a.x * b.y − a.y * b.x

- `cross(a, b) > 0` — **b** is counter-clockwise from **a** (a left turn).
- `cross(a, b) < 0` — **b** is clockwise from **a** (a right turn).
- `cross(a, b) = 0` — **a** and **b** are parallel or anti-parallel (collinear).

For three points P, Q, R, the orientation is the sign of `cross(Q − P, R − P)`, interpreted the same way.

## 4. Perpendiculars and normals

- The **left perpendicular** of (x, y) is (−y, x). This is the vector rotated +π/2 (counter-clockwise).
- The **right perpendicular** of (x, y) is (y, −x).
- For a counter-clockwise polygon, the **outward normal** of each edge is its right perpendicular.

## 5. Winding and signed area

- **Counter-clockwise winding is positive.** The signed area of a counter-clockwise polygon is positive; the signed area of a clockwise polygon is negative.
- The signed area of a polygon with vertices P₀ … Pₙ₋₁ is given by the shoelace formula:

      A = ½ Σ cross(Pᵢ, Pᵢ₊₁)     (indices taken mod n)

- **Canonical orientation:** outer boundaries are stored **counter-clockwise**. Holes, if supported, are stored **clockwise**.
- Unsigned area is the absolute value of the signed area.

## 6. Shapes

These conventions follow directly from y-up and counter-clockwise-positive:

- **Axis-aligned rectangle:** the minimum corner (smallest x and y) is the **bottom-left** corner; the maximum corner is the **top-right**. Its vertices in canonical order are bottom-left → bottom-right → top-right → top-left.
- **Circle:** defined by center and radius. Parametric points run counter-clockwise as the parameter increases: (cx + r·cos θ, cy + r·sin θ).
- **Ellipse:** defined by center, radii, and orientation. Orientation is stored as a unit x-axis (cos θ, sin θ), where the rotation angle θ is measured counter-clockwise from +x. Parametric points run counter-clockwise as the parameter increases.
- **Arcs:** a positive sweep angle runs counter-clockwise; a negative sweep runs clockwise.

## 7. Adapter responsibilities

Core performs no coordinate conversion. Each adapter converts at its own boundary.

### Unity

- Unity's 2D plane (XY, viewed from −z) is y-up with counter-clockwise-positive rotation about +z, matching Core.
- Core values map directly to `Vector2` / the XY components of `Vector3` with **no conversion**.

### SkiaSharp

- SkiaSharp's canvas is **y-down** with the origin at the top-left, so the adapter must flip y.
- The adapter applies a canvas transform (scale y by −1, then translate by the drawing height, plus zoom and pan) through `SkiaWorldScope`; this is Option A in `UNITY7-AND-SKIASHARP-INTEGRATION.md`. (The alternative, mapping each point as `y_screen = height − y`, was considered and not chosen.)
- Flipping y reverses visual orientation: a counter-clockwise path in Core appears counter-clockwise on screen after the flip, which is the intended result.
- **Caveat:** a whole-canvas flip also draws text and bitmaps upside-down. The adapter must handle text and images separately (for example, re-flipping locally before drawing them). See `UNITY7-AND-SKIASHARP-INTEGRATION.md`.

## 8. Numeric precision and tolerance

### Scalar type

- Core uses **`float`** throughout. The library is primarily for animation and Unity, which works in `float`, so values pass between Core and Unity without conversion or precision loss.
- `float` carries about 7 significant digits. Scenes are expected to stay within roughly **±1000 units of the origin**, as Unity also recommends; precision degrades further out.

### Default tolerance

- The default tolerance is **1e-5f**, exposed as a named constant.
- This matches Unity's `Vector2` equality, which treats vectors closer than 1e-5 as equal, so Core and Unity agree on when two points are the same.
- Do **not** use Unity's `Mathf.Epsilon` (≈ 1.4e-45) as a comparison tolerance; it is the smallest positive float and far below float rounding error.
- Operations that compare with a tolerance provide overloads that accept a custom tolerance for callers working at unusual scales.

### Applying the tolerance

A single absolute threshold is only correct for quantities measured in length units. Other quantities scale the tolerance to match their units:

| Test | Rule |
|---|---|
| Point equality, distances | `distance < ε` |
| Squared-distance comparisons | `distanceSquared < ε²` (1e-10) |
| Angles | `|Δangle| < ε` radians |
| Collinearity, parallel vectors | `|cross(a, b)| < ε · |a| · |b|` (tests that the sine of the angle is near zero) |
| Zero area | compare against ε scaled by the shape's size squared |

Here ε is the default tolerance or the caller-supplied override.
