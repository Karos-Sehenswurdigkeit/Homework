using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Game;

public sealed class OrbFactoryTests
{
    [Fact]
    public void CreateSun_CreatesStaticSunAtOriginWithConfiguredMassAndZeroVelocity()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb sun = factory.CreateSun(config);

        Assert.Equal(0, sun.Id);
        Assert.Equal(OrbKind.Sun, sun.Kind);
        Assert.True(sun.IsStatic);
        Assert.False(sun.IsRemoved);
        AssertNear.Equal(config.SunMass, sun.Mass);
        AssertNear.Equal(config.Density, sun.Density);
        AssertNear.Equal(Vector2.Zero, sun.PositionXY);
        AssertNear.Equal(Vector2.Zero, sun.VelocityXY);
    }

    [Fact]
    public void CreatePlayer_CreatesPlayerAtOrbitRadiusWithCircularVelocity()
    {
        var config = GameConfig.Default;
        var initializer = new CircularOrbitInitializer();
        var factory = new OrbFactory(initializer);

        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config);

        float expectedSpeed = MathF.Sqrt(config.GravitationalConstant * config.SunMass / config.PlayerInitialOrbitRadius);
        var expectedVelocity = new Vector2(0f, expectedSpeed);

        Assert.Equal(1, player.Id);
        Assert.Equal(OrbKind.Player, player.Kind);
        Assert.False(player.IsStatic);
        Assert.False(player.IsRemoved);
        AssertNear.Equal(config.PlayerInitialMass, player.Mass);
        AssertNear.Equal(new Vector2(config.PlayerInitialOrbitRadius, 0f), player.PositionXY);
        AssertNear.Equal(expectedVelocity, player.VelocityXY);
        AssertNear.Equal(initializer.ComputeCircularVelocity(player, sun, config), player.VelocityXY);
    }

    [Fact]
    public void CreatePlayer_WithoutPriorCreateSun_StillComputesCircularVelocity()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb player = factory.CreatePlayer(config);

        float expectedSpeed = MathF.Sqrt(config.GravitationalConstant * config.SunMass / config.PlayerInitialOrbitRadius);
        AssertNear.Equal(new Vector2(0f, expectedSpeed), player.VelocityXY);
    }

    [Fact]
    public void CreateEnemy_PreservesSuppliedPositionVelocityAndMass()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());
        var position = new Vector2(120f, -45f);
        var velocity = new Vector2(15f, 30f);
        const float mass = 42.5f;

        Orb enemy = factory.CreateEnemy(config, position, velocity, mass);

        Assert.Equal(OrbKind.Enemy, enemy.Kind);
        Assert.False(enemy.IsStatic);
        Assert.False(enemy.IsRemoved);
        AssertNear.Equal(position, enemy.PositionXY);
        AssertNear.Equal(velocity, enemy.VelocityXY);
        AssertNear.Equal(mass, enemy.Mass);
        AssertNear.Equal(config.Density, enemy.Density);
    }

    [Fact]
    public void CreateOrbs_AssignsUniqueDeterministicIds_WithPlayerLowerThanEnemies()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config);
        Orb enemy1 = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 10f);
        Orb enemy2 = factory.CreateEnemy(config, new Vector2(150f, 0f), Vector2.Zero, 30f);

        Assert.Equal(new[] { 0, 1, 2, 3 }, new[] { sun.Id, player.Id, enemy1.Id, enemy2.Id });
        Assert.True(player.Id < enemy1.Id && player.Id < enemy2.Id);
    }

    [Fact]
    public void CreateEnemy_BeforeCreatePlayer_StillGivesPlayerLowerIdThanEnemy()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb enemy = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 10f);
        Orb player = factory.CreatePlayer(config);

        Assert.True(player.Id < enemy.Id);
        Assert.NotEqual(player.Id, enemy.Id);
    }

    [Fact]
    public void CreateSun_Twice_AssignsUniqueIds()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb first = factory.CreateSun(config);
        Orb second = factory.CreateSun(config);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Reset_RestartsDeterministicIdSequence()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Orb sun1 = factory.CreateSun(config);
        Orb player1 = factory.CreatePlayer(config);
        Orb enemy1 = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 10f);

        factory.Reset();

        Orb sun2 = factory.CreateSun(config);
        Orb player2 = factory.CreatePlayer(config);
        Orb enemy2 = factory.CreateEnemy(config, new Vector2(100f, 0f), Vector2.Zero, 10f);

        Assert.Equal(sun1.Id, sun2.Id);
        Assert.Equal(player1.Id, player2.Id);
        Assert.Equal(enemy1.Id, enemy2.Id);
    }

    [Fact]
    public void ConstructorAndCreateMethods_NullArguments_ThrowArgumentNullException()
    {
        var config = GameConfig.Default;
        var factory = new OrbFactory(new CircularOrbitInitializer());

        Assert.Throws<ArgumentNullException>(() => new OrbFactory(null!));
        Assert.Throws<ArgumentNullException>(() => factory.CreateSun(null!));
        Assert.Throws<ArgumentNullException>(() => factory.CreatePlayer(null!));
        Assert.Throws<ArgumentNullException>(() => factory.CreateEnemy(null!, Vector2.Zero, Vector2.Zero, 10f));
    }
}
