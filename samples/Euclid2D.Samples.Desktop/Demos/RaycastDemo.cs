using Euclid2D.Core;
using Euclid2D.Samples.Desktop.Animations;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Demos;

/// <summary>
/// A sweeping laser bounces around a room of obstacles: every leg is an exact
/// <see cref="Intersection2D"/> raycast, reflected about the hit normal. A particle orbits through
/// the obstacles, showing live contact manifolds and a swept time-of-impact preview.
/// </summary>
internal sealed class RaycastDemo : AnimatedScene
{
    private const int MaxBounces = 6;

    private static readonly Rectangle2D Room = new(new Point2D(-8f, -4.5f), new Point2D(8f, 4.5f));
    private static readonly Point2D Source = new(-7.3f, -0.3f);
    private static readonly Circle2D Disk = new(new Point2D(-2.5f, 2f), 1f);
    private static readonly Capsule2D Pill = new(new Point2D(2f, 3f), new Point2D(4.6f, 2.3f), 0.5f);
    private static readonly Triangle2D Wedge = new(new Point2D(-3.4f, -3.6f), new Point2D(-0.4f, -3.8f), new Point2D(-1.7f, -1.5f));
    private static readonly Point2D[] LShape =
        [new(4.5f, -4f), new(7.2f, -4f), new(7.2f, -3.2f), new(5.4f, -3.2f), new(5.4f, -1.4f), new(4.5f, -1.4f)];

    private readonly LineSegment2D[] _walls =
    [
        new(Room.Min, new Point2D(Room.Max.X, Room.Min.Y)),
        new(new Point2D(Room.Max.X, Room.Min.Y), Room.Max),
        new(Room.Max, new Point2D(Room.Min.X, Room.Max.Y)),
        new(new Point2D(Room.Min.X, Room.Max.Y), Room.Min),
    ];

    public override string Id => "raycast";
    public override string Title => "Raycasts, reflections and contact manifolds";
    public override string Caption => "Each beam leg is an exact raycast; normals (gray) reflect it. The green particle shows contact manifolds (red) and a swept time-of-impact ghost.";
    public override float Duration => 8f;

    public override Rectangle2D CameraBounds(float t) => Room.Expand(0.4f);

    private static OrientedRectangle2D Bar(float t) =>
        OrientedRectangle2D.FromAngle(new Point2D(1.5f, -0.4f), new Vector2D(1.2f, 0.35f), 0.4f + 0.35f * t);

    private Point2D Particle(float t)
    {
        float w = Math2D.Tau * t / Duration;
        return new Point2D(0.6f + 4.6f * MathF.Cos(w), 0.4f + 2.4f * MathF.Sin(2f * w));
    }

    public override void Draw(SampleContext ctx, float t)
    {
        OrientedRectangle2D bar = Bar(t);

        // Room and obstacles.
        ctx.Polyline([_walls[0].Start, _walls[1].Start, _walls[2].Start, _walls[3].Start], closed: true, Palette.Ink, 3f);
        ctx.Shape(Disk, Palette.Blue);
        ctx.Shape(Pill, Palette.Purple);
        ctx.Shape(bar, Palette.Orange);
        Euclid2D.SkiaSharp.SkiaPaths.AddTriangle(ctx.BeginPath(), Wedge);
        ctx.DrawBuiltPath(Palette.Teal, Palette.Teal);
        Euclid2D.SkiaSharp.SkiaPaths.AddPolygon(ctx.BeginPath(), LShape, close: true);
        ctx.DrawBuiltPath(Palette.Muted, Palette.Muted);

        // The sweeping laser and two faint siblings.
        float angle = Math2D.Lerp(-0.62f, 0.62f, Eases.ThereAndBack(t / Duration));
        CastBeam(ctx, bar, angle, Palette.Red, 255, drawNormals: true);
        CastBeam(ctx, bar, angle + 0.14f, Palette.Red, 70, drawNormals: false);
        CastBeam(ctx, bar, angle - 0.14f, Palette.Red, 70, drawNormals: false);
        ctx.Point(Source, Palette.Red, "source", 0f, 12f, radius: 6f);

        DrawParticle(ctx, bar, t);
    }

    private void CastBeam(SampleContext ctx, in OrientedRectangle2D bar, float angle, SKColor color, byte alpha, bool drawNormals)
    {
        Point2D origin = Source;
        Vector2D direction = Vector2D.FromAngle(angle);

        for (int bounce = 0; bounce < MaxBounces; bounce++)
        {
            var ray = new Ray2D(origin, direction);
            if (!Nearest(ray, bar, out RaycastHit2D hit))
            {
                break;
            }

            byte legAlpha = (byte)(alpha * (MaxBounces - bounce) / MaxBounces);
            ctx.Segment(origin, hit.Point, color.WithAlpha(legAlpha), bounce == 0 ? 3f : 2f);
            if (drawNormals)
            {
                ctx.Vector(hit.Point, hit.Normal * 0.7f, Palette.Axis, width: 1.5f);
                ctx.Point(hit.Point, color, radius: 4f);
            }

            // Reflect about the unit surface normal and step off the surface.
            direction = direction.Reflect(hit.Normal).Normalize();
            origin = hit.Point + direction * 1e-3f;
        }
    }

