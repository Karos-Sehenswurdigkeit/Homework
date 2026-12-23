using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

/// <summary>Pure geometric predicates. No game rules, no config, no state.</summary>
public static class Geometry
{
    public static float DistanceSquared(Vector2 a, Vector2 b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>Inclusive: touching circles count as overlapping.</summary>
    public static bool IsOverlapping(Orb a, Orb b)
    {
        var radiusSum = a.Radius + b.Radius;
        return DistanceSquared(a.PositionXY, b.PositionXY) <= radiusSum * radiusSum;
    }

    /// <summary>Inclusive: |Position| + Radius >= universeRadius.</summary>
    public static bool IsOutside(Orb orb, float universeRadius)
    {
        var limit = universeRadius - orb.Radius;
        if (limit <= 0f) return true;
        return orb.PositionXY.LengthSquared() >= limit * limit;
    }

    public static bool TryNormalize(Vector2 value, float epsilon, out Vector2 unit)
    {
        var length = value.Length();
        if (!float.IsFinite(length) || length <= epsilon)
        {
            unit = Vector2.Zero;
            return false;
        }
        unit = value / length;
        return true;
    }
}
