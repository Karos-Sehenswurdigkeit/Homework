using Osmos.Core.Models;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Models;

public class OsmosConfigTests
{
    [Fact]
    public void Default_Validates() => OsmosConfig.Default.Validate();

    [Fact]
    public void Demo_Validates() => OsmosConfig.Demo.Validate();

    [Fact]
    public void SmallTestConfig_Validates() => TestConfigBuilder.Small().Validate();

    [Fact]
    public void Default_WinIsMathematicallyReachable_WithMargin()
    {
        var cfg = OsmosConfig.Default;
        var required = Orb.MassFromRadius(cfg.WinRadius, cfg.Density);
        var maxTotal = cfg.PlayerInitialMass + cfg.EnemyCount * cfg.EnemyMassMax;
        Assert.True(maxTotal >= required * 2f,
            $"Win unreachable: maxTotal={maxTotal}, required={required}");
    }

    [Fact]
    public void Default_HasPurpleAndRedEnemiesAtStart()
    {
        var cfg = OsmosConfig.Default;
        Assert.True(cfg.SmallEnemyCount > 0);
        Assert.True(cfg.LargeEnemyCount > 0);
        Assert.True(cfg.EnemyMassMin < cfg.PlayerInitialMass, "no purple enemy possible");
        Assert.True(cfg.EnemyMassMax > cfg.PlayerInitialMass, "no red enemy possible");
    }

    [Fact]
    public void Default_SunIsLargerThanWinRadius()
    {
        var cfg = OsmosConfig.Default;
        var sunRadius = Orb.RadiusFromMass(cfg.SunMass, cfg.Density);
        Assert.True(sunRadius > cfg.WinRadius);
    }

    [Fact]
    public void Default_InitialOrbitsDoNotOverlapSunOrBoundary()
    {
        var cfg = OsmosConfig.Default;
        var sunRadius = Orb.RadiusFromMass(cfg.SunMass, cfg.Density);
        var playerRadius = Orb.RadiusFromMass(cfg.PlayerInitialMass, cfg.Density);
        var maxEnemyRadius = Orb.RadiusFromMass(cfg.EnemyMassMax, cfg.Density);

        Assert.True(cfg.PlayerInitialOrbitRadius > sunRadius + playerRadius);
        Assert.True(cfg.PlayerInitialOrbitRadius + playerRadius < cfg.UniverseRadius);
        Assert.True(cfg.EnemyOrbitRadiusMin > sunRadius + maxEnemyRadius);
        Assert.True(cfg.EnemyOrbitRadiusMax + maxEnemyRadius < cfg.UniverseRadius);
    }

    [Fact]
    public void Validate_Throws_WhenWinUnreachable()
    {
        var bad = OsmosConfig.Default with { WinRadius = 500f };
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenNoRedEnemyPossible()
    {
        var bad = OsmosConfig.Default with { EnemyMassMax = 100f }; // < player 320
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenNoPurpleEnemyPossible()
    {
        var bad = OsmosConfig.Default with { EnemyMassMin = 500f }; // > player 320
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenSplitFractionOutOfRange()
    {
        Assert.Throws<ArgumentException>(() =>
            (OsmosConfig.Default with { SplitFraction = 0f }).Validate());
        Assert.Throws<ArgumentException>(() =>
            (OsmosConfig.Default with { SplitFraction = 0.5f }).Validate());
    }

    [Fact]
    public void Validate_Throws_WhenSunRadiusNotBiggerThanWinRadius()
    {
        var bad = OsmosConfig.Default with { SunMass = 100f, WinRadius = 35f };
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Default_EqualMassTieRule_IsLowerIdAbsorbs()
    {
        Assert.Equal(EqualMassTieRule.LowerIdAbsorbs, OsmosConfig.Default.EqualMassTieRule);
    }
}
