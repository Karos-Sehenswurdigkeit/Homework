# Motion Module

## Responsibilities

The Motion module provides gravitational acceleration, circular orbit initialization and numerical time integration independently of the game controller and user interface.

## Design

All classes are in the `Osmos.Core.Motion` namespace.

- `IGravityModel.ComputeAcceleration(Orb orb, Orb sun, GameConfig config)`: contract for gravitational acceleration.
- `NewtonGravityModel`: implementation of the central inverse-square gravity model.
- `IOrbitInitializer.ComputeCircularVelocity(Orb orb, Orb sun, GameConfig config)`: contract for the initial orbital velocity.
- `CircularOrbitInitializer`: computes the tangential velocity for a circular orbit.
- `SymplecticEulerIntegrator.Integrate(Orb orb, Vector2 acceleration, float deltaSeconds)`: advances one active non-static orb by one time step.

The gravity and orbit initialization interfaces implement the Strategy pattern. Separating acceleration calculation from the time integrator supports independent testing and reuse. All position and velocity vectors use `System.Numerics.Vector2` and all physical scalars use `float`.

## Physics Rules

- The Sun remains at the origin with zero velocity, constant mass and constant radius.
- Only the Sun exerts gravity; no inter-orb gravitational attraction is calculated between players and enemies.
- Gravitational acceleration uses `config.GravitationalConstant * config.SunMass` and is independent of the moving orb's mass.
- Let `r` be distance to the Sun and `d = max(r, MinGravityDistance)`. The acceleration magnitude is `G * SunMass / d²`, directed inward. Coincident positions return zero acceleration before collision processing.
- Initial circular orbits are counterclockwise. The tangential speed is `sqrt(accelerationMagnitude * r)`; for a valid orbit outside the distance clamp this is `sqrt(G * SunMass / r)`.
- The integrator uses symplectic Euler: `v_next = v + a * dt`, then `x_next = x + v_next * dt`. It skips static and removed orbs, rejects non-positive or non-finite time steps and non-finite acceleration, and validates the new velocity and position before writing either property.
- Collision handling, boundary removal, splitting, cooldown and win/loss evaluation are outside Motion.

## Testing

Local .NET 8 test execution reported by member B on 2026-12-25, before GameWorld integration:

| Test suite | Passed |
|---|---:|
| Gravitational acceleration | 8/8 |
| Circular orbit initialization | 9/9 |
| Long-term orbit stability | 3/3 |
| Symplectic Euler integrator | 13/13 |
| Motion total | 33/33 |

The orbit stability tests use the production gravity model, orbit initializer and integrator. Each of three initial orbital radii (10, 25 and 50 units) is simulated for ten orbital periods with a fixed time step of 1/60 s; the maximum permitted radial deviation is 1%.

See [physics handover](physics_handover.md) for the full 77-case test tally, remaining integration checks and proposed UML update.

## Integration

Use the public contracts in `doc/overview.md` for gravity and orbit initialization. The integrator is an added concrete Motion service; its proposed UML addition is in the handover document. Do not duplicate its equations in `GameWorld.Step()`.

For each simulation step, obtain acceleration from `IGravityModel` and pass it to the integrator:

```csharp
Vector2 acceleration = gravity.ComputeAcceleration(orb, sun, Config);
integrator.Integrate(orb, acceleration, fixedDeltaSeconds);
```

Initialize velocities only for the starting population of the stage. A split enemy must retain its explicitly supplied ejection velocity. Temporary model classes used during the original standalone test stage are not included. The final GameWorld and WPF build and tests still need to be completed.
