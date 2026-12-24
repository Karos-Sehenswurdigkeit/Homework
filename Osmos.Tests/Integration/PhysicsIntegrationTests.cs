using System.Numerics;
using Osmos.Core.Interaction;
using Osmos.Core.Models;
using Osmos.Core.Motion;
using Osmos.Tests.Interaction;
using Xunit;

namespace Osmos.Tests.Integration;

/// <summary>
/// Tests the interaction between real Motion and Interaction services.
/// This is a test harness, not the production GameWorld.
/// </summary>
public sealed class PhysicsIntegrationTests
{
    private readonly IGravityModel _gravity = new NewtonGravityModel();
    private readonly IOrbitInitializer _initializer = new CircularOrbitInitializer();
    private readonly SymplecticEulerIntegrator _integrator = new();
    private readonly ICollisionResolver _collisions = new MomentumAbsorptionResolver();
    private readonly IBoundaryRule _boundary = new BoundaryAbsorber();

    private static GameConfig CreateConfig() => new()
    {
        UniverseRadius = 1000f,
        WinRadius = 35f,
        Density = 1f,
        GravitationalConstant = 50f,
        SunMass = 10000f,
        MinGravityDistance = 1f,
        PlayerInitialMass = 20f,
        PlayerInitialOrbitRadius = 200f,
        EnemyMassMin = 1f,
        EnemyMassMax = 100f,
        EnemyOrbitRadiusMin = 100f,
        EnemyOrbitRadiusMax = 400f,
        SplitFraction = 0.25f,
        SplitMinPlayerMass = 5f,
        SplitEjectionSpeed = 80f,
        FixedDeltaSeconds = 0.01f,
        EqualMassTieRule = EqualMassTieRule.LowerIdAbsorbs
    };

    private void InitializeOrbit(Orb orb, Orb sun, GameConfig config)
    {
        orb.VelocityXY = _initializer.ComputeCircularVelocity(orb, sun, config);
    }

    private void AdvanceMotion(IList<Orb> orbs, Orb sun, GameConfig config)
    {
        // The Sun is fixed and is the only gravity source, so individual
        // motion updates do not depend on the update order of dynamic orbs.
        foreach (Orb orb in orbs)
        {
            Vector2 acceleration = _gravity.ComputeAcceleration(orb, sun, config);
            _integrator.Integrate(orb, acceleration, config.FixedDeltaSeconds);
        }
    }

    [Fact]
    public void MotionThenCollision_PlayerReachesSunAndSunRemainsInvariant()
    {
        GameConfig config = CreateConfig();
        var factory = new TestOrbFactory();
        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config, Vector2.Zero, new Vector2(-5f, 0f));
        player.PositionXY = new Vector2(sun.Radius + player.Radius + 0.02f, 0f);
        var orbs = new List<Orb> { sun, player };

        float sunMass = sun.Mass;
        float sunRadius = sun.Radius;
        Assert.False(Geometry.IsOverlapping(player, sun));

        AdvanceMotion(orbs, sun, config);
        Assert.True(Geometry.IsOverlapping(player, sun));

        AbsorptionEvent absorption = Assert.Single(_collisions.Resolve(orbs, config));

