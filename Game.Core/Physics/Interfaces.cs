using Game.Core.Models;

namespace Game.Core.Physics
{
    public interface IGravityModel
    {
        Vector2D ComputeAcceleration(Orb target, SunOrb sun);
    }

    public interface IIntegrator
    {
        void Step(Orb orb, Vector2D acceleration, double dt);
    }

    public interface IAbsorptionPolicy
    {
        void ResolveCollision(Orb larger, Orb smaller, double dt);
    }
}