    // The nearest hit among the obstacles and the room walls.
    private bool Nearest(in Ray2D ray, in OrientedRectangle2D bar, out RaycastHit2D best)
    {
        best = default;
        bool found = false;
        Consider(Intersection2D.Raycast(ray, Disk, out RaycastHit2D h), h, ref best, ref found);
        Consider(Intersection2D.Raycast(ray, bar, out h), h, ref best, ref found);
        Consider(Intersection2D.Raycast(ray, Wedge, out h), h, ref best, ref found);
        Consider(Intersection2D.Raycast(ray, new PolygonView2D(LShape), out h), h, ref best, ref found);
        Consider(RaycastCapsule(ray, Pill, out h), h, ref best, ref found);
        foreach (LineSegment2D wall in _walls)
        {
            Consider(Intersection2D.Raycast(ray, wall, out h), h, ref best, ref found);
        }

        return found;
    }

    private static void Consider(bool hit, in RaycastHit2D candidate, ref RaycastHit2D best, ref bool found)
    {
        if (hit && candidate.Distance > 1e-4f && (!found || candidate.Distance < best.Distance))
        {
            best = candidate;
            found = true;
        }
    }

    // Core has no ray–capsule overload, so cast against its two end circles and its two sides.
    private static bool RaycastCapsule(in Ray2D ray, in Capsule2D capsule, out RaycastHit2D best)
    {
        best = default;
        bool found = false;
        Consider(Intersection2D.Raycast(ray, new Circle2D(capsule.PointA, capsule.Radius), out RaycastHit2D h), h, ref best, ref found);
        Consider(Intersection2D.Raycast(ray, new Circle2D(capsule.PointB, capsule.Radius), out h), h, ref best, ref found);
        Vector2D side = capsule.Segment.Normal * capsule.Radius;
        Consider(Intersection2D.Raycast(ray, new LineSegment2D(capsule.PointA + side, capsule.PointB + side), out h), h, ref best, ref found);
        Consider(Intersection2D.Raycast(ray, new LineSegment2D(capsule.PointA - side, capsule.PointB - side), out h), h, ref best, ref found);
        return found;
    }

    private void DrawParticle(SampleContext ctx, in OrientedRectangle2D bar, float t)
    {
        var particle = new Circle2D(Particle(t), 0.45f);
        Vector2D step = Particle(t + 0.6f) - particle.Center;

        // Swept time of impact over the next 0.6 s.
        float earliest = 2f;
        Track(Intersection2D.Sweep(particle, step, Disk, out SweepHit2D s), s, ref earliest);
        Track(Intersection2D.Sweep(particle, step, Pill, out s), s, ref earliest);
        Track(Intersection2D.Sweep(particle, step, bar, out s), s, ref earliest);
        Track(Intersection2D.Sweep(particle, step, Wedge, out s), s, ref earliest);
        Track(Intersection2D.Sweep(particle, step, new PolygonView2D(LShape), out s), s, ref earliest);
        if (earliest > 0f && earliest <= 1f)
        {
            Euclid2D.SkiaSharp.SkiaPaths.AddCircle(ctx.BeginPath(), particle.Translate(step * earliest));
            ctx.DrawBuiltPath(null, Palette.Green, 1.5f, dashed: true);
            ctx.Label("TOI " + Format.Num(0.6f * earliest) + " s", particle.Center + step * earliest, Palette.Green, 10f, 10f, small: true);
        }

        ctx.Shape(particle, Palette.Green, 2.5f);

        // Contact manifolds against the obstacles it overlaps.
        ShowManifold(ctx, Intersection2D.TryIntersect(particle, Disk, out Manifold2D m), m);
        ShowManifold(ctx, Intersection2D.TryIntersect(particle, Pill, out m), m);
        ShowManifold(ctx, Intersection2D.TryIntersect(particle, bar, out m), m);
        ShowManifold(ctx, Intersection2D.TryIntersect(particle, Wedge, out m), m);
    }

    private static void Track(bool hit, in SweepHit2D candidate, ref float earliest)
    {
        if (hit && candidate.Time < earliest)
        {
            earliest = candidate.Time;
        }
    }

    private static void ShowManifold(SampleContext ctx, bool hit, in Manifold2D m)
    {
        if (!hit)
        {
            return;
        }

        for (int i = 0; i < m.ContactCount; i++)
        {
            ctx.Point(m.GetContact(i), Palette.Red, radius: 5f);
        }

        ctx.Vector(m.Contact1, m.Normal * 1.1f, Palette.Red, "depth " + Format.Num(m.Depth), width: 2.5f);
    }
}
