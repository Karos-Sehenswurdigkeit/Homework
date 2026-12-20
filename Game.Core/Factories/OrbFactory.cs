using Game.Core.Models;

namespace Game.Core.Factories
{
    public interface IOrbFactory
    {
        SunOrb CreateSun(Vector2D pos, double mass, double gravityStrength);

        EnemyOrb CreateOrbitingEnemy(SunOrb sun, double orbitRadius, double angleRad, double mass, bool clockwise);

        PlayerOrb CreateOrbitingPlayer(SunOrb sun, double orbitRadius, double angleRad, double mass, bool clockwise = false);
    }

    public class StageOrbFactory : IOrbFactory
    {
        public SunOrb CreateSun(Vector2D pos, double mass, double gravityStrength)
        {
            return new SunOrb(pos, mass, gravityStrength);
        }

        public EnemyOrb CreateOrbitingEnemy(SunOrb sun, double orbitRadius, double angleRad, double mass, bool clockwise)
        {
            (Vector2D pos, Vector2D vel) = ComputeCircularOrbitState(sun, orbitRadius, angleRad, clockwise);
            return new EnemyOrb(pos, vel, mass);
        }

        public PlayerOrb CreateOrbitingPlayer(SunOrb sun, double orbitRadius, double angleRad, double mass, bool clockwise = false)
        {
            (Vector2D pos, Vector2D vel) = ComputeCircularOrbitState(sun, orbitRadius, angleRad, clockwise);
            return new PlayerOrb(pos, vel, mass);
        }

        private static (Vector2D Position, Vector2D Velocity) ComputeCircularOrbitState(
            SunOrb sun,
            double orbitRadius,
            double angleRad,
            bool clockwise)
        {
            Vector2D radialUnit = new Vector2D(Math.Cos(angleRad), Math.Sin(angleRad));
            Vector2D position = sun.Position + (radialUnit * orbitRadius);

            Vector2D tangentUnit = clockwise
                ? new Vector2D(radialUnit.Y, -radialUnit.X)
                : new Vector2D(-radialUnit.Y, radialUnit.X);

            double orbitalSpeed = orbitRadius > 0.0
                ? Math.Sqrt(sun.GravityStrength / orbitRadius)
                : 0.0;

            return (position, tangentUnit * orbitalSpeed);
        }
    }
}
