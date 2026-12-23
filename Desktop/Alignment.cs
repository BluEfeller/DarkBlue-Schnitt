using System;
using System.Collections.Generic;

namespace DarkBlue;

public readonly record struct Box(double X, double Y, double W, double H);

public static class Alignment
{
    private static double[] Anchors(double origin, double size) => [origin, origin + size / 2, origin + size];

    public static (Box box, double? guideX, double? guideY) Snap(
        Box proposed, IEnumerable<Box> targets, double threshold)
    {
        double[] horizontal = Anchors(proposed.X, proposed.W);
        double[] vertical = Anchors(proposed.Y, proposed.H);
        double dx = 0, dy = 0;
        double? guideX = null, guideY = null;
        foreach (Box target in targets)
        {
            foreach (double x in Anchors(target.X, target.W))
                Match(horizontal, x, threshold, ref dx, ref guideX);
            foreach (double y in Anchors(target.Y, target.H))
                Match(vertical, y, threshold, ref dy, ref guideY);
        }
        return (proposed with { X = proposed.X + dx, Y = proposed.Y + dy }, guideX, guideY);
    }

    private static void Match(double[] anchors, double target, double threshold, ref double delta, ref double? guide)
    {
        foreach (double anchor in anchors)
        {
            double change = target - anchor;
            if (Math.Abs(change) <= threshold && (!guide.HasValue || Math.Abs(change) < Math.Abs(delta)))
            {
                delta = change;
                guide = target;
            }
        }
    }

    public static (Box box, double? guideX, double? guideY) Resize(
        Box initial, int corner, double x, double y, IEnumerable<Box> targets,
        double threshold, double minFactor, double maxFactor)
    {
        if (corner is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(corner));
        if (initial.W <= 0 || initial.H <= 0) return (initial, null, null);
        bool fromLeft = corner is 0 or 3;
        bool fromTop = corner is 0 or 1;
        double fixedX = fromLeft ? initial.X + initial.W : initial.X;
        double fixedY = fromTop ? initial.Y + initial.H : initial.Y;
        double dx = fromLeft ? -initial.W : initial.W;
        double dy = fromTop ? -initial.H : initial.H;
        double factor = Math.Clamp(((x - fixedX) * dx + (y - fixedY) * dy) /
            (dx * dx + dy * dy), minFactor, maxFactor);

        double chosen = factor;
        double best = double.PositiveInfinity;
        double? guideX = null, guideY = null;
        foreach (Box target in targets)
        {
            foreach (double guide in Anchors(target.X, target.W))
                Consider(guide, fixedX, dx, true);
            foreach (double guide in Anchors(target.Y, target.H))
                Consider(guide, fixedY, dy, false);
        }

        double width = initial.W * chosen, height = initial.H * chosen;
        return (new Box(fromLeft ? fixedX - width : fixedX, fromTop ? fixedY - height : fixedY,
            width, height), guideX, guideY);

        void Consider(double guide, double fixedCoordinate, double span, bool horizontal)
        {
            double candidate = (guide - fixedCoordinate) / span;
            double distance = Math.Abs(guide - (fixedCoordinate + factor * span));
            if (distance > threshold || candidate < minFactor || candidate > maxFactor) return;
            bool sameFactor = Math.Abs(candidate - chosen) * Math.Max(initial.W, initial.H) <= 1e-8;
            if (!sameFactor)
            {
                if (distance >= best) return;
                chosen = candidate;
                guideX = guideY = null;
            }
            best = Math.Min(best, distance);
            if (horizontal) guideX = guide;
            else guideY = guide;
        }
    }
}
