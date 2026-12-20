namespace Game.Core.Models
{
    public class SunOrb : Orb
    {
        public override bool IsStatic => true;
        public override OrbType Type => OrbType.Sun;
        public double GravityStrength { get; }

        public SunOrb(Vector2D position, double mass, double gravityStrength)
            : base(position, Vector2D.Zero, mass)
        {
            GravityStrength = gravityStrength;
        }
    }

    public class EnemyOrb : Orb
    {
        public override OrbType Type => OrbType.Enemy;

        public EnemyOrb(Vector2D position, Vector2D velocity, double mass)
            : base(position, velocity, mass)
        {
        }

        public OrbRelation GetDangerRelation(double playerRadius)
        {
            const double epsilon = 1e-6;
            if (Radius < playerRadius - epsilon)
            {
                return OrbRelation.Smaller;
            }

            if (Radius > playerRadius + epsilon)
            {
                return OrbRelation.Larger;
            }

            return OrbRelation.Equal;
        }
    }

    public class PlayerOrb : Orb
    {
        public override OrbType Type => OrbType.Player;
        public double MinRadius { get; }

        public PlayerOrb(Vector2D position, Vector2D velocity, double mass, double minRadius = 6.0)
            : base(position, velocity, mass)
        {
            MinRadius = minRadius;
        }

        public EnemyOrb? SplitTowards(Vector2D targetWorldPos, double ejectRatio, double ejectSpeed)
        {
            if (!IsAlive || ejectRatio <= 0.0 || ejectRatio >= 0.5)
            {
                return null;
            }

            double minMass = MinRadius * MinRadius;
            double ejectMass = Mass * ejectRatio;
            double remainingMass = Mass - ejectMass;
            if (remainingMass < minMass || ejectMass <= 0.0)
            {
                return null;
            }

            Vector2D direction = (targetWorldPos - Position).Normalized();
            if (direction.LengthSquared() <= 1e-12)
            {
                return null;
            }

            double fragmentRadius = Math.Sqrt(ejectMass);
            double spawnDistance = Math.Sqrt(remainingMass) + fragmentRadius + 2.0;
            Vector2D fragmentPosition = Position + (direction * spawnDistance);
            Vector2D fragmentVelocity = Velocity + (direction * ejectSpeed);

            // Conservation of momentum: m_remaining * v_new + m_eject * v_frag = m_total * v_old
            Vector2D recoilDeltaVelocity = direction * (ejectSpeed * (ejectMass / remainingMass));
            Velocity -= recoilDeltaVelocity;
            Mass = remainingMass;

            return new EnemyOrb(fragmentPosition, fragmentVelocity, ejectMass);
        }
    }
}
