namespace Euclid2D.Core;

/// <summary>How two line segments intersect (see <see cref="SegmentIntersection2D"/>).</summary>
public enum SegmentIntersectionKind
{
    /// <summary>The segments do not share any point.</summary>
    None = 0,

    /// <summary>The segments share exactly one point (crossing, touching at an end, or meeting collinearly end to end).</summary>
    Point = 1,

    /// <summary>The segments are collinear and share a sub-segment of positive length.</summary>
    Overlap = 2,
}
