using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Game;

public sealed class GameWorldTests
{
    private static GameWorld CreateWorldWithSeed(GameConfig? config = null) => new(config ?? GameConfig.Default);

    private static GameWorld CreateInjectedWorld(
        GameConfig config,
        Func<GameConfig, Orb>? playerCreator = null,
        IGravityModel? gravityModel = null,
        IOrbitInitializer? orbitInitializerOverride = null)
    {
        var orbitInitializer = orbitInitializerOverride ?? new CircularOrbitInitializer();
        var innerFactory = new OrbFactory(orbitInitializer);
        var factory = new TestControlledOrbFactory(innerFactory, playerCreator);
        var splitService = new SplitService(factory);
        return new GameWorld(
            config,
            factory,
            orbitInitializer,
            gravityModel ?? new NewtonGravityModel(),
            new SymplecticEulerIntegrator(),
            new MomentumAbsorptionResolver(),
            new BoundaryAbsorber(),
            splitService,
            new WinLoseEvaluator());
    }

    [Fact]
    public void Constructor_InitializesRunningWorldWithSunPlayerAndConfiguredEnemies()
    {
        var config = GameConfig.Default;
        var world = CreateWorldWithSeed(config);

        Assert.Equal(GameStatus.Running, world.Status);
        AssertNear.Equal(config.UniverseRadius, world.UniverseRadius);
        AssertNear.Equal(config.WinRadius, world.WinRadius);
        Assert.Equal(config.EnemyCount + 2, world.Orbs.Count);
        Assert.Equal(OrbKind.Sun, world.Sun.Kind);
        Assert.Equal(OrbKind.Player, world.Player.Kind);
        Assert.Equal(world.Orbs.Count, world.Orbs.Select(o => o.Id).Distinct().Count());

        var enemies = world.Orbs.Where(o => o.Kind == OrbKind.Enemy).ToList();
        Assert.Equal(config.EnemyCount, enemies.Count);
        Assert.All(enemies, e => Assert.True(world.Player.Id < e.Id));
        Assert.Contains(enemies, e => e.Mass < world.Player.Mass);
        Assert.Contains(enemies, e => e.Mass > world.Player.Mass);

        // No initial overlaps between any pair of orbs.
        for (int i = 0; i < world.Orbs.Count; i++)
        {
            for (int j = i + 1; j < world.Orbs.Count; j++)
            {
                float radiusSum = world.Orbs[i].Radius + world.Orbs[j].Radius;
                float distSq = Geometry.DistanceSquared(world.Orbs[i].PositionXY, world.Orbs[j].PositionXY);
                Assert.True(distSq > radiusSum * radiusSum,
                    $"Initial orbs {world.Orbs[i].Id} and {world.Orbs[j].Id} overlap.");
            }
        }
    }

    [Fact]
    public void Constructor_InvalidConfig_ThrowsArgumentException()
    {
        var invalid = GameConfig.Default with { WinRadius = 500f };
        Assert.Throws<ArgumentException>(() => new GameWorld(invalid));
    }

