# Physics system integration handover

**Branch:** `feature/physics-engine`
**Prepared:** 2026-12-25
**Status:** Motion and Interaction implementation and test baseline ready for integration with A. This is not yet a playable game or a completed GameWorld.

## 1. Delivered scope

The physics branch was created from B's `feature/motion-engine` commit `167c454`. Selected shared models, physics contracts and project configuration were imported from A's `6acc41e`; D's actual Interaction implementations and tests were selectively imported from `c0983c6`. Neither A's nor D's entire branch was merged; their original branches are unchanged.

The two projects in this branch target .NET 8:

| Project | Contents |
|---|---|
| `Osmos.Core` | Models, Motion, Interaction and the UML-aligned `IOrbFactory` contract |
| `Osmos.Tests` | Motion, Interaction, model-invariant and joint-physics tests |

No temporary model classes, WPF application, production `OrbFactory`, `GameWorld` or win/loss evaluator is delivered here. The test-only `TestOrbFactory` exists solely in the test project.

## 2. Confirmed physics decisions

- Units are simulation units; use seconds for time. `System.Numerics.Vector2`, `float`, X right, Y up, and deterministic integer IDs.
- Orb radius is derived using the two-dimensional disk model: `r = sqrt(m / (density * pi))`, as corrected in `Decision.md` wherever radius matters.
- Only the Sun exerts gravity. Its position is the origin, velocity is zero, and its initial mass and derived radius are invariant. Absorption by the Sun removes the other orb, without changing solar state. Invalid direct Sun mass changes, position changes or removal attempts throw; its existing velocity setter forces zero.
- Initial circular velocity is counterclockwise; the existing inverse-square distance clamp protects the numerical model at short range.
- Motion uses symplectic Euler (velocity first, then position), independently of interaction and game lifecycle.
- Larger ordinary orb absorbs smaller. For equal masses within the implementation's absolute tolerance `1e-5f`, the smaller ID wins. The production factory must assign the player a lower ID than every enemy. One proposed assignment: Sun 0, player 1, then initial and ejected enemies 2 and above.
- Normal absorption and player splitting conserve mass and linear momentum at the interaction itself. Sun and boundary are sinks. External gravity changes momentum during integration.
- Contact counts as overlap or boundary contact. The solver marks removed and returns events; GameWorld owns status, list cleanup and UI notifications.

## 3. A's integration checklist

### OrbFactory and initialization

- Preserve the `IOrbFactory` signatures in the agreed UML: `CreateSun(GameConfig)`, `CreatePlayer(GameConfig)` and `CreateEnemy(GameConfig, Vector2, Vector2, float)`.
- Create the Sun at `Vector2.Zero` with `config.SunMass`, configured density and zero velocity.
- Allocate deterministic unique IDs. Create the player before any enemy IDs are assigned; a reset must reproduce the initial allocation scheme, RNG seed and stage state.
- Assign initial circular velocity to the starting orbs via `IOrbitInitializer.ComputeCircularVelocity(orb, sun, config)`. An ejected enemy must preserve its supplied spawn position, mass and especially velocity; do not reinitialize that velocity to a circular orbit inside `CreateEnemy`.
- Initial centers must lie strictly outside the Sun plus the orb radius and inside the universe minus the orb radius. Prevent unintended initial overlap between ordinary orbs and choose radii beyond the distance clamp.

### GameWorld and fixed stepping

Wire the existing services rather than reimplementing physics.

```mermaid
classDiagram
    GameWorld --> IGravityModel
    GameWorld --> SymplecticEulerIntegrator
    GameWorld --> ICollisionResolver
    GameWorld --> IBoundaryRule
    GameWorld --> ISplitService
    GameWorld --> IOrbFactory
    OrbFactory --> IOrbitInitializer
    class SymplecticEulerIntegrator {
        +Integrate(Orb orb, Vector2 acceleration, float deltaSeconds) void
    }
```

Proposed UML delta: add the integrator to `Osmos.Core.Motion` and GameWorld's dependencies. Retain the existing gravity, orbit, interaction and factory interfaces. Do not change the official `overview.md` until A and B agree on the updated diagram.

Proposed fixed-step sequence, demonstrated only in the joint test harness:

1. For an active running world, compute each orb's acceleration using `IGravityModel` and call `integrator.Integrate(orb, acceleration, fixedDeltaSeconds)`. No pairwise inter-orb gravity.
2. Call `ICollisionResolver.Resolve(orbs, config)`.
3. Call `IBoundaryRule.Apply(orbs, config.UniverseRadius)`.
4. Process events, remove marked orbs from the active list, and evaluate player loss/win. If player was removed, loss should take priority over a same-step win.
5. Advance the cooldown and expose the new read-only state to WPF. Do not raise game-ended events repeatedly.

Confirm the exact same-step ordering and event/lifecycle policy with A. Use `config.FixedDeltaSeconds` for normal simulation steps; keep rendering and variable UI frame time separate from fixed physics stepping.

### Player split requests

