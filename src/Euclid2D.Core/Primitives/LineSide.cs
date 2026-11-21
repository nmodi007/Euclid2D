namespace Euclid2D.Core
{
    /// <summary>
    /// The side of an oriented line on which a point lies, as seen when looking along the line's
    /// direction.
    /// </summary>
    /// <remarks>
    /// Follows the Euclid2D conventions (y-up, counter-clockwise positive): <see cref="Left"/> is
    /// the side the line's left perpendicular (its direction rotated +π/2) points toward.
    /// The underlying values equal the sign of the signed distance, so a <see cref="LineSide"/>
    /// can be cast to <see cref="int"/> and used as a sign.
    /// </remarks>
    public enum LineSide
    {
        /// <summary>The point lies to the right of the line (clockwise from its direction). Value −1.</summary>
        Right = -1,

        /// <summary>The point lies on the line, within the tolerance. Value 0.</summary>
        On = 0,

        /// <summary>The point lies to the left of the line (counter-clockwise from its direction). Value +1.</summary>
        Left = 1,
    }
}
