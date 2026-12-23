using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Game;

public interface IOrbFactory
{
    Orb CreateSun(GameConfig config);
    Orb CreatePlayer(GameConfig config, Vector2 position, Vector2 velocity);
    Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass);

    /// <summary>Resets the deterministic Id counter; called from GameWorld.Reset.</summary>
    void Reset();
}
