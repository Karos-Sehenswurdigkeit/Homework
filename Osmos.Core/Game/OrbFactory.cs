using System.Numerics;
using Osmos.Core.Models;
using Osmos.Core.Motion;

namespace Osmos.Core.Game;

/// <summary>
/// Creates Sun, Player, and Enemy orbs with deterministic unique integer IDs.
/// Reserves ID 0 for the first Sun and ID 1 for the first Player so equal-mass
/// ties under LowerIdAbsorbs always favor the player over enemies (IDs >= 2).
/// </summary>
public sealed class OrbFactory : IOrbFactory
{
    private const int PrimarySunId = 0;
    private const int PrimaryPlayerId = 1;
    private const int FirstDynamicId = 2;

    private readonly IOrbitInitializer _orbitInitializer;
    private bool _sunIdUsed;
    private bool _playerIdUsed;
    private int _nextId = FirstDynamicId;
    private Orb? _sun;

    public OrbFactory(IOrbitInitializer orbitInitializer)
    {
        ArgumentNullException.ThrowIfNull(orbitInitializer);
        _orbitInitializer = orbitInitializer;
    }

    public Orb CreateSun(GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        int id = _sunIdUsed ? _nextId++ : PrimarySunId;
        _sunIdUsed = true;

        var sun = new Orb(id, OrbKind.Sun, config.Density, config.SunMass, Vector2.Zero, Vector2.Zero);
        _sun ??= sun;
        return sun;
    }

    public Orb CreatePlayer(GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        int id = _playerIdUsed ? _nextId++ : PrimaryPlayerId;
        _playerIdUsed = true;

        var position = new Vector2(config.PlayerInitialOrbitRadius, 0f);
        var player = new Orb(id, OrbKind.Player, config.Density, config.PlayerInitialMass, position, Vector2.Zero);

        Orb referenceSun = _sun ?? new Orb(PrimarySunId, OrbKind.Sun, config.Density, config.SunMass, Vector2.Zero, Vector2.Zero);
        player.VelocityXY = _orbitInitializer.ComputeCircularVelocity(player, referenceSun, config);
        return player;
    }

    public Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass)
    {
        ArgumentNullException.ThrowIfNull(config);

        int id = _nextId++;
        return new Orb(id, OrbKind.Enemy, config.Density, mass, position, velocity);
    }

    public void Reset()
    {
        _sunIdUsed = false;
        _playerIdUsed = false;
        _nextId = FirstDynamicId;
        _sun = null;
    }
}
