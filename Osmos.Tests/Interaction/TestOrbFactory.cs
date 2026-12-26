using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Models;

namespace Osmos.Tests.Interaction;

internal sealed class TestOrbFactory : IOrbFactory
{
    private int _nextId;

    public int NextId => _nextId;

    public Orb CreateSun(GameConfig config)
    {
        return new Orb(_nextId++, OrbKind.Sun, config.Density, config.SunMass, Vector2.Zero, Vector2.Zero);
    }

    // IOrbFactory contract. The overload below is a test-only helper for exact positions.
    public Orb CreatePlayer(GameConfig config)
    {
        return CreatePlayer(config, new Vector2(config.PlayerInitialOrbitRadius, 0f), Vector2.Zero);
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
