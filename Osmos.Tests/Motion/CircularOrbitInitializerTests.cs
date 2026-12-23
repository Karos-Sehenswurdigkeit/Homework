using System;
using System.Numerics;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Xunit;

namespace Osmos.Tests;

public class CircularOrbitInitializerTests
{
    private readonly IOrbitInitializer _initializer =
        new CircularOrbitInitializer();

    private readonly GameConfig _config = new()
    {
        GravitationalConstant = 2f,
        SunMass = 50f,
        MinGravityDistance = 5f
    };

    private readonly Orb _sun = new()
    {
        Kind = OrbKind.Sun,
        Mass = 50f,
        PositionXY = Vector2.Zero
    };

    private static void AssertVector(
        Vector2 expected, Vector2 actual)
    {
        const float tolerance = 0.0001f;

        Assert.InRange(
            MathF.Abs(expected.X - actual.X),
            0f, tolerance);

        Assert.InRange(
            MathF.Abs(expected.Y - actual.Y),
            0f, tolerance);
    }

    [Theory]
    [InlineData(25f, 0f, 0f, 2f)]
    [InlineData(0f, 25f, -2f, 0f)]
    [InlineData(-25f, 0f, 0f, -2f)]
    [InlineData(15f, 20f, -1.6f, 1.2f)]
    public void CircularVelocityHasCorrectDirectionAndSpeed(
        float x, float y, float expectedX, float expectedY)
    {
        var orb = new Orb
        {
            Kind = OrbKind.Enemy,
            PositionXY = new Vector2(x, y)
        };

        Vector2 actual =
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config);

        AssertVector(
            new Vector2(expectedX, expectedY), actual);
    }

    [Fact]
    public void LargerOrbitHasLowerCircularSpeed()
    {
        var orb = new Orb
        {
            PositionXY = new Vector2(100f, 0f)
        };

        AssertVector(new Vector2(0f, 1f),
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config));
    }

    [Fact]
    public void MinimumDistanceMatchesGravityModel()
    {
        var orb = new Orb
        {
            PositionXY = new Vector2(2f, 0f)
        };

        AssertVector(new Vector2(0f, MathF.Sqrt(8f)),
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config));
    }

    [Fact]
    public void CoincidentPositionReturnsZero()
    {
        var orb = new Orb
        {
            PositionXY = Vector2.Zero
        };

        AssertVector(Vector2.Zero,
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config));
    }

    [Fact]
    public void StaticOrbReturnsZero()
    {
        var orb = new Orb
        {
            Kind = OrbKind.Sun,
            PositionXY = new Vector2(25f, 0f)
        };

        AssertVector(Vector2.Zero,
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config));
    }

    [Fact]
    public void RemovedOrbReturnsZero()
    {
        var orb = new Orb
        {
            IsRemoved = true,
            PositionXY = new Vector2(25f, 0f)
        };

        AssertVector(Vector2.Zero,
            _initializer.ComputeCircularVelocity(
                orb, _sun, _config));
    }
}