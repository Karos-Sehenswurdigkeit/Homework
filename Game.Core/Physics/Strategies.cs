using Game.Core.Models;

namespace Game.Core.Physics
{
    public class NewtonianGravity : IGravityModel
    {
        private readonly double _minDistance;

        public NewtonianGravity(double minDistance = 10.0)
        {
            _minDistance = minDistance;
        }

        public Vector2D ComputeAcceleration(Orb target, SunOrb sun)
        {
            if (target.IsStatic || !target.IsAlive || !sun.IsAlive)
            {
                return Vector2D.Zero;
            }

            Vector2D toSun = sun.Position - target.Position;
            double distanceSquared = toSun.LengthSquared();
            double minDistanceSquared = _minDistance * _minDistance;
            if (distanceSquared < minDistanceSquared)
            {
                distanceSquared = minDistanceSquared;
            }

            double distance = Math.Sqrt(distanceSquared);
            double accelerationMagnitude = sun.GravityStrength / distanceSquared;
            return (toSun / distance) * accelerationMagnitude;
        }
    }

    public class SymplecticEulerIntegrator : IIntegrator
    {
        public void Step(Orb orb, Vector2D acceleration, double dt)
        {
            if (orb.IsStatic || !orb.IsAlive || dt <= 0.0)
            {
                return;
            }

            orb.Velocity += acceleration * dt;
            orb.Position += orb.Velocity * dt;
        }
    }

    public class InstantAbsorption : IAbsorptionPolicy
    {
        public void ResolveCollision(Orb larger, Orb smaller, double dt)
        {
            if (!larger.IsAlive || !smaller.IsAlive || larger.Id == smaller.Id)
            {
                return;
            }

            Vector2D absorbedMomentum = smaller.Velocity * smaller.Mass;
            larger.AbsorbMass(smaller.Mass, absorbedMomentum);
            smaller.Kill();
        }
    }
}
