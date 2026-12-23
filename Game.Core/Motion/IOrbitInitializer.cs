using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public interface IOrbitInitializer
{
    /// <summary>
    /// Tangential velocity for a stable circular orbit around the sun.
    /// |v| = sqrt(G * SunMass / r). Direction: clockwise when clockwise == true.
    /// </summary>
    Vector2 ComputeCircularVelocity(Vector2 orbPosition, Orb sun, GameConfig config, bool clockwise = true);
}
