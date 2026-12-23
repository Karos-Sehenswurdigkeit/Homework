using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Xunit;

namespace Game.Tests;

public sealed class MomentumAbsorptionResolverTests
{
    [Fact]
    public void Resolve_LargerAbsorbsSmaller_ConservesMassAndMomentum()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb player = factory.CreatePlayer(config, Vector2.Zero, new Vector2(10f, -2f));
        Orb enemy = factory.CreateEnemy(config, new Vector2(1f, 0f), new Vector2(-20f, 30f), 5f);
        Vector2 initialMomentum = (player.VelocityXY * player.Mass) + (enemy.VelocityXY * enemy.Mass);
        var orbs = new List<Orb> { enemy, player };

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(orbs, config);

        Assert.Single(events);
        Assert.Equal(player.Id, events[0].AbsorberId);
        Assert.Equal(enemy.Id, events[0].AbsorbedId);
        Assert.Equal(2, orbs.Count);
        Assert.False(player.IsRemoved);
        Assert.True(enemy.IsRemoved);
        TestAssertions.Close(config.PlayerInitialMass + 5f, player.Mass);
        TestAssertions.Close(initialMomentum, player.VelocityXY * player.Mass);
    }

    [Fact]
    public void Resolve_SunAbsorbsEnemyAndRemainsStatic()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb enemy = factory.CreateEnemy(config, new Vector2(5f, 0f), new Vector2(100f, -50f), 10f);
        Orb sun = factory.CreateSun(config);

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { enemy, sun }, config);

        Assert.Single(events);
        Assert.Equal(sun.Id, events[0].AbsorberId);
        Assert.Equal(enemy.Id, events[0].AbsorbedId);
        Assert.False(sun.IsRemoved);
        Assert.True(enemy.IsRemoved);
        TestAssertions.Close(Vector2.Zero, sun.PositionXY);
        TestAssertions.Close(Vector2.Zero, sun.VelocityXY);
        TestAssertions.Close(config.SunMass + 10f, sun.Mass);
    }

    [Fact]
    public void Resolve_TwoStaticOrbs_DoNotAbsorbEachOther()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb firstSun = factory.CreateSun(config);
        Orb secondSun = factory.CreateSun(config);

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { firstSun, secondSun }, config);

        Assert.Empty(events);
        Assert.False(firstSun.IsRemoved);
        Assert.False(secondSun.IsRemoved);
    }

    [Fact]
    public void Resolve_EqualMassTie_SmallerIdAbsorbsRegardlessOfOrder()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb first = factory.CreateEnemy(config, Vector2.Zero, new Vector2(4f, 0f), 10f);
        Orb second = factory.CreateEnemy(config, new Vector2(0.5f, 0f), new Vector2(-4f, 0f), 10f);

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { second, first }, config);

        Assert.Single(events);
        Assert.Equal(first.Id, events[0].AbsorberId);
        Assert.Equal(second.Id, events[0].AbsorbedId);
        Assert.False(first.IsRemoved);
        Assert.True(second.IsRemoved);
        TestAssertions.Close(20f, first.Mass);
        TestAssertions.Close(Vector2.Zero, first.VelocityXY);
    }

    [Fact]
    public void Resolve_ChainCollision_ResolvesAllPairsAndConservesMomentum()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb big = factory.CreateEnemy(config, Vector2.Zero, new Vector2(2f, 0f), 30f);
        Orb medium = factory.CreateEnemy(config, new Vector2(1f, 0f), new Vector2(-1f, 4f), 20f);
        Orb small = factory.CreateEnemy(config, new Vector2(2f, 0f), new Vector2(5f, -3f), 5f);
        Vector2 initialMomentum = (big.VelocityXY * big.Mass) + (medium.VelocityXY * medium.Mass) + (small.VelocityXY * small.Mass);

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { big, medium, small }, config);

        Assert.Equal(2, events.Count);
        Assert.False(big.IsRemoved);
        Assert.True(medium.IsRemoved);
        Assert.True(small.IsRemoved);
        TestAssertions.Close(55f, big.Mass);
        TestAssertions.Close(initialMomentum, big.VelocityXY * big.Mass);
    }

    [Fact]
    public void Resolve_RemovedFirstOrb_StopsInnerLoop()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb small = factory.CreateEnemy(config, Vector2.Zero, Vector2.Zero, 5f);
        Orb big = factory.CreateEnemy(config, new Vector2(1f, 0f), Vector2.Zero, 30f);
        Orb tiny = factory.CreateEnemy(config, new Vector2(0.5f, 0f), Vector2.Zero, 1f);

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { small, big, tiny }, config);

        Assert.Equal(2, events.Count);
        Assert.All(events, evt => Assert.Equal(big.Id, evt.AbsorberId));
        Assert.False(big.IsRemoved);
        Assert.True(small.IsRemoved);
        Assert.True(tiny.IsRemoved);
    }

    [Fact]
    public void Resolve_NonOverlappingOrRemovedOrbs_ProduceNoEvents()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb first = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);
        Orb far = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 5f);
        Orb removed = factory.CreateEnemy(config, Vector2.Zero, Vector2.Zero, 5f);
        removed.MarkRemoved();

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { first, far, removed }, config);

        Assert.Empty(events);
        Assert.False(first.IsRemoved);
        Assert.False(far.IsRemoved);
    }

    [Fact]
    public void Resolve_NullArguments_ThrowArgumentNullException()
    {
        var resolver = new MomentumAbsorptionResolver();
        var config = GameConfig.Default;

        Assert.Throws<ArgumentNullException>(() => resolver.Resolve(null!, config));
        Assert.Throws<ArgumentNullException>(() => resolver.Resolve(new List<Orb>(), null!));
    }
}
