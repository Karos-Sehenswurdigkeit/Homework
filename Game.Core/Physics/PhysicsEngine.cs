using Game.Core.Game;
using Game.Core.Models;

namespace Game.Core.Physics
{
    public class PhysicsEngine
    {
        private readonly IGravityModel _gravity;
        private readonly IIntegrator _integrator;
        private readonly IAbsorptionPolicy _absorption;

        public PhysicsEngine(IGravityModel gravity, IIntegrator integrator, IAbsorptionPolicy absorption)
        {
            _gravity = gravity;
            _integrator = integrator;
            _absorption = absorption;
        }

        public void Step(GameWorld world, double dt)
        {
            if (dt <= 0.0)
            {
                return;
            }

            SunOrb sun = world.Sun;
            List<Orb> orbs = world.Orbs;

            foreach (Orb orb in orbs)
            {
                if (!orb.IsAlive || orb.IsStatic)
                {
                    continue;
                }

                Vector2D acceleration = _gravity.ComputeAcceleration(orb, sun);
                _integrator.Step(orb, acceleration, dt);
            }

            CheckBoundaryCollisions(world);
            DetectAndResolveOrbCollisions(world, dt);
            world.CleanupDeadOrbs();
        }

        private static void CheckBoundaryCollisions(GameWorld world)
        {
            double universeRadius = world.UniverseRadius;

            foreach (Orb orb in world.Orbs)
            {
                if (!orb.IsAlive || orb.IsStatic)
                {
                    continue;
                }

                double distanceFromOrigin = orb.Position.Length();
                if (distanceFromOrigin + orb.Radius >= universeRadius)
                {
                    orb.Kill();
                }
            }
        }

        private void DetectAndResolveOrbCollisions(GameWorld world, double dt)
        {
            List<Orb> orbs = world.Orbs;

            for (int i = 0; i < orbs.Count; i++)
            {
                Orb first = orbs[i];
                if (!first.IsAlive)
                {
                    continue;
                }

                for (int j = i + 1; j < orbs.Count; j++)
                {
                    Orb second = orbs[j];
                    if (!second.IsAlive)
                    {
                        continue;
                    }

                    double touchDistance = first.Radius + second.Radius;
                    double actualDistanceSquared = (first.Position - second.Position).LengthSquared();
                    if (actualDistanceSquared > touchDistance * touchDistance)
                    {
                        continue;
                    }

                    ResolvePair(first, second, dt);
                    if (!first.IsAlive)
                    {
                        break;
                    }
                }
            }
        }

        private void ResolvePair(Orb first, Orb second, double dt)
        {
            if (first.IsStatic && !second.IsStatic)
            {
                _absorption.ResolveCollision(first, second, dt);
                return;
            }

            if (second.IsStatic && !first.IsStatic)
            {
                _absorption.ResolveCollision(second, first, dt);
                return;
            }

            if (first.Mass >= second.Mass)
            {
                _absorption.ResolveCollision(first, second, dt);
            }
            else
            {
                _absorption.ResolveCollision(second, first, dt);
            }
        }
    }
}
