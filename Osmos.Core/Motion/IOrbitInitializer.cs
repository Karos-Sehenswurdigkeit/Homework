using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public interface IOrbitInitializer
{
    Vector2 ComputeCircularVelocity(
        Orb orb, Orb sun, GameConfig config);
}