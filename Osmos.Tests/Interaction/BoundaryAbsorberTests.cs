using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Interaction;

public sealed class BoundaryAbsorberTests
{
    [Fact]
    public void Apply_MarksOnlyNonStaticOrbsOutsideOrTouchingBoundary()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var absorber = new BoundaryAbsorber();

        Orb sun = factory.CreateSun(config);
        Orb inside = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 10f);
        Orb playerAtEdge = factory.CreatePlayer(config, new Vector2(config.UniverseRadius, 0f), Vector2.Zero);
        Orb touchingEnemy = factory.CreateEnemy(config, Vector2.Zero, Vector2.Zero, 10f);
        touchingEnemy = factory.CreateEnemy(
            config,
            new Vector2(config.UniverseRadius - touchingEnemy.Radius, 0f),
            Vector2.Zero,
            10f);

        var orbs = new List<Orb> { sun, inside, playerAtEdge, touchingEnemy };

        IReadOnlyList<BoundaryEvent> events = absorber.Apply(orbs, config.UniverseRadius);

        Assert.Equal(4, orbs.Count);
        Assert.Equal(2, events.Count);
        Assert.Contains(events, evt => evt.OrbId == playerAtEdge.Id && evt.Kind == OrbKind.Player);
        Assert.Contains(events, evt => evt.OrbId == touchingEnemy.Id && evt.Kind == OrbKind.Enemy);
        Assert.False(sun.IsRemoved);
        Assert.False(inside.IsRemoved);
        Assert.True(playerAtEdge.IsRemoved);
        Assert.True(touchingEnemy.IsRemoved);
    }

    [Fact]
    public void Apply_SunIsExemptEvenWhenLargerThanUniverse()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var absorber = new BoundaryAbsorber();

        Orb sun = factory.CreateSun(config);

        IReadOnlyList<BoundaryEvent> events = absorber.Apply(new List<Orb> { sun }, 1f);

        Assert.Empty(events);
        Assert.False(sun.IsRemoved);
    }

    [Fact]
    public void Apply_SkipsAlreadyRemovedOrbs()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var absorber = new BoundaryAbsorber();

        Orb removed = factory.CreateEnemy(config, new Vector2(config.UniverseRadius + 50f, 0f), Vector2.Zero, 5f);
        removed.MarkRemoved();

        IReadOnlyList<BoundaryEvent> events = absorber.Apply(new List<Orb> { removed }, config.UniverseRadius);

        Assert.Empty(events);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Apply_InvalidUniverseRadius_ThrowsArgumentOutOfRangeException(float radius)
    {
        var absorber = new BoundaryAbsorber();

        Assert.Throws<ArgumentOutOfRangeException>(() => absorber.Apply(new List<Orb>(), radius));
    }

    [Fact]
    public void Apply_NullOrbs_ThrowsArgumentNullException()
    {
        var absorber = new BoundaryAbsorber();

        Assert.Throws<ArgumentNullException>(() => absorber.Apply(null!, 100f));
    }
}