- Request only while running and outside cooldown.
- Supply a world-space cursor direction to `ISplitService.TrySplit`.
- On success apply `NewPlayerMass` and `NewPlayerVelocity`, add `NewEnemy`, start/update cooldown and raise the appropriate event. On failure do not mutate player or add an enemy.
- A production factory must preserve the explicit velocity of an ejected orb. The split service does not update the original player itself.

## 4. Open points for agreement with A

These are intentionally visible; no additional public interface was unilaterally removed.

| Item | Current branch | Recommendation for joint integration |
|---|---|---|
| `GameConfig.SunPosition` | Extra initializable property from A, default zero; not in UML. Orb rejects creation at nonzero Sun position. | Remove redundant property if A agrees, or validate that it is zero. |
| `GameConfig.EqualMassTieRule` and `EqualMassTieRule` enum | Extra public configuration from A, default `LowerIdAbsorbs`; D resolver always uses the fixed smaller-ID rule, so alternatives are not implemented. | Remove the redundant option if A agrees, or keep it only with an explicit invariant/validation. Do not select `NoAbsorption` or `HigherIdAbsorbs` in levels. Update the affected config test and joint fixture if the property is removed. |
| `ICollisionResolver` XML comment | Imported comment says the equal-mass tie rule is config-defined. | Update comment with the agreed fixed policy after resolving the config field. |
| `Orb.Density`, `MarkRemoved()`, `MinMass`, `GameConfig.Validate()` and event-args helpers | Useful existing model/implementation extensions beyond the overview diagram. | Retain as needed and synchronize the UML at the appropriate detail level. |
| Initial level parameters | The current A defaults have player mass 20 and enemy mass range 50–700; there are no smaller enemies at initialization for these defaults. | A and B jointly tune a playable initial population, victory threshold, starting positions, time step, split and gravity constants; verify both smaller and larger enemies and reachable wins. |
| Original A tests/project files | Some original tests imported outdated `Game.Core` namespaces and obsolete configuration/model symbols. They were not imported blindly. | Adapt and review relevant A tests before adding them to `Osmos.Tests`. Keep the final solution and project names aligned with the UML. |

The current implementation validates finite integration inputs and state. It does not implement continuous collision detection; fast crossings or overlapping chains may need further investigation if they cause observable issues in the playable game. Simultaneous collision outcomes can depend on deterministic list traversal order within one step.

## 5. Verified testing record

Member B reported actual local .NET 8 runs on Windows on 2026-12-25. The original unified Core build succeeded. The first combined test baseline had 53 tests (50 passed and three intentional regression failures). Two Sun-mass failures were fixed by preventing solar mass increase on absorption; the third was fixed by setting the default equal-mass choice to `LowerIdAbsorbs`. Subsequent local runs reported 53/53, 59/59, 72/72 and 77/77 passed. The optional configuration-compatibility patch (Step 13) is not part of this baseline.

| Test group | Passed | Coverage |
|---|---:|---|
| Gravity | 8/8 | Direction/magnitude, inverse square, clamp, inactive orbs |
| Circular initialization | 9/9 | CCW direction, initial speed, clamp and invalid/inactive positions |
| Orbit stability | 3/3 | 10 periods at each of three radii, dt = 1/60 s, maximum radial error ≤ 1% |
| Symplectic Euler | 13/13 | Update order, zero acceleration, static/removed orbs, invalid inputs and atomic state on overflow |
| Interaction | 33/33 | Geometry, collision, boundary, split, momentum, fixed Sun and lower-ID tie policy |
| Orb model invariants | 6/6 | Sun construction, position, velocity, mass/radius, removal and ordinary orb mutability |
| Joint physical scenarios | 5/5 | Motion plus Sun/ordinary absorption, boundary contact, split and multiple separated orbits |
| **Total** | **77/77** | No GameWorld or WPF tests in this tally |

Reproduce with:

```powershell
dotnet build .\Osmos.Core\Osmos.Core.csproj
dotnet test .\Osmos.Tests\Osmos.Tests.csproj
```

Further required verification with A and C: production factory, stage reset and IDs/RNG, initial stage geometry, actual GameWorld event and stepping order, both win and loss, split cooldown, WPF input and rendering, Release build and stand-alone Windows deployment.

## 6. Report material

- Strategy: `IGravityModel`, `IOrbitInitializer`, `ICollisionResolver`, `IBoundaryRule`, and `ISplitService` separate contracts from implementation.
- Factory-based construction: `IOrbFactory` establishes a creation contract and supports dependency injection; production factory implementation is owned by A. `SplitService` depends on the interface.
- Encapsulation: `Orb` enforces its invariant state, derives radius from mass/density, and exposes `IOrbView` to the read-only UI-facing design.
- Separation of concerns: forces, time integration, interactions, lifecycle/input/rendering have distinct responsibilities.
- Test-first regression: original Sun growth behavior was reproduced by failing tests before correction; the original standalone OrbitStability tests were changed to exercise the actual production integrator. Joint tests exercise real physical services without falsely claiming GameWorld integration.
