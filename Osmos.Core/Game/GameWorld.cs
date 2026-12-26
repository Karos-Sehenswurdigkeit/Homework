using System.Collections.ObjectModel;
using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Osmos.Core.Motion;

namespace Osmos.Core.Game;

/// <summary>
/// Coordinates the fixed-step simulation loop, initial deterministic spawning,
/// split requests, orb cleanup, win/loss evaluation, and UI-facing events.
/// </summary>
public sealed class GameWorld : IGameSimulation
{
    private const int MaxSpawnAttempts = 64;
    private const float SpawnClearancePadding = 1f;
    private const int MaxFallbackRings = 64;
    private const int MinFallbackAngles = 16;
    private const int MaxFallbackAngles = 128;
    private const float SmallEnemyRatio = 0.6f;
    private const float BridgeEnemyRatio = 0.6f;
    private const float SmallEnemyMaxRatio = 0.85f;
    private const float NearPlayerOrbitHalfSpan = 35f;
    private const float NearPlayerAngleMinRad = 0.17453292f; // 10 degrees
    private const float NearPlayerAngleMaxRad = 0.61086524f; // 35 degrees

    private readonly IOrbFactory _factory;
    private readonly IOrbitInitializer _orbitInitializer;
    private readonly IGravityModel _gravityModel;
    private readonly SymplecticEulerIntegrator _integrator;
    private readonly ICollisionResolver _collisionResolver;
    private readonly IBoundaryRule _boundaryRule;
    private readonly ISplitService _splitService;
    private readonly IWinLoseEvaluator _winLoseEvaluator;

    private readonly List<Orb> _orbs = new();
    private readonly ReadOnlyCollection<Orb> _orbsView;
    private Orb _sun = null!;
    private Orb _player = null!;
    private GameStatus _status;
    private float _splitCooldownRemaining;

    public GameStatus Status => _status;
    public GameConfig Config { get; }
    public IOrbView Player => _player;
    public IOrbView Sun => _sun;
    public IReadOnlyList<IOrbView> Orbs => _orbsView;
    public float UniverseRadius => Config.UniverseRadius;
    public float WinRadius => Config.WinRadius;

    public event EventHandler<GameEndedEventArgs>? GameEnded;
    public event EventHandler<OrbAbsorbedEventArgs>? OrbAbsorbed;
    public event EventHandler<PlayerSplitEventArgs>? PlayerSplit;

    public GameWorld(GameConfig? config = null)
        : this(
            config ?? GameConfig.Default,
            new CircularOrbitInitializer(),
            new NewtonGravityModel(),
            new SymplecticEulerIntegrator(),
            new MomentumAbsorptionResolver(),
            new BoundaryAbsorber(),
            new WinLoseEvaluator())
    {
    }

    private GameWorld(
        GameConfig config,
        IOrbitInitializer orbitInitializer,
        IGravityModel gravityModel,
        SymplecticEulerIntegrator integrator,
        ICollisionResolver collisionResolver,
        IBoundaryRule boundaryRule,
        IWinLoseEvaluator winLoseEvaluator)
        : this(
            config,
            CreateDefaultFactory(orbitInitializer, out var factory),
            orbitInitializer,
            gravityModel,
            integrator,
            collisionResolver,
            boundaryRule,
            new SplitService(factory),
            winLoseEvaluator)
    {
    }

    public GameWorld(
        GameConfig config,
        IOrbFactory factory,
        IOrbitInitializer orbitInitializer,
        IGravityModel gravityModel,
        SymplecticEulerIntegrator integrator,
        ICollisionResolver collisionResolver,
        IBoundaryRule boundaryRule,
        ISplitService splitService,
        IWinLoseEvaluator winLoseEvaluator)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(orbitInitializer);
        ArgumentNullException.ThrowIfNull(gravityModel);
        ArgumentNullException.ThrowIfNull(integrator);
        ArgumentNullException.ThrowIfNull(collisionResolver);
        ArgumentNullException.ThrowIfNull(boundaryRule);
        ArgumentNullException.ThrowIfNull(splitService);
        ArgumentNullException.ThrowIfNull(winLoseEvaluator);

        config.Validate();

        Config = config;
        _factory = factory;
        _orbitInitializer = orbitInitializer;
        _gravityModel = gravityModel;
        _integrator = integrator;
        _collisionResolver = collisionResolver;
        _boundaryRule = boundaryRule;
        _splitService = splitService;
        _winLoseEvaluator = winLoseEvaluator;
        _orbsView = _orbs.AsReadOnly();

