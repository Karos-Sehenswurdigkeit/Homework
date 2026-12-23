using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public interface IGravityModel
{
    /// <summary>
    /// Gravitational acceleration exerted by sun on orb.
    /// Clamps distance with config.MinGravityDistance to avoid division by zero.
    /// </summary>
    Vector2 ComputeAcceleration(Orb orb, Orb sun, GameConfig config);
}
