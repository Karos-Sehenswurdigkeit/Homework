using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

/// <summary>
/// Computes a player split toward a world-space direction with conservation of momentum.
/// Does not mutate the player orb or add the spawned enemy to the world.
/// </summary>
public sealed class SplitService : ISplitService
{
    private const float DirectionEpsilon = 1e-6f;
    private const float MinSpawnGap = 0.1f;
    private const float SpawnGapRadiusRatio = 0.05f;
    private readonly IOrbFactory _factory;

    public SplitService(IOrbFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    public SplitResult TrySplit(Orb player, Vector2 worldDirection, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(config);

        if (player.IsRemoved)
        {
            return SplitResult.Fail("Player orb is already removed.");
        }

        if (player.IsStatic || player.Kind != OrbKind.Player)
        {
            return SplitResult.Fail("Only an active player orb can split.");
        }

        if (!Orb.IsFinite(worldDirection))
        {
            return SplitResult.Fail("Split direction must be finite.");
        }

        if (!Geometry.TryNormalize(worldDirection, DirectionEpsilon, out Vector2 direction))
        {
            return SplitResult.Fail("Split direction is too small to normalize.");
        }

        if (!float.IsFinite(config.SplitFraction) || config.SplitFraction <= 0f || config.SplitFraction >= 0.5f)
        {
            return SplitResult.Fail("Invalid split fraction.");
        }

        if (!float.IsFinite(config.SplitEjectionSpeed) || config.SplitEjectionSpeed <= 0f)
        {
            return SplitResult.Fail("Invalid split ejection speed.");
        }

        float ejectedMass = player.Mass * config.SplitFraction;
        float newPlayerMass = player.Mass - ejectedMass;

        if (newPlayerMass < config.SplitMinPlayerMass || newPlayerMass < Orb.MinMass)
        {
            return SplitResult.Fail("Player mass would fall below the minimum allowed mass.");
        }

        if (ejectedMass < Orb.MinMass)
        {
            return SplitResult.Fail("Ejected mass is below the minimum orb mass.");
        }

        float newPlayerRadius = ComputeRadius(newPlayerMass, player.Density);
        float ejectedRadius = ComputeRadius(ejectedMass, config.Density);
        float spawnGap = MathF.Max(MinSpawnGap, (newPlayerRadius + ejectedRadius) * SpawnGapRadiusRatio);
        Vector2 spawnPosition = player.PositionXY + (direction * (newPlayerRadius + ejectedRadius + spawnGap));

        // Conservation of momentum: m_new * v_new + m_e * (v_old + u * d) = m_old * v_old
        Vector2 enemyVelocity = player.VelocityXY + (direction * config.SplitEjectionSpeed);
        Vector2 newPlayerVelocity = player.VelocityXY - (direction * (config.SplitEjectionSpeed * (ejectedMass / newPlayerMass)));

        if (!Orb.IsFinite(spawnPosition) || !Orb.IsFinite(enemyVelocity) || !Orb.IsFinite(newPlayerVelocity))
        {
            return SplitResult.Fail("Computed split state is not finite.");
        }

        Orb newEnemy = _factory.CreateEnemy(config, spawnPosition, enemyVelocity, ejectedMass);
        return SplitResult.Ok(newEnemy, newPlayerMass, newPlayerVelocity);
    }

    private static float ComputeRadius(float mass, float density)
    {
        return MathF.Sqrt(mass / (density * MathF.PI));
    }
}
