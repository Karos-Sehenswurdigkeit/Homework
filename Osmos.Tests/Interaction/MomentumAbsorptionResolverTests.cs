using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Interaction;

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
    public void Resolve_SunAbsorbsEnemyWithoutChangingMassRadiusOrMotion()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb enemy = factory.CreateEnemy(config, new Vector2(5f, 0f), new Vector2(100f, -50f), 10f);
        Orb sun = factory.CreateSun(config);
        float initialRadius = sun.Radius;

        IReadOnlyList<AbsorptionEvent> events = resolver.Resolve(new List<Orb> { enemy, sun }, config);

        Assert.Single(events);
        Assert.Equal(sun.Id, events[0].AbsorberId);
        Assert.Equal(enemy.Id, events[0].AbsorbedId);
        Assert.False(sun.IsRemoved);
        Assert.True(enemy.IsRemoved);
        TestAssertions.Close(Vector2.Zero, sun.PositionXY);
        TestAssertions.Close(Vector2.Zero, sun.VelocityXY);
        TestAssertions.Close(config.SunMass, sun.Mass);
        TestAssertions.Close(initialRadius, sun.Radius);
    }

    [Fact]
    public void Resolve_PlayerTouchingSun_IsRemovedWithoutChangingSun()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config, Vector2.Zero, new Vector2(-10f, 5f));
        player.PositionXY = new Vector2(sun.Radius + player.Radius, 0f);
        float initialRadius = sun.Radius;

        var events = resolver.Resolve(new List<Orb> { player, sun }, config);

        Assert.Single(events);
        Assert.Equal(sun.Id, events[0].AbsorberId);
        Assert.Equal(player.Id, events[0].AbsorbedId);
        Assert.True(player.IsRemoved);
        Assert.False(sun.IsRemoved);
        TestAssertions.Close(config.SunMass, sun.Mass);
        TestAssertions.Close(initialRadius, sun.Radius);
        TestAssertions.Close(Vector2.Zero, sun.PositionXY);
        TestAssertions.Close(Vector2.Zero, sun.VelocityXY);
    }

    [Fact]
    public void DefaultConfig_UsesLowerIdEqualMassTieRule()
    {
        Assert.Equal(EqualMassTieRule.LowerIdAbsorbs, GameConfig.Default.EqualMassTieRule);
    }

    [Fact]
    public void Resolve_EqualMassPlayerAndEnemy_PlayerWithLowerIdAbsorbs()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var resolver = new MomentumAbsorptionResolver();

        Orb player = factory.CreatePlayer(config, Vector2.Zero, new Vector2(4f, 0f));
        Orb enemy = factory.CreateEnemy(config, new Vector2(0.5f, 0f),
            new Vector2(-4f, 0f), player.Mass);
        float initialMass = player.Mass;

        Assert.True(player.Id < enemy.Id);
        var events = resolver.Resolve(new List<Orb> { enemy, player }, config);

        Assert.Single(events);
        Assert.Equal(player.Id, events[0].AbsorberId);
        Assert.Equal(enemy.Id, events[0].AbsorbedId);
        Assert.False(player.IsRemoved);
        Assert.True(enemy.IsRemoved);
        TestAssertions.Close(2f * initialMass, player.Mass);
        TestAssertions.Close(Vector2.Zero, player.VelocityXY);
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
