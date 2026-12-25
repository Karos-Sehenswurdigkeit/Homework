using System.Numerics;
using Osmos.Core.Models;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Models;

public class OrbTests
{
    [Fact]
    public void Radius_IsDerivedFromMass_AndMatchesFormula()
    {
        var orb = TestOrbBuilder.Player(mass: 320f, density: 1f);
        var expected = MathF.Sqrt(320f / (1f * MathF.PI));
        AssertNear.Equal(expected, orb.Radius);
    }

    [Fact]
    public void Sun_IsStatic_AndVelocityIsForcedZero()
    {
        var sun = TestOrbBuilder.Sun();
        Assert.True(sun.IsStatic);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
    }

    [Fact]
    public void NonSun_IsNotStatic()
    {
        Assert.False(TestOrbBuilder.Player().IsStatic);
        Assert.False(TestOrbBuilder.Enemy().IsStatic);
    }

    [Fact]
    public void Sun_VelocitySetterForcesZero()
    {
        var sun = TestOrbBuilder.Sun();
        sun.VelocityXY = new Vector2(10f, 0f);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
    }

    [Fact]
    public void Ctor_NegativeId_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Orb(-1, OrbKind.Enemy, 1f, 10f, Vector2.Zero, Vector2.Zero));
    }

    [Fact]
    public void Ctor_NonPositiveMass_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Orb(1, OrbKind.Enemy, 1f, 0f, Vector2.Zero, Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Orb(1, OrbKind.Enemy, 1f, -5f, Vector2.Zero, Vector2.Zero));
    }

    [Fact]
    public void Position_NonFinite_Throws()
    {
        var orb = TestOrbBuilder.Player();
        Assert.Throws<ArgumentException>(() => orb.PositionXY = new Vector2(float.NaN, 0f));
        Assert.Throws<ArgumentException>(() => orb.PositionXY = new Vector2(0f, float.PositiveInfinity));
    }

    [Fact]
    public void Velocity_NonFinite_Throws()
    {
        var orb = TestOrbBuilder.Player();
        Assert.Throws<ArgumentException>(() => orb.VelocityXY = new Vector2(float.NaN, 0f));
    }

    [Fact]
    public void IncreaseMass_AddsMass()
    {
        var orb = TestOrbBuilder.Player(mass: 10f);
        orb.IncreaseMass(5f);
        AssertNear.Equal(15f, orb.Mass);
    }

    [Fact]
    public void DecreaseMass_ClampsToMinMass()
    {
        var orb = TestOrbBuilder.Player(mass: 10f);
        orb.DecreaseMass(999f);
        AssertNear.Equal(Orb.MinMass, orb.Mass);
    }

    [Fact]
    public void SetMass_BelowMinMass_Throws()
    {
        var orb = TestOrbBuilder.Player(mass: 10f);
        Assert.Throws<ArgumentOutOfRangeException>(() => orb.SetMass(0f));
    }

    [Fact]
    public void MarkRemoved_IsMonotonic()
    {
        var orb = TestOrbBuilder.Enemy();
        Assert.False(orb.IsRemoved);
        orb.MarkRemoved();
        Assert.True(orb.IsRemoved);
        orb.MarkRemoved(); // idempotent
        Assert.True(orb.IsRemoved);
    }

    [Fact]
    public void MassFromRadius_AndRadiusFromMass_AreInverse()
    {
        const float r = 12.5f;
        const float density = 2f;
        var mass = Orb.MassFromRadius(r, density);
        AssertNear.Equal(r, Orb.RadiusFromMass(mass, density));
    }
}
