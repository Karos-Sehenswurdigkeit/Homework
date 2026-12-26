using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

public interface ISplitService
{
    /// <summary>
    /// Computes split mass, spawn position, enemy velocity and player recoil.
    /// Does NOT mutate player or add the new enemy to the world; GameWorld applies.
    /// Returns Fail(reason) if direction is invalid, or mass constraints fail.
    /// </summary>
    SplitResult TrySplit(Orb player, Vector2 worldDirection, GameConfig config);
}
