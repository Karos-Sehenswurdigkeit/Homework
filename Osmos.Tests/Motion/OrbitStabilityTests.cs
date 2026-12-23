using System;
using System.Numerics;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Xunit;

namespace Osmos.Tests;

public class OrbitStabilityTests
{
    [Theory]
    [InlineData(10f)]
    [InlineData(25f)]
    [InlineData(50f)]
    public void CircularOrbitRemainsStable(float initialRadius)
    {
        var config = new GameConfig
        {
            GravitationalConstant = 2f,
            SunMass = 50f,
            MinGravityDistance = 5f
        };

        var sun = new Orb
        {
            Kind = OrbKind.Sun,
            Mass = 50f,
            PositionXY = Vector2.Zero
        };

        var orb = new Orb
        {
            Kind = OrbKind.Enemy,
            Mass = 1f,
            PositionXY = new Vector2(initialRadius, 0f)
        };

        IGravityModel gravity = new NewtonGravityModel();
        IOrbitInitializer initializer =
            new CircularOrbitInitializer();

        orb.VelocityXY =
            initializer.ComputeCircularVelocity(
                orb, sun, config);

        const float dt = 1f / 60f;

        float mu =
            config.GravitationalConstant * config.SunMass;

        float period = 2f * MathF.PI *
            MathF.Sqrt(MathF.Pow(initialRadius, 3f) / mu);

        int steps = (int)MathF.Ceiling(10f * period / dt);

        float maxRelativeError = 0f;

        for (int i = 0; i < steps; i++)
        {
            Vector2 acceleration =
                gravity.ComputeAcceleration(orb, sun, config);

            // Symplectic Euler integration
            orb.VelocityXY += acceleration * dt;
            orb.PositionXY += orb.VelocityXY * dt;

            float radius =
                Vector2.Distance(orb.PositionXY, sun.PositionXY);

            Assert.True(float.IsFinite(radius));

            float relativeError =
                MathF.Abs(radius - initialRadius) / initialRadius;

            maxRelativeError =
                MathF.Max(maxRelativeError, relativeError);
        }

        Assert.True(
            maxRelativeError <= 0.01f,
            $"Maximum radial deviation: {maxRelativeError:P4}");
    }
}