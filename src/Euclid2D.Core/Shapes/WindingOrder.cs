namespace Euclid2D.Core;

/// <summary>
/// The orientation of a triangle or polygon's vertex order, in the y-up Euclid2D coordinate
/// system.
/// </summary>
/// <remarks>
/// The numeric values equal the sign of the signed area, so <c>(int)order</c> can be used as a
/// sign. Counter-clockwise is the positive winding (see
/// <c>docs/COORDINATE-AND-WINDING-CONVENTIONS.md</c> §5).
/// </remarks>
public enum WindingOrder
{
    /// <summary>The vertices run clockwise; the signed area is negative.</summary>
    Clockwise = -1,

    /// <summary>The vertices are collinear (or coincident) within tolerance; the area is (nearly) zero.</summary>
    Collinear = 0,

    /// <summary>The vertices run counter-clockwise; the signed area is positive.</summary>
    CounterClockwise = 1,
}
