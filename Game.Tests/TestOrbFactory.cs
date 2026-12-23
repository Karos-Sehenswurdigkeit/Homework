using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Game.Tests;

internal sealed class TestOrbFactory : IOrbFactory
{
    private int _nextId;

    public int NextId => _nextId;

    public Orb CreateSun(GameConfig config)
    {
        return new Orb(_nextId++, OrbKind.Sun, config.Density, config.SunMass, Vector2.Zero, Vector2.Zero);
    }

    public Orb CreatePlayer(GameConfig config, Vector2 position, Vector2 velocity)
    {
        return new Orb(_nextId++, OrbKind.Player, config.Density, config.PlayerInitialMass, position, velocity);
    }

    public Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass)
    {
        return new Orb(_nextId++, OrbKind.Enemy, config.Density, mass, position, velocity);
    }

    public void Reset()
    {
        _nextId = 0;
    }
}
