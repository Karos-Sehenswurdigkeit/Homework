using Osmos.Core.Game;
using Osmos.Core.Models;
using Xunit;

namespace Osmos.Tests.Contract;

public class DefaultConfigContractTests
{
    private static float MassFromRadius(float radius, float density) =>
        density * MathF.PI * radius * radius;

    private static float RadiusFromMass(float mass, float density) =>
        MathF.Sqrt(mass / (density * MathF.PI));

    [Fact]
    public void Default_IsPlayable_AccordingToReviewCriteria()
    {
        var cfg = GameConfig.Default;
        cfg.Validate(); // throws if any invariant broken

        var winMass = MassFromRadius(cfg.WinRadius, cfg.Density);
        var absorbable = cfg.EnemyCount * cfg.EnemyMassMax;

        Assert.True(cfg.PlayerInitialMass + absorbable >= winMass * 2f,
            "Win must be reachable with 2x mass margin.");
        Assert.True(cfg.EnemyMassMin < cfg.PlayerInitialMass && cfg.EnemyMassMax > cfg.PlayerInitialMass,
            "Start must contain both purple (< player) and red (> player) enemies.");
        Assert.True(RadiusFromMass(cfg.SunMass, cfg.Density) > cfg.WinRadius,
            "Sun must be larger than win radius.");
    }

    [Fact]
    public void Default_AcrossManySeeds_HasEarlyFoodNoMassWallAndEnoughTotalMass()
    {
        var baseCfg = GameConfig.Default;
        float winMass = MassFromRadius(baseCfg.WinRadius, baseCfg.Density);
        int expectedMinSmall = Math.Min(
            baseCfg.EnemyCount - 1,
            Math.Max(1, (int)MathF.Ceiling(baseCfg.EnemyCount * 0.6f)));

        for (int seed = 0; seed < 50; seed++)
        {
            var world = new GameWorld(baseCfg with { RngSeed = seed });
            var enemies = world.Orbs.Where(o => o.Kind == OrbKind.Enemy).ToList();
            float totalDynamicMass = world.Player.Mass + enemies.Sum(o => o.Mass);
            int smallCount = enemies.Count(e => e.Mass < world.Player.Mass);

            Assert.True(smallCount >= expectedMinSmall,
                $"Seed {seed}: expected at least {expectedMinSmall} smaller enemies, got {smallCount}.");
            Assert.True(totalDynamicMass >= winMass * 1.25f,
                $"Seed {seed}: total dynamic mass {totalDynamicMass:F1} is too close to win mass {winMass:F1}.");

            float nearestSmallDistance = enemies
                .Where(e => e.Mass <= baseCfg.PlayerInitialMass * 0.85f)
                .Min(e => System.Numerics.Vector2.Distance(e.PositionXY, world.Player.PositionXY));
            Assert.True(nearestSmallDistance <= 160f,
                $"Seed {seed}: nearest clearly smaller enemy is too far ({nearestSmallDistance:F1} units).");

            float reachableMass = world.Player.Mass;
            foreach (float enemyMass in enemies.Select(e => e.Mass).OrderBy(m => m))
            {
                if (reachableMass >= winMass)
                {
                    break;
                }

                Assert.True(enemyMass <= reachableMass,
                    $"Seed {seed}: mass wall at enemy {enemyMass:F1} while player mass is {reachableMass:F1}.");
                reachableMass += enemyMass;
            }

            Assert.True(reachableMass >= winMass,
                $"Seed {seed}: player could only reach {reachableMass:F1} < win mass {winMass:F1}.");
        }
    }
}