        Assert.Equal(sun.Id, absorption.AbsorberId);
        Assert.Equal(player.Id, absorption.AbsorbedId);
        Assert.True(player.IsRemoved);
        Assert.False(sun.IsRemoved);
        Assert.Equal(sunMass, sun.Mass);
        Assert.Equal(sunRadius, sun.Radius);
        Assert.Equal(Vector2.Zero, sun.PositionXY);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
        Assert.Empty(_boundary.Apply(orbs, config.UniverseRadius));
    }

    [Fact]
    public void MotionThenBoundary_EnemyReachingBoundaryIsRemoved()
    {
        GameConfig config = CreateConfig();
        var factory = new TestOrbFactory();
        Orb sun = factory.CreateSun(config);
        Orb enemy = factory.CreateEnemy(config, Vector2.Zero, new Vector2(10f, 0f), 10f);
        enemy.PositionXY = new Vector2(config.UniverseRadius - enemy.Radius - 0.02f, 0f);
        var orbs = new List<Orb> { sun, enemy };

        Assert.False(Geometry.IsOutside(enemy, config.UniverseRadius));

        AdvanceMotion(orbs, sun, config);
        Assert.Empty(_collisions.Resolve(orbs, config));
        Assert.True(Geometry.IsOutside(enemy, config.UniverseRadius));

        BoundaryEvent boundaryEvent = Assert.Single(_boundary.Apply(orbs, config.UniverseRadius));

        Assert.Equal(enemy.Id, boundaryEvent.OrbId);
        Assert.Equal(OrbKind.Enemy, boundaryEvent.Kind);
        Assert.True(enemy.IsRemoved);
        Assert.False(sun.IsRemoved);
    }

    [Fact]
    public void MotionThenAbsorption_ConservesMassAndPostMotionMomentum()
    {
        GameConfig config = CreateConfig();
        var factory = new TestOrbFactory();
        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config, new Vector2(200f, 0f), new Vector2(10f, 0f));
        Orb enemy = factory.CreateEnemy(config, Vector2.Zero, new Vector2(-10f, 0f), 5f);
        enemy.PositionXY = player.PositionXY +
            new Vector2(player.Radius + enemy.Radius + 0.05f, 0f);
        var orbs = new List<Orb> { sun, player, enemy };

        Assert.False(Geometry.IsOverlapping(player, enemy));

        AdvanceMotion(orbs, sun, config);
        Assert.True(Geometry.IsOverlapping(player, enemy));

        // Gravity is external; measure momentum immediately before absorption,
        // not before motion, to isolate the conservation law being tested.
        float combinedMass = player.Mass + enemy.Mass;
        Vector2 momentumBeforeAbsorption =
            player.Mass * player.VelocityXY + enemy.Mass * enemy.VelocityXY;

        AbsorptionEvent absorption = Assert.Single(_collisions.Resolve(orbs, config));

        Assert.Equal(player.Id, absorption.AbsorberId);
        Assert.Equal(enemy.Id, absorption.AbsorbedId);
        Assert.False(player.IsRemoved);
        Assert.True(enemy.IsRemoved);
        TestAssertions.Close(combinedMass, player.Mass);
        TestAssertions.Close(momentumBeforeAbsorption, player.Mass * player.VelocityXY, 1e-3f);
        Assert.Empty(_boundary.Apply(orbs, config.UniverseRadius));
    }

    [Fact]
    public void SplitThenMotion_EjectedEnemySeparatesWithoutImmediateReabsorption()
    {
        GameConfig config = CreateConfig();
        var factory = new TestOrbFactory();
        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config,
            new Vector2(config.PlayerInitialOrbitRadius, 0f), Vector2.Zero);
        InitializeOrbit(player, sun, config);
        float massBeforeSplit = player.Mass;
        Vector2 momentumBeforeSplit = player.Mass * player.VelocityXY;

        var split = new SplitService(factory);
        SplitResult result = split.TrySplit(player, Vector2.UnitX, config);
        Assert.True(result.Success);
        Assert.NotNull(result.NewEnemy);
        Orb enemy = result.NewEnemy!;

        // Mirror the documented caller responsibility without implementing GameWorld.
        player.SetMass(result.NewPlayerMass);
        player.VelocityXY = result.NewPlayerVelocity;
        var orbs = new List<Orb> { sun, player, enemy };

        TestAssertions.Close(massBeforeSplit, player.Mass + enemy.Mass);
        TestAssertions.Close(momentumBeforeSplit,
            player.Mass * player.VelocityXY + enemy.Mass * enemy.VelocityXY, 1e-3f);
        Assert.False(Geometry.IsOverlapping(player, enemy));
        float initialDistance = Vector2.Distance(player.PositionXY, enemy.PositionXY);

        AdvanceMotion(orbs, sun, config);

        Assert.Empty(_collisions.Resolve(orbs, config));
        Assert.Empty(_boundary.Apply(orbs, config.UniverseRadius));
        Assert.False(player.IsRemoved);
        Assert.False(enemy.IsRemoved);
        Assert.Equal(OrbKind.Enemy, enemy.Kind);
        Assert.True(enemy.Id > player.Id);
        Assert.True(Vector2.Distance(player.PositionXY, enemy.PositionXY) > initialDistance);
    }

    [Fact]
    public void SeveralSeparatedOrbits_RemainActiveAndApproximatelyCircularThroughPipeline()
    {
        GameConfig config = CreateConfig();
        var factory = new TestOrbFactory();
        Orb sun = factory.CreateSun(config);
        Orb player = factory.CreatePlayer(config, new Vector2(200f, 0f), Vector2.Zero);
        Orb enemy = factory.CreateEnemy(config, new Vector2(400f, 0f), Vector2.Zero, 10f);
        InitializeOrbit(player, sun, config);
        InitializeOrbit(enemy, sun, config);

        var orbs = new List<Orb> { sun, player, enemy };
        float playerInitialMass = player.Mass;
        float enemyInitialMass = enemy.Mass;

        // Ten simulated seconds using the same fixed motion -> collision -> boundary flow.
        for (int i = 0; i < 1000; i++)
        {
            AdvanceMotion(orbs, sun, config);
            Assert.Empty(_collisions.Resolve(orbs, config));
            Assert.Empty(_boundary.Apply(orbs, config.UniverseRadius));
            Assert.InRange(Vector2.Distance(player.PositionXY, sun.PositionXY), 198f, 202f);
            Assert.InRange(Vector2.Distance(enemy.PositionXY, sun.PositionXY), 396f, 404f);
        }

        Assert.All(orbs, orb => Assert.False(orb.IsRemoved));
        Assert.Equal(playerInitialMass, player.Mass);
        Assert.Equal(enemyInitialMass, enemy.Mass);
        Assert.Equal(config.SunMass, sun.Mass);
        Assert.Equal(Vector2.Zero, sun.PositionXY);
        Assert.Equal(Vector2.Zero, sun.VelocityXY);
    }
}
