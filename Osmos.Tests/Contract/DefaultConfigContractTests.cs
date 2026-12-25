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
}
