using System;
using System.Numerics;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Xunit;

namespace Osmos.Tests;

public class NewtonGravityModelTests
{
    private readonly IGravityModel _model =
        new NewtonGravityModel();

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
    [InlineData(10f, 0f, -1f, 0f)]
    [InlineData(0f, -10f, 0f, 1f)]
    [InlineData(3f, 4f, -2.4f, -3.2f)]
    public void AccelerationHasCorrectDirectionAndMagnitude(
        float x, float y, float expectedX, float expectedY)
    {
        var orb = new Orb
        {
            Kind = OrbKind.Enemy,
            PositionXY = new Vector2(x, y)
        };

        Vector2 actual =
            _model.ComputeAcceleration(orb, _sun, _config);

        AssertVector(
            new Vector2(expectedX, expectedY), actual);
    }

    [Fact]
    public void AccelerationFollowsInverseSquareLaw()
    {
        var orb = new Orb
        {
            PositionXY = new Vector2(20f, 0f)
        };

        Vector2 actual =
            _model.ComputeAcceleration(orb, _sun, _config);

        AssertVector(new Vector2(-0.25f, 0f), actual);
    }

    [Fact]
    public void MinimumDistanceLimitsAcceleration()
    {
        var orb = new Orb
        {
            PositionXY = new Vector2(2f, 0f)
        };

        Vector2 actual =
            _model.ComputeAcceleration(orb, _sun, _config);

        AssertVector(new Vector2(-4f, 0f), actual);
    }

    [Fact]
    public void CoincidentPositionReturnsZero()
    {
        var orb = new Orb
        {
            PositionXY = Vector2.Zero
        };

        AssertVector(Vector2.Zero,
            _model.ComputeAcceleration(orb, _sun, _config));
    }

    [Fact]
    public void StaticOrbReturnsZero()
    {
        var orb = new Orb
        {
            Kind = OrbKind.Sun,
            PositionXY = new Vector2(10f, 0f)
        };

        AssertVector(Vector2.Zero,
            _model.ComputeAcceleration(orb, _sun, _config));
    }

    [Fact]
    public void RemovedOrbReturnsZero()
    {
        var orb = new Orb
        {
            IsRemoved = true,
            PositionXY = new Vector2(10f, 0f)
        };

        AssertVector(Vector2.Zero,
            _model.ComputeAcceleration(orb, _sun, _config));
    }
}