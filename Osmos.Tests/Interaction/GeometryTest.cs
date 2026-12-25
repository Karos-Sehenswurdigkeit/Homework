using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Interaction;

public class GeometryTests
{
    [Fact]
    public void IsOverlapping_TouchingCircles_IsTrue()
    {
        var a = TestOrbBuilder.Player(pos: new Vector2(0f, 0f), mass: 10f);
        var b = TestOrbBuilder.Enemy(pos: new Vector2(a.Radius + Orb.RadiusFromMass(10f, 1f), 0f), mass: 10f);
        Assert.True(Geometry.IsOverlapping(a, b));
    }

    [Fact]
    public void IsOverlapping_Separated_IsFalse()
    {
        var a = TestOrbBuilder.Player(pos: new Vector2(0f, 0f), mass: 10f);
        var b = TestOrbBuilder.Enemy(pos: new Vector2(50f, 0f), mass: 10f);
        Assert.False(Geometry.IsOverlapping(a, b));
    }

    [Fact]
    public void IsOutside_ExactlyOnBoundary_IsTrue()
    {
        var orb = TestOrbBuilder.Enemy(mass: 10f);
        var r = orb.Radius;
        orb.PositionXY = new Vector2(100f - r, 0f);
        Assert.True(Geometry.IsOutside(orb, 100f));
    }

    [Fact]
    public void IsOutside_Inside_IsFalse()
    {
        var orb = TestOrbBuilder.Enemy(mass: 10f);
        orb.PositionXY = new Vector2(10f, 0f);
        Assert.False(Geometry.IsOutside(orb, 100f));
    }

    [Fact]
    public void TryNormalize_ZeroVector_ReturnsFalse()
    {
        Assert.False(Geometry.TryNormalize(Vector2.Zero, 1e-6f, out _));
    }

    [Fact]
    public void TryNormalize_ValidVector_ReturnsUnit()
    {
        Assert.True(Geometry.TryNormalize(new Vector2(3f, 4f), 1e-6f, out var u));
        AssertNear.Equal(new Vector2(0.6f, 0.8f), u);
        AssertNear.Equal(1f, u.Length());
    }
}
