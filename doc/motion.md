# Motion Module

## Responsibilities

The Motion module provides gravitational acceleration and circular orbit initialization independently of the game controller and user interface.

## Design

- `IGravityModel`: Defines the gravitational acceleration interface.
- `NewtonGravityModel`: Implements Newtonian gravitational acceleration.
- `IOrbitInitializer`: Defines the initial orbital velocity interface.
- `CircularOrbitInitializer`: Computes the tangential velocity required for a circular orbit.

Both services follow the Strategy Pattern and use `System.Numerics.Vector2`.

## Physics Rules

- The Sun has a fixed mass and position.
- Only the Sun exerts gravitational attraction.
- Gravitational acceleration follows the inverse-square law.
- `MinGravityDistance` prevents excessive acceleration near the origin.
- Initial circular orbits are counterclockwise by default.
- Collision handling and win/loss evaluation are outside the scope of this module.

## Testing

| Test suite | Passed |
|---|---:|
| Gravitational acceleration | 8/8 |
| Circular orbit initialization | 9/9 |
| Long-term orbit stability | 3/3 |
| Total | 20/20 |

The orbit stability tests simulate ten orbital periods using Symplectic Euler integration with a fixed time step of 1/60 second. The maximum permitted radial deviation is 1%.

## Integration

The implementation follows the interfaces and namespaces defined in `doc/overview.md`.

Symplectic Euler integration is recommended for `GameWorld.Step()`, updating velocity before position.

Temporary model classes used during standalone testing are excluded from the submission. Integration tests must be repeated after the official shared models and game controller are integrated.