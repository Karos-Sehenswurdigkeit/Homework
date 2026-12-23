using Game.Core.Models;
using Xunit;

namespace Game.Tests.Contract;

public class DefaultConfigContractTests
{
    [Fact]
    public void Default_IsPlayable_AccordingToReviewCriteria()
    {
        var cfg = GameConfig.Default;
        cfg.Validate(); // throws if any invariant broken

        var winMass = Orb.MassFromRadius(cfg.WinRadius, cfg.Density);
        var absorbable = cfg.EnemyCount * cfg.EnemyMassMax;

        Assert.True(cfg.PlayerInitialMass + absorbable >= winMass * 2f,
            "Win must be reachable with 2x mass margin.");
        Assert.True(cfg.EnemyMassMin < cfg.PlayerInitialMass && cfg.EnemyMassMax > cfg.PlayerInitialMass,
            "Start must contain both purple (< player) and red (> player) enemies.");
        Assert.True(Orb.RadiusFromMass(cfg.SunMass, cfg.Density) > cfg.WinRadius,
            "Sun must be larger than win radius.");
    }

    [Fact]
    public void Demo_IsPlayable_AndFastEnoughForOneMinuteVideo()
    {
        var cfg = GameConfig.Demo;
        cfg.Validate();

        var winMass = Orb.MassFromRadius(cfg.WinRadius, cfg.Density);
        var absorbable = cfg.EnemyCount * cfg.EnemyMassMax;
        Assert.True(cfg.PlayerInitialMass + absorbable >= winMass * 2f);
        Assert.True(cfg.SplitCooldownSeconds <= 0.5f);
    }
}
