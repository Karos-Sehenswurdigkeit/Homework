using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Interaction;

public sealed class SplitServiceTests
{
    [Fact]
    public void TrySplit_ValidRequest_ConservesMassAndMomentumWithoutMutatingPlayer()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb player = factory.CreatePlayer(config, new Vector2(200f, 0f), new Vector2(3f, 5f));
        float originalMass = player.Mass;
        Vector2 originalVelocity = player.VelocityXY;
        Vector2 originalPosition = player.PositionXY;

        SplitResult result = service.TrySplit(player, new Vector2(10f, 0f), config);

        Assert.True(result.Success);
        Assert.NotNull(result.NewEnemy);
        Assert.Null(result.FailureReason);
        Assert.Equal(originalMass, player.Mass);
        Assert.Equal(originalVelocity, player.VelocityXY);
        Assert.Equal(originalPosition, player.PositionXY);
        Assert.False(player.IsRemoved);

        Orb enemy = result.NewEnemy!;
        Assert.Equal(OrbKind.Enemy, enemy.Kind);

        float expectedEjectedMass = originalMass * config.SplitFraction;
        float expectedPlayerMass = originalMass - expectedEjectedMass;
        TestAssertions.Close(expectedEjectedMass, enemy.Mass);
        TestAssertions.Close(expectedPlayerMass, result.NewPlayerMass);

        Vector2 expectedEnemyVelocity = originalVelocity + new Vector2(config.SplitEjectionSpeed, 0f);
        TestAssertions.Close(expectedEnemyVelocity, enemy.VelocityXY);

        Vector2 finalMomentum = (result.NewPlayerVelocity * result.NewPlayerMass) + (enemy.VelocityXY * enemy.Mass);
        TestAssertions.Close(originalVelocity * originalMass, finalMomentum);

        player.SetMass(result.NewPlayerMass);
        player.VelocityXY = result.NewPlayerVelocity;
        Assert.False(Geometry.IsOverlapping(player, enemy));
    }

    [Fact]
    public void TrySplit_NonAxisDirection_NormalizesCorrectly()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb player = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);

        SplitResult result = service.TrySplit(player, new Vector2(3f, 4f), config);

        Assert.True(result.Success);
        Vector2 expectedDir = new Vector2(0.6f, 0.8f);
        TestAssertions.Close(expectedDir * config.SplitEjectionSpeed, result.NewEnemy!.VelocityXY);
    }

    [Fact]
    public void TrySplit_InvalidDirection_FailsWithoutConsumingFactoryId()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb player = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);
        int idBefore = factory.NextId;

        SplitResult zeroResult = service.TrySplit(player, Vector2.Zero, config);
        SplitResult nanResult = service.TrySplit(player, new Vector2(float.NaN, 1f), config);

        Assert.False(zeroResult.Success);
        Assert.Null(zeroResult.NewEnemy);
        Assert.False(nanResult.Success);
        Assert.Null(nanResult.NewEnemy);
        Assert.Equal(idBefore, factory.NextId);
    }

    [Fact]
    public void TrySplit_MassBelowMinimum_FailsWithoutConsumingFactoryId()
    {
        var config = GameConfig.Default with { SplitMinPlayerMass = GameConfig.Default.PlayerInitialMass - 1f };
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb player = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);
        int idBefore = factory.NextId;

        SplitResult result = service.TrySplit(player, new Vector2(1f, 0f), config);

        Assert.False(result.Success);
        Assert.Null(result.NewEnemy);
        Assert.Equal(idBefore, factory.NextId);
    }

    [Fact]
    public void TrySplit_RemovedOrNonPlayerOrb_Fails()
    {
        var config = GameConfig.Default;
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb removedPlayer = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);
        removedPlayer.MarkRemoved();
        Orb sun = factory.CreateSun(config);
        Orb enemy = factory.CreateEnemy(config, Vector2.Zero, Vector2.Zero, 20f);

        Assert.False(service.TrySplit(removedPlayer, Vector2.UnitX, config).Success);
        Assert.False(service.TrySplit(sun, Vector2.UnitX, config).Success);
        Assert.False(service.TrySplit(enemy, Vector2.UnitX, config).Success);
    }

    [Theory]
    [InlineData(0f, 80f)]
    [InlineData(0.5f, 80f)]
    [InlineData(0.25f, 0f)]
    [InlineData(0.25f, -10f)]
    public void TrySplit_InvalidConfigParameters_Fails(float splitFraction, float ejectionSpeed)
    {
        var config = GameConfig.Default with { SplitFraction = splitFraction, SplitEjectionSpeed = ejectionSpeed };
        var factory = new TestOrbFactory();
        var service = new SplitService(factory);

        Orb player = factory.CreatePlayer(GameConfig.Default, Vector2.Zero, Vector2.Zero);

        Assert.False(service.TrySplit(player, Vector2.UnitX, config).Success);
    }

    [Fact]
    public void ConstructorAndTrySplit_NullArguments_ThrowArgumentNullException()
    {
        var factory = new TestOrbFactory();
        var config = GameConfig.Default;
        var service = new SplitService(factory);
        Orb player = factory.CreatePlayer(config, Vector2.Zero, Vector2.Zero);

        Assert.Throws<ArgumentNullException>(() => new SplitService(null!));
        Assert.Throws<ArgumentNullException>(() => service.TrySplit(null!, Vector2.UnitX, config));
        Assert.Throws<ArgumentNullException>(() => service.TrySplit(player, Vector2.UnitX, null!));
    }
}
