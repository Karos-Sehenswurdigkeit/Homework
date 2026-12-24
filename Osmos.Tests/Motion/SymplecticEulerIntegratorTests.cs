using System.Numerics;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Xunit;

namespace Osmos.Tests.Motion;

public sealed class SymplecticEulerIntegratorTests
{
    private readonly SymplecticEulerIntegrator _integrator = new();

    private static Orb CreateEnemy(Vector2 position, Vector2 velocity) =>
        new(1, OrbKind.Enemy, 1f, 1f, position, velocity);

    [Fact]
    public void Integrate_UsesUpdatedVelocityForPosition()
    {
        Orb orb = CreateEnemy(new Vector2(10f, -4f), new Vector2(3f, 2f));

        _integrator.Integrate(orb, new Vector2(2f, -4f), 0.5f);

        Assert.Equal(new Vector2(4f, 0f), orb.VelocityXY);
        Assert.Equal(new Vector2(12f, -4f), orb.PositionXY);
        Assert.Equal(1f, orb.Mass);
    }

    [Fact]
    public void Integrate_ZeroAccelerationKeepsVelocityConstant()
    {
        Orb orb = CreateEnemy(new Vector2(1f, 2f), new Vector2(-2f, 3f));

        _integrator.Integrate(orb, Vector2.Zero, 0.25f);

        Assert.Equal(new Vector2(-2f, 3f), orb.VelocityXY);
        Assert.Equal(new Vector2(0.5f, 2.75f), orb.PositionXY);
    }

    [Fact]
    public void Integrate_StaticSunDoesNotMoveEvenWithNonzeroAcceleration()
    {
        Orb sun = new(0, OrbKind.Sun, 1f, 100f, Vector2.Zero, Vector2.Zero);

        _integrator.Integrate(sun, new Vector2(3f, -2f), 0.5f);

        Assert.Equal(Vector2.Zero, sun.PositionXY);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
        Assert.Equal(100f, sun.Mass);
    }

    [Fact]
    public void Integrate_RemovedOrbDoesNotMove()
    {
        Orb orb = CreateEnemy(new Vector2(10f, 20f), new Vector2(3f, 4f));
        orb.MarkRemoved();

        _integrator.Integrate(orb, new Vector2(1f, 2f), 0.5f);

        Assert.Equal(new Vector2(10f, 20f), orb.PositionXY);
        Assert.Equal(new Vector2(3f, 4f), orb.VelocityXY);
        Assert.True(orb.IsRemoved);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Integrate_InvalidTimeStepThrows(float dt)
    {
        Orb orb = CreateEnemy(Vector2.Zero, Vector2.UnitX);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _integrator.Integrate(orb, Vector2.UnitY, dt));

        Assert.Equal(Vector2.Zero, orb.PositionXY);
        Assert.Equal(Vector2.UnitX, orb.VelocityXY);
    }

    [Theory]
    [InlineData(float.NaN, 0f)]
    [InlineData(0f, float.PositiveInfinity)]
    public void Integrate_NonFiniteAccelerationThrows(float x, float y)
    {
        Orb orb = CreateEnemy(Vector2.Zero, Vector2.UnitX);

        Assert.Throws<ArgumentException>(() =>
            _integrator.Integrate(orb, new Vector2(x, y), 0.1f));

        Assert.Equal(Vector2.Zero, orb.PositionXY);
        Assert.Equal(Vector2.UnitX, orb.VelocityXY);
    }

    [Fact]
    public void Integrate_NonFinitePositionDoesNotPartiallyUpdateVelocity()
    {
        Orb orb = CreateEnemy(new Vector2(float.MaxValue, 0f),
            new Vector2(float.MaxValue / 2f, 0f));
        Vector2 oldPosition = orb.PositionXY;
        Vector2 oldVelocity = orb.VelocityXY;

        Assert.Throws<InvalidOperationException>(() =>
            _integrator.Integrate(orb, new Vector2(float.MaxValue / 4f, 0f), 1f));

        Assert.Equal(oldPosition, orb.PositionXY);
        Assert.Equal(oldVelocity, orb.VelocityXY);
    }

    [Fact]
    public void Integrate_NullOrbThrows()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _integrator.Integrate(null!, Vector2.Zero, 0.1f));
    }
}