    [Fact]
    public void Constructor_NullDependencies_ThrowArgumentNullException()
    {
        var config = GameConfig.Default;
        var init = new CircularOrbitInitializer();
        var factory = new OrbFactory(init);
        var gravity = new NewtonGravityModel();
        var integrator = new SymplecticEulerIntegrator();
        var collision = new MomentumAbsorptionResolver();
        var boundary = new BoundaryAbsorber();
        var split = new SplitService(factory);
        var evaluator = new WinLoseEvaluator();

        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(null!, factory, init, gravity, integrator, collision, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, null!, init, gravity, integrator, collision, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, null!, gravity, integrator, collision, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, null!, integrator, collision, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, gravity, null!, collision, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, gravity, integrator, null!, boundary, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, gravity, integrator, collision, null!, split, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, gravity, integrator, collision, boundary, null!, evaluator));
        Assert.Throws<ArgumentNullException>(() =>
            new GameWorld(config, factory, init, gravity, integrator, collision, boundary, split, null!));
    }

    [Fact]
    public void Reset_IsDeterministic_AndRestoresInitialState()
    {
        var world = CreateWorldWithSeed();
        var snapshot = world.Orbs
            .Select(o => (o.Id, o.Kind, o.PositionXY, o.VelocityXY, o.Mass))
            .ToList();

        for (int i = 0; i < 10; i++)
        {
            world.Step(world.Config.FixedDeltaSeconds);
        }

        Assert.True(world.RequestSplit(new Vector2(1f, 0f)).Success);
        Assert.NotEqual(snapshot.Count, world.Orbs.Count);

        world.Reset();

        Assert.Equal(GameStatus.Running, world.Status);
        Assert.Equal(snapshot.Count, world.Orbs.Count);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var expected = snapshot[i];
            var actual = world.Orbs[i];
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Kind, actual.Kind);
            AssertNear.Equal(expected.PositionXY, actual.PositionXY);
            AssertNear.Equal(expected.VelocityXY, actual.VelocityXY);
            AssertNear.Equal(expected.Mass, actual.Mass);
        }

        // Cooldown is cleared by Reset.
        Assert.True(world.RequestSplit(new Vector2(0f, 1f)).Success);
    }

    [Fact]
    public void Step_AdvancesDynamicOrbsWhileKeepingSunStatic()
    {
        var world = CreateWorldWithSeed();
        Vector2 initialPlayerPos = world.Player.PositionXY;

        world.Step(world.Config.FixedDeltaSeconds);

        AssertNear.Equal(Vector2.Zero, world.Sun.PositionXY);
        AssertNear.Equal(Vector2.Zero, world.Sun.VelocityXY);
        Assert.NotEqual(initialPlayerPos, world.Player.PositionXY);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.01f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Step_InvalidDeltaSeconds_ThrowsArgumentOutOfRangeException(float dt)
    {
        var world = CreateWorldWithSeed();
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Step(dt));
    }

    [Fact]
    public void Step_WhenPlayerAbsorbsEnemy_RaisesOrbAbsorbedAndRemovesEnemyFromOrbs()
    {
        var config = GameConfig.Default;
        var init = new CircularOrbitInitializer();
        var innerFactory = new OrbFactory(init);
        var world = new GameWorld(
            config,
            new OverlappingEnemyFactory(innerFactory),
            init,
            new ZeroGravityModel(),
            new SymplecticEulerIntegrator(),
            new MomentumAbsorptionResolver(),
            new BoundaryAbsorber(),
            new SplitService(innerFactory),
            new WinLoseEvaluator());

        var absorbedEvents = new List<OrbAbsorbedEventArgs>();
        world.OrbAbsorbed += (_, e) => absorbedEvents.Add(e);
        int initialCount = world.Orbs.Count;

        world.Step(config.FixedDeltaSeconds);

        Assert.Single(absorbedEvents);
        Assert.Equal(world.Player.Id, absorbedEvents[0].AbsorberId);
        Assert.Equal(initialCount - 1, world.Orbs.Count);
        Assert.True(world.Player.Mass > config.PlayerInitialMass);
    }

    [Fact]
    public void Step_WhenPlayerReachesWinRadius_TransitionsToWonAndFiresGameEndedOnce()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float exactWinMass = density * MathF.PI * winRadius * winRadius;
        var config = GameConfig.Default with
        {
            Density = density,
            WinRadius = winRadius,
            SunMass = 1000f,
            PlayerInitialMass = exactWinMass,
            EnemyCount = 2,
            EnemyMassMin = 50f,
            EnemyMassMax = 800f,
            EnemyOrbitRadiusMin = 100f,
            EnemyOrbitRadiusMax = 300f,
            PlayerInitialOrbitRadius = 200f
        };

        var world = CreateWorldWithSeed(config);
        var endedEvents = new List<GameEndedEventArgs>();
        world.GameEnded += (_, e) => endedEvents.Add(e);

        world.Step(config.FixedDeltaSeconds);
        Assert.Equal(GameStatus.Won, world.Status);
        Assert.Single(endedEvents);
        Assert.Equal(GameStatus.Won, endedEvents[0].Status);

        // Subsequent Step must be a no-op and must not re-fire GameEnded.
        Vector2 frozenPos = world.Player.PositionXY;
        world.Step(config.FixedDeltaSeconds);
        Assert.Single(endedEvents);
        AssertNear.Equal(frozenPos, world.Player.PositionXY);
    }

    [Fact]
    public void Step_WhenPlayerHitsBoundary_TransitionsToLostAndFiresGameEndedOnce()
    {
        var config = GameConfig.Default;
        var world = CreateInjectedWorld(
            config,
            playerCreator: cfg => new Orb(
                1, OrbKind.Player, cfg.Density, cfg.PlayerInitialMass,
                new Vector2(cfg.UniverseRadius - 1f, 0f), Vector2.Zero),
            gravityModel: new ZeroGravityModel());

        var endedEvents = new List<GameEndedEventArgs>();
        world.GameEnded += (_, e) => endedEvents.Add(e);

        world.Step(config.FixedDeltaSeconds);
        Assert.Equal(GameStatus.Lost, world.Status);
        Assert.Single(endedEvents);
        Assert.Equal(GameStatus.Lost, endedEvents[0].Status);
        Assert.DoesNotContain(world.Orbs, o => o.Id == world.Player.Id);

        world.Step(config.FixedDeltaSeconds);
        Assert.Single(endedEvents);
    }

    [Fact]
    public void Step_WhenPlayerTouchesSunWhileAtWinRadius_LostTakesPriority()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float winMass = density * MathF.PI * winRadius * winRadius;
        var config = GameConfig.Default with
        {
            Density = density,
            WinRadius = winRadius,
            SunMass = 1000f,
            PlayerInitialMass = winMass * 1.1f,
            EnemyCount = 2,
            EnemyMassMin = 50f,
            EnemyMassMax = 800f,
            EnemyOrbitRadiusMin = 100f,
            EnemyOrbitRadiusMax = 300f,
            PlayerInitialOrbitRadius = 200f
        };

        var world = CreateInjectedWorld(
            config,
            playerCreator: cfg => new Orb(
                1, OrbKind.Player, cfg.Density, cfg.PlayerInitialMass,
                Vector2.Zero, Vector2.Zero),
            gravityModel: new ZeroGravityModel());

        var endedEvents = new List<GameEndedEventArgs>();
        world.GameEnded += (_, e) => endedEvents.Add(e);

        world.Step(config.FixedDeltaSeconds);

        Assert.Equal(GameStatus.Lost, world.Status);
        Assert.Single(endedEvents);
        Assert.Equal(GameStatus.Lost, endedEvents[0].Status);
    }

    [Fact]
    public void RequestSplit_ValidDirection_UpdatesPlayerAddsEnemyStartsCooldownAndRaisesPlayerSplit()
    {
        var config = GameConfig.Default with { SplitCooldownSeconds = 0.5f };
        var world = CreateWorldWithSeed(config);
        var splitEvents = new List<PlayerSplitEventArgs>();
        world.PlayerSplit += (_, e) => splitEvents.Add(e);

        int initialCount = world.Orbs.Count;
        float initialMass = world.Player.Mass;

        SplitResult result = world.RequestSplit(new Vector2(1f, 0f));

        Assert.True(result.Success);
        Assert.NotNull(result.NewEnemy);
        Assert.Equal(initialCount + 1, world.Orbs.Count);
        Assert.Contains(world.Orbs, o => o.Id == result.NewEnemy!.Id);
        AssertNear.Equal(result.NewPlayerMass, world.Player.Mass);
        AssertNear.Equal(result.NewPlayerVelocity, world.Player.VelocityXY);
        AssertNear.Equal(initialMass, world.Player.Mass + result.NewEnemy!.Mass);
        Assert.Single(splitEvents);
        Assert.Equal(result.NewEnemy.Id, splitEvents[0].NewEnemyId);

        // Immediate second split fails due to cooldown.
        SplitResult blocked = world.RequestSplit(new Vector2(0f, 1f));
        Assert.False(blocked.Success);
        Assert.Single(splitEvents);
    }

    [Fact]
    public void Step_AdvancesCooldown_AllowsSubsequentSplit()
    {
        var config = GameConfig.Default with { SplitCooldownSeconds = 0.05f, FixedDeltaSeconds = 0.01f };
        var world = CreateWorldWithSeed(config);

        Assert.True(world.RequestSplit(new Vector2(1f, 0f)).Success);
        Assert.False(world.RequestSplit(new Vector2(1f, 0f)).Success);

        for (int i = 0; i < 5; i++)
        {
            world.Step(config.FixedDeltaSeconds);
        }

        Assert.True(world.RequestSplit(new Vector2(0f, 1f)).Success);
    }

    [Fact]
    public void RequestSplit_WhenGameEnded_FailsWithoutMutatingWorld()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float winMass = density * MathF.PI * winRadius * winRadius;
        var config = GameConfig.Default with
        {
            Density = density,
            WinRadius = winRadius,
            SunMass = 1000f,
            PlayerInitialMass = winMass,
            EnemyCount = 2,
            EnemyMassMin = 50f,
            EnemyMassMax = 800f,
            EnemyOrbitRadiusMin = 100f,
            EnemyOrbitRadiusMax = 300f,
            PlayerInitialOrbitRadius = 200f
        };

        var world = CreateWorldWithSeed(config);
        world.Step(config.FixedDeltaSeconds);
        Assert.Equal(GameStatus.Won, world.Status);

        int countAfterEnd = world.Orbs.Count;
        SplitResult result = world.RequestSplit(new Vector2(1f, 0f));

        Assert.False(result.Success);
        Assert.Equal(countAfterEnd, world.Orbs.Count);
    }

    [Fact]
    public void RequestSplit_InvalidDirection_FailsWithoutStartingCooldownOrRaisingEvent()
    {
        var world = CreateWorldWithSeed();
        var splitEvents = new List<PlayerSplitEventArgs>();
        world.PlayerSplit += (_, e) => splitEvents.Add(e);

        SplitResult invalid = world.RequestSplit(Vector2.Zero);

        Assert.False(invalid.Success);
        Assert.Empty(splitEvents);

        // Cooldown must NOT have started, so an immediate valid split succeeds.
        SplitResult valid = world.RequestSplit(new Vector2(1f, 0f));
        Assert.True(valid.Success);
        Assert.Single(splitEvents);
    }

    [Fact]
    public void Reset_WithSingleRingDenseConfig_PlacesAllEnemiesWithoutOverlap()
    {
        var config = GameConfig.Default with
        {
            EnemyCount = 16,
            EnemyOrbitRadiusMin = 200f,
            EnemyOrbitRadiusMax = 200f
        };

        var world = new GameWorld(config);

        for (int i = 0; i < world.Orbs.Count; i++)
        {
            for (int j = i + 1; j < world.Orbs.Count; j++)
            {
                float radiusSum = world.Orbs[i].Radius + world.Orbs[j].Radius;
                float distSq = Geometry.DistanceSquared(world.Orbs[i].PositionXY, world.Orbs[j].PositionXY);
                Assert.True(distSq > radiusSum * radiusSum,
                    $"Orbs {world.Orbs[i].Id} and {world.Orbs[j].Id} overlap on dense ring.");
            }
        }
    }

    [Fact]
    public void Reset_WhenAnnulusCannotFitAllOrbs_ThrowsInvalidOperationException()
    {
        var config = GameConfig.Default with
        {
            EnemyCount = 40,
            EnemyMassMin = 5f,
            EnemyMassMax = 700f,
            EnemyOrbitRadiusMin = 100f,
            EnemyOrbitRadiusMax = 100f
        };

        Assert.Throws<InvalidOperationException>(() => new GameWorld(config));
    }

    private sealed class ZeroGravityModel : IGravityModel
    {
        public Vector2 ComputeAcceleration(Orb orb, Orb sun, GameConfig config) => Vector2.Zero;
    }

    private sealed class TestControlledOrbFactory : IOrbFactory
    {
        private readonly IOrbFactory _inner;
        private readonly Func<GameConfig, Orb>? _playerCreator;

        public TestControlledOrbFactory(IOrbFactory inner, Func<GameConfig, Orb>? playerCreator)
        {
            _inner = inner;
            _playerCreator = playerCreator;
        }

        public Orb CreateSun(GameConfig config) => _inner.CreateSun(config);

        public Orb CreatePlayer(GameConfig config) =>
            _playerCreator is not null ? _playerCreator(config) : _inner.CreatePlayer(config);

        public Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass) =>
            _inner.CreateEnemy(config, position, velocity, mass);
    }

    private sealed class OverlappingEnemyFactory : IOrbFactory
    {
        private readonly IOrbFactory _inner;
        private Vector2 _playerPosition;
        private bool _spawnedOverlappingEnemy;

        public OverlappingEnemyFactory(IOrbFactory inner)
        {
            _inner = inner;
        }

        public Orb CreateSun(GameConfig config) => _inner.CreateSun(config);

        public Orb CreatePlayer(GameConfig config)
        {
            Orb player = _inner.CreatePlayer(config);
            player.VelocityXY = Vector2.Zero;
            _playerPosition = player.PositionXY;
            return player;
        }

        public Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass)
        {
            if (!_spawnedOverlappingEnemy)
            {
                _spawnedOverlappingEnemy = true;
                return _inner.CreateEnemy(config, _playerPosition, Vector2.Zero, 5f);
            }

            return _inner.CreateEnemy(config, position, velocity, mass);
        }
    }
}
