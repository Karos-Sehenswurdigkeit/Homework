using Game.Core.Factories;
using Game.Core.Models;
using Game.Core.Physics;

namespace Game.Core.Game
{
    public class GameWorld
    {
        private readonly PhysicsEngine _physics;
        private readonly IOrbFactory _factory;
        private bool _isEnded;

        public double UniverseRadius { get; }
        public double WinRadiusThreshold { get; }
        public double EjectRatio { get; }
        public double EjectSpeed { get; }
        public SunOrb Sun { get; private set; } = null!;
        public PlayerOrb Player { get; private set; } = null!;
        public List<Orb> Orbs { get; } = new List<Orb>();

        public event Action<GameResult>? GameEnded;

        public GameWorld(
            PhysicsEngine? physics = null,
            IOrbFactory? factory = null,
            double universeRadius = 900.0,
            double winRadiusThreshold = 56.0,
            double ejectRatio = 0.035,
            double ejectSpeed = 165.0)
        {
            _physics = physics ?? new PhysicsEngine(
                new NewtonianGravity(),
                new SymplecticEulerIntegrator(),
                new InstantAbsorption());
            _factory = factory ?? new StageOrbFactory();

            UniverseRadius = universeRadius;
            WinRadiusThreshold = winRadiusThreshold;
            EjectRatio = ejectRatio;
            EjectSpeed = ejectSpeed;

            InitializeStage();
        }

        public void Reset()
        {
            _isEnded = false;
            Orbs.Clear();
            InitializeStage();
        }

        public void Update(double dt)
        {
            if (_isEnded)
            {
                return;
            }

            const double maxSubStep = 1.0 / 120.0;
            double remaining = Math.Min(dt, 0.05);
            while (remaining > 1e-9)
            {
                double stepDt = Math.Min(remaining, maxSubStep);
                _physics.Step(this, stepDt);
                remaining -= stepDt;

                if (CheckWinLoseConditions())
                {
                    break;
                }
            }
        }

        public void FirePlayerMatter(Vector2D cursorWorldPos)
        {
            if (_isEnded || !Player.IsAlive)
            {
                return;
            }

            EnemyOrb? ejected = Player.SplitTowards(cursorWorldPos, EjectRatio, EjectSpeed);
            if (ejected != null)
            {
                Orbs.Add(ejected);
            }
        }

        public void CleanupDeadOrbs()
        {
            Orbs.RemoveAll(orb => !orb.IsAlive);
        }

        private void InitializeStage()
        {
            const double sunRadius = 70.0;
            const double gravityStrength = 2_400_000.0;

            Sun = _factory.CreateSun(Vector2D.Zero, sunRadius * sunRadius, gravityStrength);
            Player = _factory.CreateOrbitingPlayer(Sun, 340.0, Math.PI * 0.25, 22.0 * 22.0, clockwise: false);

            Orbs.Add(Sun);
            Orbs.Add(Player);

            // Original multi-ring circular orbit layout for F1O-style gameplay
            (double OrbitRadius, double AngleDeg, double Radius, bool Clockwise)[] enemySpecs =
            {
                (170.0, 20.0, 12.0, false),
                (185.0, 110.0, 15.0, false),
                (195.0, 205.0, 10.0, false),
                (210.0, 300.0, 26.0, false),

                (255.0, 45.0, 14.0, false),
                (265.0, 140.0, 17.0, false),
                (280.0, 235.0, 29.0, false),
                (295.0, 325.0, 13.0, false),

                (340.0, 120.0, 18.0, false),
                (350.0, 200.0, 14.0, false),
                (360.0, 285.0, 32.0, false),
                (375.0, 355.0, 16.0, false),

                (430.0, 15.0, 19.0, false),
                (445.0, 95.0, 36.0, false),
                (460.0, 175.0, 15.0, false),
                (475.0, 260.0, 20.0, false),
                (490.0, 330.0, 12.0, false),

                (555.0, 50.0, 27.0, false),
                (570.0, 145.0, 16.0, false),
                (590.0, 230.0, 40.0, false),
                (610.0, 315.0, 18.0, false),

                (675.0, 80.0, 21.0, false),
                (700.0, 190.0, 33.0, false),
                (725.0, 270.0, 15.0, false),
                (750.0, 345.0, 24.0, false)
            };

            foreach ((double orbitRadius, double angleDeg, double radius, bool clockwise) in enemySpecs)
            {
                double angleRad = angleDeg * (Math.PI / 180.0);
                EnemyOrb enemy = _factory.CreateOrbitingEnemy(
                    Sun,
                    orbitRadius,
                    angleRad,
                    radius * radius,
                    clockwise);
                Orbs.Add(enemy);
            }
        }

        private bool CheckWinLoseConditions()
        {
            if (_isEnded)
            {
                return true;
            }

            if (!Player.IsAlive || Player.Mass <= 0.0)
            {
                _isEnded = true;
                GameEnded?.Invoke(GameResult.Defeat);
                return true;
            }

            if (Player.Radius >= WinRadiusThreshold)
            {
                _isEnded = true;
                GameEnded?.Invoke(GameResult.Victory);
                return true;
            }

            return false;
        }
    }
}
