using System.Numerics;
namespace Osmos.Core.Models;

/// <summary>
/// All tunable constants. No magic numbers in logic.
/// Use GameConfig.Default with { ... } to override in tests or DemoConfig.
/// GameWorld constructor must call Validate().
/// </summary>
public sealed record GameConfig
{
    public float UniverseRadius { get; init; } = 1000f;
    public float WinRadius { get; init; } = 28f;
    public float Density { get; init; } = 1f;
    public float GravitationalConstant { get; init; } = 50f;
    public float SunMass { get; init; } = 10000f;
    public Vector2 SunPosition { get; init; } = Vector2.Zero;
    public float MinGravityDistance { get; init; } = 1f;
    public float PlayerInitialMass { get; init; } = 20f;
    public float PlayerInitialOrbitRadius { get; init; } = 200f;
    public int EnemyCount { get; init; } = 16;
    public float EnemyMassMin { get; init; } = 5f;
    public float EnemyMassMax { get; init; } = 700f;
    public float EnemyOrbitRadiusMin { get; init; } = 100f;
    public float EnemyOrbitRadiusMax { get; init; } = 400f;
    public float SplitFraction { get; init; } = 0.25f;          // 0 < f < 0.5
    public float SplitMinPlayerMass { get; init; } = 5f;         // remaining mass floor
    public float SplitEjectionSpeed { get; init; } = 80f;        // u in v_enemy = v_player + u * d
    public float SplitCooldownSeconds { get; init; } = 0.5f;
    public float FixedDeltaSeconds { get; init; } = 0.01f;
    public int RngSeed { get; init; } = 12345;
    public static GameConfig Default { get; } = new();
    public EqualMassTieRule EqualMassTieRule { get; init; } = EqualMassTieRule.LowerIdAbsorbs;

    public void Validate()
    {
        Require(UniverseRadius > 0f, nameof(UniverseRadius));
        Require(WinRadius > 0f && WinRadius < UniverseRadius, nameof(WinRadius));
        Require(Density > 0f, nameof(Density));
        Require(GravitationalConstant > 0f, nameof(GravitationalConstant));
        Require(SunMass > 0f, nameof(SunMass));
        Require(MinGravityDistance > 0f, nameof(MinGravityDistance));
        Require(PlayerInitialMass > Orb.MinMass, nameof(PlayerInitialMass));
        Require(PlayerInitialOrbitRadius > 0f && PlayerInitialOrbitRadius < UniverseRadius, nameof(PlayerInitialOrbitRadius));
        Require(EnemyCount >= 0, nameof(EnemyCount));
        Require(EnemyMassMin > 0f && EnemyMassMin <= EnemyMassMax, nameof(EnemyMassMin));
        Require(EnemyOrbitRadiusMin > 0f && EnemyOrbitRadiusMin <= EnemyOrbitRadiusMax, nameof(EnemyOrbitRadiusMin));
        Require(EnemyOrbitRadiusMax < UniverseRadius, nameof(EnemyOrbitRadiusMax));
        Require(SplitFraction > 0f && SplitFraction < 0.5f, nameof(SplitFraction));
        Require(SplitMinPlayerMass > 0f, nameof(SplitMinPlayerMass));
        Require(SplitEjectionSpeed > 0f, nameof(SplitEjectionSpeed));
        Require(SplitCooldownSeconds >= 0f, nameof(SplitCooldownSeconds));
        Require(FixedDeltaSeconds > 0f && FixedDeltaSeconds <= 0.1f, nameof(FixedDeltaSeconds));

        float sunRadius = MathF.Sqrt(SunMass / (Density * MathF.PI));
        float playerRadius = MathF.Sqrt(PlayerInitialMass / (Density * MathF.PI));
        float maxEnemyRadius = MathF.Sqrt(EnemyMassMax / (Density * MathF.PI));
        float winMass = Density * MathF.PI * WinRadius * WinRadius;
        float expectedTotalMass = PlayerInitialMass + EnemyCount * (EnemyMassMin + EnemyMassMax) * 0.5f;

        Require(sunRadius > WinRadius, nameof(SunMass));
        Require(EnemyMassMin < PlayerInitialMass, nameof(EnemyMassMin));
        Require(EnemyMassMax > PlayerInitialMass, nameof(EnemyMassMax));
        Require(expectedTotalMass >= winMass * 1.5f, nameof(WinRadius));
        Require(PlayerInitialOrbitRadius > sunRadius + playerRadius && PlayerInitialOrbitRadius + playerRadius < UniverseRadius, nameof(PlayerInitialOrbitRadius));
        Require(EnemyOrbitRadiusMin > sunRadius + maxEnemyRadius, nameof(EnemyOrbitRadiusMin));
        Require(EnemyOrbitRadiusMax + maxEnemyRadius < UniverseRadius, nameof(EnemyOrbitRadiusMax));
    }
    private static void Require(bool condition, string name)
    {
        if (!condition) throw new ArgumentException($"Invalid GameConfig: {name}.");
    }
}
