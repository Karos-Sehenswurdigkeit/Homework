using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Interaction;

public sealed class GeometryTests
{
    [Fact]
    public void DistanceSquared_ComputesExpectedValue()
    {
        TestAssertions.Close(0f, Geometry.DistanceSquared(new Vector2(2f, -3f), new Vector2(2f, -3f)));
        TestAssertions.Close(25f, Geometry.DistanceSquared(new Vector2(0f, 0f), new Vector2(3f, 4f)));
    }

    [Fact]
    public void IsOverlapping_TreatsTouchingAsOverlapping()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();

        Orb first = factory.CreateEnemy(config, Vector2.Zero, Vector2.Zero, 4f);
        Orb second = factory.CreateEnemy(config, new Vector2(first.Radius * 2f, 0f), Vector2.Zero, 4f);
        Orb far = factory.CreateEnemy(config, new Vector2(first.Radius * 2f + 1f, 0f), Vector2.Zero, 4f);

        Assert.True(Geometry.IsOverlapping(first, second));
        Assert.False(Geometry.IsOverlapping(first, far));
    }

    [Fact]
    public void IsOutside_TreatsBoundaryTouchAsOutside()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        const float universeRadius = 100f;

        Orb inside = factory.CreatePlayer(config, new Vector2(50f, 0f), Vector2.Zero);
        Orb touching = factory.CreatePlayer(config, new Vector2(universeRadius - inside.Radius, 0f), Vector2.Zero);
        Orb outside = factory.CreatePlayer(config, new Vector2(universeRadius, 0f), Vector2.Zero);

        Assert.False(Geometry.IsOutside(inside, universeRadius));
        Assert.True(Geometry.IsOutside(touching, universeRadius));
        Assert.True(Geometry.IsOutside(outside, universeRadius));
        Assert.True(Geometry.IsOutside(inside, inside.Radius * 0.5f));
    }

    [Fact]
    public void TryNormalize_RejectsZeroTinyAndNonFiniteVectors()
    {
        Assert.False(Geometry.TryNormalize(Vector2.Zero, 1e-6f, out Vector2 zeroUnit));
        TestAssertions.Close(Vector2.Zero, zeroUnit);

        Assert.False(Geometry.TryNormalize(new Vector2(1e-7f, 0f), 1e-6f, out _));
        Assert.False(Geometry.TryNormalize(new Vector2(float.NaN, 1f), 1e-6f, out _));
        Assert.False(Geometry.TryNormalize(new Vector2(float.PositiveInfinity, 0f), 1e-6f, out _));

        Assert.True(Geometry.TryNormalize(new Vector2(3f, 4f), 1e-6f, out Vector2 unit));
        TestAssertions.Close(new Vector2(0.6f, 0.8f), unit);
    }
}
