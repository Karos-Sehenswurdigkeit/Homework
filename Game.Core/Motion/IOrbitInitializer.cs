using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public interface IOrbitInitializer
{
    /// <summary>
    /// Tangential velocity for a stable circular orbit around the sun.
    /// |v| = sqrt(G * SunMass / r).
    /// </summary>
    Vector2 ComputeCircularVelocity(Orb orb, Orb sun, GameConfig config);
}
