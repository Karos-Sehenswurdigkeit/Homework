using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Tests.Support;

/// <summary>Builds Orbs directly through the internal ctor (visible via InternalsVisibleTo).</summary>
public static class TestOrbBuilder
{
    public static Orb Sun(float mass = 10000f, float density = 1f, int id = 0) =>
        new(id, OrbKind.Sun, density, mass, Vector2.Zero, Vector2.Zero);
    public static Orb Player(
        Vector2? pos = null, Vector2? vel = null,
        float mass = 320f, float density = 1f, int id = 1) =>
        new(id, OrbKind.Player, density, mass, pos ?? Vector2.Zero, vel ?? Vector2.Zero);
    public static Orb Enemy(
        Vector2? pos = null, Vector2? vel = null,
        float mass = 50f, float density = 1f, int id = 2) =>
        new(id, OrbKind.Enemy, density, mass, pos ?? Vector2.Zero, vel ?? Vector2.Zero);
}
