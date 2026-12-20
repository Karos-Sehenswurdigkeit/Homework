using Game.Core.Factories;
using Game.Core.Game;
using Game.Core.Models;
using Game.Core.Physics;
using Xunit;

namespace Game.Tests
{
    public class PhysicsAndGameTests
    {
        [Fact]
        public void SunRemainsStaticAfterAbsorbingOrb()
        {
            SunOrb sun = new SunOrb(Vector2D.Zero, 4900.0, 2_400_000.0);
            EnemyOrb enemy = new EnemyOrb(new Vector2D(5.0, 0.0), new Vector2D(50.0, -30.0), 100.0);

            InstantAbsorption policy = new InstantAbsorption();
            policy.ResolveCollision(sun, enemy, 0.016);

            Assert.Equal(Vector2D.Zero, sun.Position);
            Assert.Equal(Vector2D.Zero, sun.Velocity);
            Assert.Equal(5000.0, sun.Mass, precision: 6);
            Assert.False(enemy.IsAlive);
        }

        [Fact]
        public void NonSunOrbMaintainsCircularOrbitWithinTolerance()
        {
            StageOrbFactory factory = new StageOrbFactory();
            SunOrb sun = factory.CreateSun(Vector2D.Zero, 4900.0, 2_400_000.0);
            PlayerOrb player = factory.CreateOrbitingPlayer(sun, 300.0, 0.0, 400.0);

            NewtonianGravity gravity = new NewtonianGravity();
            SymplecticEulerIntegrator integrator = new SymplecticEulerIntegrator();

            for (int i = 0; i < 600; i++)
            {
                Vector2D accel = gravity.ComputeAcceleration(player, sun);
                integrator.Step(player, accel, 1.0 / 120.0);
            }

            double distance = Vector2D.Distance(player.Position, sun.Position);
            Assert.InRange(distance, 297.0, 303.0);
        }

        [Fact]
        public void AbsorptionConservesTotalMomentumAndMass()
        {
            PlayerOrb larger = new PlayerOrb(Vector2D.Zero, new Vector2D(10.0, 0.0), 400.0);
            EnemyOrb smaller = new EnemyOrb(new Vector2D(1.0, 0.0), new Vector2D(-20.0, 30.0), 100.0);

            Vector2D initialMomentum = (larger.Velocity * larger.Mass) + (smaller.Velocity * smaller.Mass);

            InstantAbsorption policy = new InstantAbsorption();
            policy.ResolveCollision(larger, smaller, 0.016);

            Vector2D finalMomentum = larger.Velocity * larger.Mass;
            Assert.Equal(500.0, larger.Mass, precision: 6);
            Assert.Equal(initialMomentum.X, finalMomentum.X, precision: 6);
            Assert.Equal(initialMomentum.Y, finalMomentum.Y, precision: 6);
            Assert.False(smaller.IsAlive);
        }

        [Fact]
        public void PlayerSplitConservesMomentumAndSpawnsEnemy()
        {
            PlayerOrb player = new PlayerOrb(Vector2D.Zero, new Vector2D(5.0, -3.0), 500.0);
            Vector2D initialMomentum = player.Velocity * player.Mass;

            EnemyOrb? fragment = player.SplitTowards(new Vector2D(100.0, 0.0), 0.05, 150.0);

            Assert.NotNull(fragment);
            Vector2D finalMomentum = (player.Velocity * player.Mass) + (fragment!.Velocity * fragment.Mass);
            Assert.Equal(500.0, player.Mass + fragment.Mass, precision: 6);
            Assert.Equal(initialMomentum.X, finalMomentum.X, precision: 6);
            Assert.Equal(initialMomentum.Y, finalMomentum.Y, precision: 6);
            Assert.Equal(OrbType.Enemy, fragment.Type);
        }

        [Fact]
        public void OrbTouchingUniverseBoundaryIsAbsorbed()
        {
            GameWorld world = new GameWorld(universeRadius: 500.0);
            EnemyOrb edgeOrb = new EnemyOrb(new Vector2D(495.0, 0.0), new Vector2D(20.0, 0.0), 100.0);
            world.Orbs.Add(edgeOrb);

            world.Update(0.016);

            Assert.DoesNotContain(edgeOrb, world.Orbs);
            Assert.False(edgeOrb.IsAlive);
        }

        [Fact]
        public void PlayerReachingWinThresholdTriggersVictory()
        {
            GameWorld world = new GameWorld(winRadiusThreshold: 30.0);
            GameResult? observed = null;
            world.GameEnded += result => observed = result;

            world.Player.AbsorbMass(500.0, Vector2D.Zero);
            world.Update(0.016);

            Assert.Equal(GameResult.Victory, observed);
        }
    }
}
