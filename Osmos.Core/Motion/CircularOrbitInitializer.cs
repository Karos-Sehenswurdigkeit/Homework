using System;
using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public class CircularOrbitInitializer : IOrbitInitializer
{
    public Vector2 ComputeCircularVelocity(
        Orb orb, Orb sun, GameConfig config)
    {
        if (orb.IsStatic || orb.IsRemoved)
        {
            return Vector2.Zero;
        }

        Vector2 radial =
            orb.PositionXY - sun.PositionXY;

        float radius = radial.Length();

        if (radius == 0f)
        {
            return Vector2.Zero;
        }

        float effectiveDistance =
            MathF.Max(radius, config.MinGravityDistance);

        float acceleration =
            config.GravitationalConstant * config.SunMass /
            (effectiveDistance * effectiveDistance);

        float speed = MathF.Sqrt(acceleration * radius);

        Vector2 tangent =
            new Vector2(-radial.Y, radial.X) / radius;

        return tangent * speed;
    }
}