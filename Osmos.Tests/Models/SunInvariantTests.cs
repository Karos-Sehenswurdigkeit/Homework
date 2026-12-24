using System.Numerics;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Models;

public sealed class SunInvariantTests
{
    private static Orb CreateSun() =>
        new(0, OrbKind.Sun, 1f, 100f, Vector2.Zero, Vector2.Zero);

    [Fact]
    public void Sun_MustBeConstructedAtOrigin()
    {
        Assert.Throws<ArgumentException>(() =>
            new Orb(0, OrbKind.Sun, 1f, 100f, Vector2.UnitX, Vector2.Zero));
    }

    [Fact]
    public void Sun_PositionCannotChange()
    {
        Orb sun = CreateSun();

        Assert.Throws<InvalidOperationException>(() => { sun.PositionXY = Vector2.UnitX; });
        sun.PositionXY = Vector2.Zero;
        Assert.Equal(Vector2.Zero, sun.PositionXY);
        Assert.True(sun.IsStatic);
    }

    [Fact]
    public void Sun_VelocityAlwaysRemainsZero()
    {
        Orb sun = new(0, OrbKind.Sun, 1f, 100f, Vector2.Zero, Vector2.UnitX);

        Assert.Equal(Vector2.Zero, sun.VelocityXY);
        sun.VelocityXY = new Vector2(10f, -20f);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
    }

    [Fact]
    public void Sun_MassAndRadiusCannotChange()
    {
        Orb sun = CreateSun();
        float initialMass = sun.Mass;
        float initialRadius = sun.Radius;

        Assert.Throws<InvalidOperationException>(() => sun.IncreaseMass(10f));
        Assert.Throws<InvalidOperationException>(() => sun.DecreaseMass(10f));
        Assert.Throws<InvalidOperationException>(() => sun.SetMass(200f));

        // No-op requests remain valid.
        sun.IncreaseMass(0f);
        sun.DecreaseMass(0f);
        sun.SetMass(initialMass);

        Assert.Equal(initialMass, sun.Mass);
        Assert.Equal(initialRadius, sun.Radius);
    }

    [Fact]
    public void Sun_CannotBeRemoved()
    {
        Orb sun = CreateSun();

        Assert.Throws<InvalidOperationException>(() => sun.MarkRemoved());
        Assert.False(sun.IsRemoved);
    }

    [Fact]
    public void NonStaticOrb_RemainsMutable()
    {
        Orb enemy = new(1, OrbKind.Enemy, 1f, 20f, Vector2.Zero, Vector2.Zero);
        enemy.PositionXY = new Vector2(4f, 5f);
        enemy.VelocityXY = new Vector2(2f, -1f);
        enemy.IncreaseMass(5f);
        enemy.DecreaseMass(2f);
        enemy.SetMass(22f);

        Assert.False(enemy.IsStatic);
        Assert.Equal(new Vector2(4f, 5f), enemy.PositionXY);
        Assert.Equal(new Vector2(2f, -1f), enemy.VelocityXY);
        Assert.Equal(22f, enemy.Mass);
        Assert.InRange(MathF.Abs(enemy.Radius - MathF.Sqrt(22f / MathF.PI)), 0f, 1e-5f);

        enemy.MarkRemoved();
        Assert.True(enemy.IsRemoved);
    }
}