        Reset();
    }

    public void Step(float fixedDeltaSeconds)
    {
        if (!float.IsFinite(fixedDeltaSeconds) || fixedDeltaSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(fixedDeltaSeconds), "Time step must be finite and positive.");
        }

        if (_status != GameStatus.Running)
        {
            return;
        }

        _splitCooldownRemaining = MathF.Max(0f, _splitCooldownRemaining - fixedDeltaSeconds);

        // 1. Gravity + symplectic Euler integration (Sun is static and skipped by the integrator).
        for (int i = 0; i < _orbs.Count; i++)
        {
            Orb orb = _orbs[i];
            Vector2 acceleration = _gravityModel.ComputeAcceleration(orb, _sun, Config);
            _integrator.Integrate(orb, acceleration, fixedDeltaSeconds);
        }

        // 2. Pairwise collisions and momentum-conserving absorption.
        IReadOnlyList<AbsorptionEvent> absorptionEvents = _collisionResolver.Resolve(_orbs, Config);

        // 3. Universe boundary removal (Sun exempt).
        _ = _boundaryRule.Apply(_orbs, Config.UniverseRadius);

        // 4. Remove inactive orbs so Orbs only exposes active entities.
        _orbs.RemoveAll(orb => orb.IsRemoved);

        // 5. Notify listeners of absorptions.
        for (int i = 0; i < absorptionEvents.Count; i++)
        {
            AbsorptionEvent evt = absorptionEvents[i];
            OrbAbsorbed?.Invoke(this, new OrbAbsorbedEventArgs(evt.AbsorberId, evt.AbsorbedId));
        }

        // 6. Evaluate end state; Lost takes priority and GameEnded fires only once.
        GameStatus nextStatus = _winLoseEvaluator.Evaluate(_player, Config);
        if (nextStatus != GameStatus.Running)
        {
            _status = nextStatus;
            GameEnded?.Invoke(this, new GameEndedEventArgs(nextStatus));
        }
    }

    public SplitResult RequestSplit(Vector2 worldDirection)
    {
        if (_status != GameStatus.Running)
        {
            return SplitResult.Fail("Game is not running.");
        }

        if (_splitCooldownRemaining > 0f)
        {
            return SplitResult.Fail("Split is on cooldown.");
        }

        SplitResult result = _splitService.TrySplit(_player, worldDirection, Config);
        if (!result.Success || result.NewEnemy is null)
        {
            return result;
        }

        _player.SetMass(result.NewPlayerMass);
        _player.VelocityXY = result.NewPlayerVelocity;
        _orbs.Add(result.NewEnemy);
        _splitCooldownRemaining = Config.SplitCooldownSeconds;

        PlayerSplit?.Invoke(this, new PlayerSplitEventArgs(result.NewEnemy.Id));
        return result;
    }

    public void Reset()
    {
        _orbs.Clear();
        _status = GameStatus.Running;
        _splitCooldownRemaining = 0f;

        if (_factory is OrbFactory orbFactory)
        {
            orbFactory.Reset();
        }

        _sun = _factory.CreateSun(Config);
        _player = _factory.CreatePlayer(Config);
        _orbs.Add(_sun);
        _orbs.Add(_player);

        int smallCount = GetSmallEnemyCount(Config.EnemyCount);
        var rng = new Random(Config.RngSeed);
        for (int i = 0; i < Config.EnemyCount; i++)
        {
            float mass = SampleEnemyMass(rng, i, smallCount);
            float radius = MathF.Sqrt(mass / (Config.Density * MathF.PI));
            bool preferNearPlayer = i < Math.Min(2, smallCount);
            float nearAngleSign = i % 2 == 0 ? 1f : -1f;
            Vector2 position = SampleNonOverlappingPosition(rng, radius, preferNearPlayer, nearAngleSign);

            Orb enemy = _factory.CreateEnemy(Config, position, Vector2.Zero, mass);
            enemy.VelocityXY = _orbitInitializer.ComputeCircularVelocity(enemy, _sun, Config);
            _orbs.Add(enemy);
        }
    }

    private static int GetSmallEnemyCount(int enemyCount) =>
        enemyCount >= 2
            ? Math.Min(enemyCount - 1, Math.Max(1, (int)MathF.Ceiling(enemyCount * SmallEnemyRatio)))
            : enemyCount;

    private float SampleEnemyMass(Random rng, int enemyIndex, int smallCount)
    {
        int enemyCount = Config.EnemyCount;

        // Early-game food: guarantee at least 60% of enemies start clearly smaller than the player.
        if (enemyIndex < smallCount)
        {
            float upper = MathF.Min(Config.EnemyMassMax, Config.PlayerInitialMass * SmallEnemyMaxRatio);
            return SampleRange(rng, Config.EnemyMassMin, MathF.Max(Config.EnemyMassMin, upper));
        }

        int remaining = enemyCount - smallCount;
        int offset = enemyIndex - smallCount;
        float bridgeStart = MathF.Min(Config.EnemyMassMax, MathF.Max(Config.EnemyMassMin, Config.PlayerInitialMass * 1.05f));
        float bridgeEnd = MathF.Max(bridgeStart, Config.EnemyMassMax * 0.6f);
        int bridgeCount = Math.Max(1, (int)MathF.Ceiling(remaining * BridgeEnemyRatio));

        // Mid-game stepping stones: geometric bands from just above player mass to 60% of max mass.
        if (offset < bridgeCount)
        {
            float ratio = MathF.Max(1f, bridgeEnd / bridgeStart);
            float t0 = offset / (float)bridgeCount;
            float t1 = (offset + 1) / (float)bridgeCount;
            float lower = MathF.Min(Config.EnemyMassMax, MathF.Max(Config.EnemyMassMin, bridgeStart * MathF.Pow(ratio, t0)));
            float upper = MathF.Min(Config.EnemyMassMax, MathF.Max(lower, bridgeStart * MathF.Pow(ratio, t1)));
            return SampleRange(rng, lower, upper);
        }

        // Late-game orbs: upper band guarantees comfortable mass headroom above win mass.
        float largeLower = MathF.Min(Config.EnemyMassMax, MathF.Max(bridgeStart, bridgeEnd));
        return SampleRange(rng, largeLower, Config.EnemyMassMax);
    }

    private Vector2 SampleNonOverlappingPosition(
        Random rng,
        float candidateRadius,
        bool preferNearPlayer,
        float nearAngleSign)
    {
        if (preferNearPlayer)
        {
            float playerOrbitRadius = _player.PositionXY.Length();
            float playerAngle = MathF.Atan2(_player.PositionXY.Y, _player.PositionXY.X);
            float nearMinOrbit = MathF.Max(Config.EnemyOrbitRadiusMin, playerOrbitRadius - NearPlayerOrbitHalfSpan);
            float nearMaxOrbit = MathF.Min(Config.EnemyOrbitRadiusMax, playerOrbitRadius + NearPlayerOrbitHalfSpan);

            if (nearMinOrbit <= nearMaxOrbit)
            {
                for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
                {
                    float orbitRadius = SampleRange(rng, nearMinOrbit, nearMaxOrbit);
                    float angleOffset = SampleRange(rng, NearPlayerAngleMinRad, NearPlayerAngleMaxRad) * nearAngleSign;
                    float angle = playerAngle + angleOffset;
                    var candidate = new Vector2(orbitRadius * MathF.Cos(angle), orbitRadius * MathF.Sin(angle));

                    if (!HasOverlap(candidate, candidateRadius, SpawnClearancePadding))
                    {
                        return candidate;
                    }
                }
            }
        }

        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            float orbitRadius = SampleRange(rng, Config.EnemyOrbitRadiusMin, Config.EnemyOrbitRadiusMax);
            float angle = SampleRange(rng, 0f, MathF.Tau);
            var candidate = new Vector2(orbitRadius * MathF.Cos(angle), orbitRadius * MathF.Sin(angle));

            if (!HasOverlap(candidate, candidateRadius, SpawnClearancePadding))
            {
                return candidate;
            }
        }

        if (TryFindPositionInGrid(candidateRadius, SpawnClearancePadding, out Vector2 paddedPosition))
        {
            return paddedPosition;
        }

        if (TryFindPositionInGrid(candidateRadius, 0f, out Vector2 tightPosition))
        {
            return tightPosition;
        }

        throw new InvalidOperationException(
            $"Unable to place enemy orb (radius {candidateRadius:F2}) without overlapping existing orbs.");
    }

    private bool TryFindPositionInGrid(float candidateRadius, float padding, out Vector2 position)
    {
        float minOrbit = Config.EnemyOrbitRadiusMin;
        float maxOrbit = Config.EnemyOrbitRadiusMax;
        float span = maxOrbit - minOrbit;
        float spacing = MathF.Max(1f, candidateRadius + padding);
        int ringCount = span <= 0f
            ? 1
            : Math.Clamp((int)MathF.Ceiling(span / spacing) + 1, 2, MaxFallbackRings);

        for (int ring = 0; ring < ringCount; ring++)
        {
            float t = ringCount == 1 ? 0f : ring / (float)(ringCount - 1);
            float orbitRadius = minOrbit + span * t;
            int angleCount = Math.Clamp(
                (int)MathF.Ceiling(MathF.Tau * orbitRadius / spacing),
                MinFallbackAngles,
                MaxFallbackAngles);

            for (int a = 0; a < angleCount; a++)
            {
                float angle = MathF.Tau * a / angleCount;
                var candidate = new Vector2(orbitRadius * MathF.Cos(angle), orbitRadius * MathF.Sin(angle));

                if (!HasOverlap(candidate, candidateRadius, padding))
                {
                    position = candidate;
                    return true;
                }
            }
        }

        position = Vector2.Zero;
        return false;
    }

    private bool HasOverlap(Vector2 candidate, float candidateRadius, float padding)
    {
        for (int i = 0; i < _orbs.Count; i++)
        {
            Orb existing = _orbs[i];
            float minDistance = existing.Radius + candidateRadius + padding;
            if (Geometry.DistanceSquared(candidate, existing.PositionXY) <= minDistance * minDistance)
            {
                return true;
            }
        }

        return false;
    }

    private static float SampleRange(Random rng, float min, float max)
    {
        if (max <= min)
        {
            return min;
        }

        return min + (float)rng.NextDouble() * (max - min);
    }

    private static IOrbFactory CreateDefaultFactory(IOrbitInitializer orbitInitializer, out IOrbFactory factory)
    {
        factory = new OrbFactory(orbitInitializer);
        return factory;
    }
}
