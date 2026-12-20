namespace Game.Core.Models
{
    public abstract class Orb
    {
        public Guid Id { get; }
        public Vector2D Position { get; set; }
        public Vector2D Velocity { get; set; }
        public double Mass { get; protected set; }
        public double Radius => Mass > 0.0 ? Math.Sqrt(Mass) : 0.0;
        public bool IsAlive { get; set; } = true;
        public virtual bool IsStatic => false;
        public abstract OrbType Type { get; }

        protected Orb(Vector2D position, Vector2D velocity, double mass)
        {
            if (mass <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(mass), "Mass must be positive.");
            }

            Id = Guid.NewGuid();
            Position = position;
            Velocity = velocity;
            Mass = mass;
        }

        public virtual void ApplyImpulse(Vector2D impulse)
        {
            if (IsStatic || !IsAlive || Mass <= 0.0)
            {
                return;
            }

            Velocity += impulse / Mass;
        }

        public virtual void AbsorbMass(double deltaMass, Vector2D absorbedMomentum)
        {
            if (!IsAlive || deltaMass <= 0.0)
            {
                return;
            }

            double newMass = Mass + deltaMass;
            if (!IsStatic)
            {
                Vector2D totalMomentum = (Velocity * Mass) + absorbedMomentum;
                Velocity = totalMomentum / newMass;
            }

            Mass = newMass;
        }

        public void Kill()
        {
            IsAlive = false;
            Mass = 0.0;
        }
    }
}
