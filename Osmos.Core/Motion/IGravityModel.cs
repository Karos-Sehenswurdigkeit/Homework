using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

public interface IGravityModel
{
    Vector2 ComputeAcceleration(
        Orb orb, Orb sun, GameConfig config);
}