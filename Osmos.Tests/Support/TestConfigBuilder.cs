using Osmos.Core.Models;

namespace Osmos.Tests.Support;

public static class TestConfigBuilder
{
    /// <summary>Small, valid, fast config for unit tests. Always passes Validate().</summary>
    public static OsmosConfig Small() => new()
    {
        UniverseRadius = 100f,
        WinRadius = 3f,
        Density = 1f,
        GravitationalConstant = 1f,
        SunMass = 100f,
        MinGravityDistance = 0.1f,
        PlayerInitialMass = 10f,
        PlayerInitialOrbitRadius = 20f,
        EnemyCount = 4,
        SmallEnemyCount = 2,
        LargeEnemyCount = 2,
        EnemyMassMin = 2f,
        EnemyMassMax = 30f,
        EnemyOrbitRadiusMin = 20f,
        EnemyOrbitRadiusMax = 60f,
        SplitFraction = 0.25f,
        SplitMinPlayerMass = 2f,
        SplitEjectionSpeed = 10f,
        SplitCooldownSeconds = 0.1f,
        FixedDeltaSeconds = 0.01f,
        RngSeed = 1,
        EqualMassTieRule = EqualMassTieRule.LowerIdAbsorbs
    };
    public static OsmosConfig Default() => OsmosConfig.Default;
}
