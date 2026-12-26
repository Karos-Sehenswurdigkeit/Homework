using System;
using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public class NewtonGravityModel : IGravityModel
{
    public Vector2 ComputeAcceleration(
        Orb orb, Orb sun, GameConfig config)
    {
        if (orb.IsStatic || orb.IsRemoved)
        {
            return Vector2.Zero;
        }

        Vector2 displacement = sun.PositionXY - orb.PositionXY;

        float distance = displacement.Length();

        if (distance == 0f)
        {
            return Vector2.Zero;
        }

        float effectiveDistance =
            MathF.Max(distance, config.MinGravityDistance);

        float accelerationMagnitude =
            config.GravitationalConstant * config.SunMass /
            (effectiveDistance * effectiveDistance);

        Vector2 direction = displacement / distance;

        return direction * accelerationMagnitude;
    }
}