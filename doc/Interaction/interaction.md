# Interaction Module

Original Interaction implementation: member D (commit `0993981`, subsequently adapted in the Interaction branch). Integrated and corrected for the agreed physics design by member B.

Namespace: `Osmos.Core.Interaction`.

## Design and responsibilities

```mermaid
classDiagram
    ICollisionResolver <|.. MomentumAbsorptionResolver
    IBoundaryRule <|.. BoundaryAbsorber
    ISplitService <|.. SplitService
    MomentumAbsorptionResolver ..> Geometry
    BoundaryAbsorber ..> Geometry
    SplitService ..> Geometry
    SplitService --> IOrbFactory
```

| Contract | Implementation | Responsibility |
|---|---|---|
| `ICollisionResolver.Resolve(IList<Orb>, GameConfig)` | `MomentumAbsorptionResolver` | Detect inclusive circle overlaps, select absorber, update mass and momentum, mark the absorbed orb removed and return absorption events. |
| `IBoundaryRule.Apply(IList<Orb>, float)` | `BoundaryAbsorber` | Test the circular boundary, mark non-static out-of-bounds orbs removed and return boundary events. |
| `ISplitService.TrySplit(Orb, Vector2, GameConfig)` | `SplitService` | Validate the request, calculate remaining and ejected mass, velocities and spawn position, then return a `SplitResult` using the injected factory. |
| `Geometry` | Static utility | Squared-distance overlap/boundary predicates and safe direction normalization. |

These interfaces separate the simulation coordinator from the physical rules (Strategy pattern). The services do not directly raise UI events or decide game status, and collision and boundary services do not remove list elements during iteration. `SplitService` returns the state change; GameWorld applies it.

## Collision and absorption

For ordinary orbs, the larger mass absorbs the smaller mass. Masses within the current absolute tolerance of `1e-5f` are treated as equal; the orb with smaller deterministic ID absorbs the orb with larger ID. The player must have an ID smaller than every enemy ID to guarantee an equal-mass win against an enemy.

For an ordinary absorber, conservation of mass and linear momentum gives:

```
m_new = m_absorber + m_absorbed
v_new = (m_absorber * v_absorber + m_absorbed * v_absorbed) / m_new
```

The absorbed orb is marked removed. The radius is derived from mass and density using the two-dimensional disk model:

```
r = sqrt(m / (rho * pi))
```

The Sun is a special sink: any ordinary orb overlapping or touching it is marked removed, but the Sun's mass, radius, position and velocity do not change. The model also prevents the Sun from being removed. Ordinary-orb mass and momentum conservation is not applied to absorption by the Sun or removal at the universe boundary.

The original D implementation and test expecting Sun mass growth were corrected. The currently imported collision interface still describes the tie rule as configurable, although the resolver uses the fixed smaller-ID rule. The default configuration is set to `LowerIdAbsorbs`; the redundant configuration property and enum are pending a decision with A, not alternative supported gameplay modes.

## Boundary

An orb touches or crosses the universe boundary when `|PositionXY| + Radius >= UniverseRadius`. The Sun and already removed orbs are skipped. The boundary rule marks removed orbs and returns `BoundaryEvent` records; the game coordinator handles player loss and removes inactive orbs from the active population.

## Split and recoil

The ejected mass is `m_e = m_old * SplitFraction` and the remaining mass is `m_p = m_old - m_e`. For normalized cursor direction `d` and configured ejection speed `u`:

```
v_enemy  = v_old + u * d
v_player = v_old - u * (m_e / m_p) * d
```

These equations conserve total mass and momentum at the moment of splitting. Compute both new disk radii with the same area model. Place the new enemy beyond the sum of the two radii plus the implemented spawn gap. Only `IOrbFactory.CreateEnemy(config, position, velocity, mass)` is called to create the new enemy; that factory method must preserve the supplied velocity.

Reject invalid direction, inactive or non-player orb, invalid split settings or insufficient mass. GameWorld applies the result to the player, adds the enemy and manages the split cooldown and game events.

## Testing

Member B reported 33/33 Interaction test cases passing in the integrated .NET 8 Core/Tests projects on 2026-12-25. The original 30 Interaction cases were retained, corrected where necessary, and extended by three regression cases. The five joint physical scenarios are recorded in [physics handover](../physics_handover.md).

Collision detection currently checks discrete positions once per physics step and uses a deterministic pair traversal. Continuous collision detection and order-independent simultaneous multi-orb resolution have not been established; these are not claimed as implemented.
