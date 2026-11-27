using Euclid2D.Core;
using Euclid2D.Samples.Desktop.Animations;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Demos;

/// <summary>
/// A Fourier epicycle chain: rotating arms, each turning at a whole-number frequency, add up to a
/// closed curve. The tip leaves a fading trail and carries its velocity (tangent), normal, and
/// osculating circle; the camera zooms in to follow the tip, then pulls back.
/// </summary>
internal sealed class EpicyclesDemo : AnimatedScene
{
    // (frequency, radius, phase): z(s) = Σ r · e^{i (k·s + φ)}, s in [0, 2π) over one loop.
    private static readonly (int K, float R, float Phase)[] Arms =
    [
        (1, 2.4f, 0f), (-2, 1.0f, 0.5f), (3, 0.55f, 1.2f), (-4, 0.3f, 2.0f), (6, 0.18f, 0.3f),
    ];

    private const int TrailSamples = 160;
    private const float TrailFraction = 0.4f;

    private static readonly Rectangle2D Overview = new(new Point2D(-5.5f, -4.4f), new Point2D(5.5f, 4.4f));
    private static readonly Clip ZoomIn = new(3f, 1.2f);
    private static readonly Clip ZoomOut = new(5.6f, 1.2f);

    private readonly Point2D[] _curve = new Point2D[360];
    private readonly Point2D[] _trail = new Point2D[TrailSamples];

    public EpicyclesDemo()
    {
        for (int i = 0; i < _curve.Length; i++)
        {
            _curve[i] = Position(Math2D.Tau * i / _curve.Length);
        }
    }

    public override string Id => "epicycles";
    public override string Title => "Fourier epicycles: tangent, normal and osculating circle";
    public override string Caption => "Five rotating arms trace a closed curve. Green: velocity direction. Purple: normal toward the center of curvature. Orange: osculating circle.";
    public override float Duration => 8f;

    private float Phase(float t) => Math2D.Tau * t / Duration;

    public override Rectangle2D CameraBounds(float t)
    {
        float zoom = ZoomIn.Progress(t) - ZoomOut.Progress(t);
        Point2D tip = Position(Phase(t));
        Rectangle2D close = Rectangle2D.FromCenterAndSize(tip, new Vector2D(5.2f, 3.6f));
        return Interpolate.Rectangle(Overview, close, zoom);
    }

    public override void Draw(SampleContext ctx, float t)
    {
        float s = Phase(t);

        // The whole curve, faintly, then the arms as a chain of circles and vectors.
        ctx.Polyline(_curve, closed: true, Palette.Muted.WithAlpha(90), 1.2f);
        Point2D center = Point2D.Origin;
        foreach ((int k, float r, float phase) in Arms)
        {
            Euclid2D.SkiaSharp.SkiaPaths.AddCircle(ctx.BeginPath(), new Circle2D(center, r));
            ctx.DrawBuiltPath(null, Palette.Muted.WithAlpha(110), 1f);
            Vector2D arm = Vector2D.FromAngle(k * s + phase) * r;
            ctx.Vector(center, arm, Palette.Axis, width: 1.5f);
            center += arm;
        }

        // Fading trail over the last part of the loop.
        for (int i = 0; i < TrailSamples; i++)
        {
            _trail[i] = Position(s - Math2D.Tau * TrailFraction * (TrailSamples - 1 - i) / (TrailSamples - 1));
        }

        for (int i = 1; i < TrailSamples; i++)
        {
            byte alpha = (byte)(20 + 235 * i / (TrailSamples - 1));
            ctx.Segment(_trail[i - 1], _trail[i], Palette.Blue.WithAlpha(alpha), 1f + 3f * i / TrailSamples);
        }

        // The trail's bounding box (Rectangle2D.FromPoints over the span).
        Rectangle2D box = Rectangle2D.FromPoints(_trail);
        Euclid2D.SkiaSharp.SkiaPaths.AddRectangle(ctx.BeginPath(), box);
        ctx.DrawBuiltPath(null, Palette.Teal, 1.2f, dashed: true);

        // Differential geometry at the tip.
        Point2D tip = Position(s);
        Vector2D velocity = Velocity(s);
        Vector2D acceleration = Acceleration(s);
        float speed = velocity.Magnitude;
        if (speed > 1e-3f)
        {
            Vector2D tangent = velocity / speed;
            float curvature = Vector2D.Cross(velocity, acceleration) / (speed * speed * speed);
            Vector2D normal = curvature >= 0f ? tangent.PerpendicularLeft() : tangent.PerpendicularRight();

            if (MathF.Abs(curvature) > 1f / 6f)
            {
                float radius = 1f / MathF.Abs(curvature);
                Point2D osculatingCenter = tip + normal * radius;
                Euclid2D.SkiaSharp.SkiaPaths.AddCircle(ctx.BeginPath(), new Circle2D(osculatingCenter, radius));
                ctx.DrawBuiltPath(null, Palette.Orange, 1.8f, dashed: true);
                ctx.Segment(tip, osculatingCenter, Palette.Orange.WithAlpha(140), 1f);
                ctx.Point(osculatingCenter, Palette.Orange, "R = " + Format.Num(radius), 8f, -14f, radius: 3.5f);
            }

            ctx.Vector(tip, tangent * 1.4f, Palette.Green, "v", width: 2.5f);
            ctx.Vector(tip, normal * 0.9f, Palette.Purple, "N", width: 2.5f, labelOnRight: curvature < 0f);
        }

        ctx.Point(tip, Palette.Red, Format.Pt(tip), 12f, -24f, radius: 5f);
    }

    // ---- The curve and its derivatives with respect to time ----

    private static Point2D Position(float s)
    {
        float x = 0f, y = 0f;
        foreach ((int k, float r, float phase) in Arms)
        {
            (float sin, float cos) = MathF.SinCos(k * s + phase);
            x += r * cos;
            y += r * sin;
        }

        return new Point2D(x, y);
    }

    private Vector2D Velocity(float s)
    {
        float omega = Math2D.Tau / Duration, x = 0f, y = 0f;
        foreach ((int k, float r, float phase) in Arms)
        {
            (float sin, float cos) = MathF.SinCos(k * s + phase);
            x -= r * k * omega * sin;
            y += r * k * omega * cos;
        }

        return new Vector2D(x, y);
    }

    private Vector2D Acceleration(float s)
    {
        float omega = Math2D.Tau / Duration, x = 0f, y = 0f;
        foreach ((int k, float r, float phase) in Arms)
        {
            (float sin, float cos) = MathF.SinCos(k * s + phase);
            float w2 = k * k * omega * omega;
            x -= r * w2 * cos;
            y -= r * w2 * sin;
        }

        return new Vector2D(x, y);
    }
}
