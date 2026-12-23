using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Game;

public interface IOrbFactory
{
    Orb CreatePlayer(GameConfig config);
    Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass);
    Orb CreateSun(GameConfig config);
}
