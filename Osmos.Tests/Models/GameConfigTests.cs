using Osmos.Core.Models;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Models;

public class GameConfigTests
{
    private static float MassFromRadius(float radius, float density) =>
        density * MathF.PI * radius * radius;

    private static float RadiusFromMass(float mass, float density) =>
        MathF.Sqrt(mass / (density * MathF.PI));

    [Fact]
    public void Default_Validates() => GameConfig.Default.Validate();

    [Fact]
    public void SmallTestConfig_Validates() => TestConfigBuilder.Small().Validate();

    [Fact]
    public void Default_WinIsMathematicallyReachable_WithMargin()
    {
        var cfg = GameConfig.Default;
        var required = MassFromRadius(cfg.WinRadius, cfg.Density);
        var maxTotal = cfg.PlayerInitialMass + cfg.EnemyCount * cfg.EnemyMassMax;
        Assert.True(maxTotal >= required * 2f,
            $"Win unreachable: maxTotal={maxTotal}, required={required}");
    }

    [Fact]
    public void Default_HasPurpleAndRedEnemiesAtStart()
    {
        var cfg = GameConfig.Default;
        Assert.True(cfg.EnemyCount > 0);
        Assert.True(cfg.EnemyMassMin < cfg.PlayerInitialMass, "no purple enemy possible");
        Assert.True(cfg.EnemyMassMax > cfg.PlayerInitialMass, "no red enemy possible");
    }

    [Fact]
    public void Default_SunIsLargerThanWinRadius()
    {
        var cfg = GameConfig.Default;
        var sunRadius = RadiusFromMass(cfg.SunMass, cfg.Density);
        Assert.True(sunRadius > cfg.WinRadius);
    }

    [Fact]
    public void Default_InitialOrbitsDoNotOverlapSunOrBoundary()
    {
        var cfg = GameConfig.Default;
        var sunRadius = RadiusFromMass(cfg.SunMass, cfg.Density);
        var playerRadius = RadiusFromMass(cfg.PlayerInitialMass, cfg.Density);
        var maxEnemyRadius = RadiusFromMass(cfg.EnemyMassMax, cfg.Density);

        Assert.True(cfg.PlayerInitialOrbitRadius > sunRadius + playerRadius);
        Assert.True(cfg.PlayerInitialOrbitRadius + playerRadius < cfg.UniverseRadius);
        Assert.True(cfg.EnemyOrbitRadiusMin > sunRadius + maxEnemyRadius);
        Assert.True(cfg.EnemyOrbitRadiusMax + maxEnemyRadius < cfg.UniverseRadius);
    }

    [Fact]
    public void Validate_Throws_WhenWinUnreachable()
    {
        var bad = GameConfig.Default with { WinRadius = 500f };
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenNoRedEnemyPossible()
    {
        var bad = GameConfig.Default with { EnemyMassMax = 10f }; // < PlayerInitialMass (20)
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenNoPurpleEnemyPossible()
    {
        var bad = GameConfig.Default with { EnemyMassMin = 500f }; // > PlayerInitialMass (20)
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Validate_Throws_WhenSplitFractionOutOfRange()
    {
        Assert.Throws<ArgumentException>(() =>
            (GameConfig.Default with { SplitFraction = 0f }).Validate());
        Assert.Throws<ArgumentException>(() =>
            (GameConfig.Default with { SplitFraction = 0.5f }).Validate());
    }

    [Fact]
    public void Validate_Throws_WhenSunRadiusNotBiggerThanWinRadius()
    {
        var bad = GameConfig.Default with { SunMass = 100f, WinRadius = 35f };
        Assert.Throws<ArgumentException>(() => bad.Validate());
    }

    [Fact]
    public void Default_EqualMassTieRule_IsLowerIdAbsorbs()
    {
        Assert.Equal(EqualMassTieRule.LowerIdAbsorbs, GameConfig.Default.EqualMassTieRule);
    }
}
