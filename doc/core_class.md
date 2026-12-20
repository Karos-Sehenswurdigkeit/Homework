classDiagram
    direction LR

    class Orb {
        +Guid Id
        +OrbKind Kind
        +Vector2 PositionXY
        +Vector2 VelocityXY
        +float Mass
        +float Radius
        +bool IsRemoved
        +bool IsStatic
        +void IncreaseMass(float inMass)
        +void DecreaseMass(float outMass)
        +void SetMass(float newMass)
    }

    class OrbKind {
        <<enumeration>>
        Player
        Enemy
        Sun
    }

    class GameConfig {
        +float UniverseRadius
        +float WinRadius
        +float Density
        +float GravitationalConstant
        +float SunMass
        +float MinGravityDistance
        +float PlayerInitialMass
        +int EnemyCount
        +float SplitFraction
        +float SplitMinPlayerMass
        +float FixedDeltaSeconds
    }

    class GameWorld {
        +GameStatus Status
        +GameConfig Config
        +IReadOnlyList~Orb~ Orbs
        +Orb Player
        +Orb Sun
        +void Step(float dt)
        +void RequestSplit(Vector2 direction)
        +void Reset()
        +event GameEnded
        +event OrbAbsorbed
    }

    class GameStatus {
        <<enumeration>>
        Running
        Won
        Lost
    }

    class ICollisionResolver {
        <<interface>>
        +IReadOnlyList~AbsorptionEvent~ Resolve(IList~Orb~ orbs, GameConfig config)
    }

    class IBoundaryRule {
        <<interface>>
        +IReadOnlyList~BoundaryEvent~ Apply(IList~Orb~ orbs, float universeRadius)
    }

    class IGravityModel {
        <<interface>>
        +Vector2 ComputeAcceleration(Orb orb, Orb sun, GameConfig config)
    }

    class ISplitService {
        <<interface>>
        +SplitResult TrySplit(Orb player, Vector2 direction, GameConfig config)
    }

    class IWinLoseEvaluator {
        <<interface>>
        +GameStatus Evaluate(GameWorld world)
    }

    class IOrbFactory {
        <<interface>>
        +Orb CreatePlayer(GameConfig config)
        +Orb CreateEnemy(GameConfig config, Vector2 pos, Vector2 vel)
        +Orb CreateSun(GameConfig config)
    }

    class MomentumAbsorptionResolver
    class BoundaryAbsorber
    class NewtonGravityModel
    class SplitService
    class WinLoseEvaluator
    class OrbFactory

    class AbsorptionEvent {
        <<record>>
        +Guid AbsorberId
        +Guid AbsorbedId
    }

    class BoundaryEvent {
        <<record>>
        +Guid OrbId
        +OrbKind Kind
    }

    class SplitResult {
        <<record>>
        +bool Success
        +Orb NewEnemy
    }

    GameWorld *-- "1" GameConfig
    GameWorld *-- "1..*" Orb
    GameWorld --> GameStatus
    GameWorld --> ICollisionResolver
    GameWorld --> IBoundaryRule
    GameWorld --> IGravityModel
    GameWorld --> ISplitService
    GameWorld --> IWinLoseEvaluator
    GameWorld --> IOrbFactory
    Orb --> OrbKind
    MomentumAbsorptionResolver ..|> ICollisionResolver
    BoundaryAbsorber ..|> IBoundaryRule
    NewtonGravityModel ..|> IGravityModel
    SplitService ..|> ISplitService
    WinLoseEvaluator ..|> IWinLoseEvaluator
    OrbFactory ..|> IOrbFactory
    ICollisionResolver ..> AbsorptionEvent
    IBoundaryRule ..> BoundaryEvent
    ISplitService ..> SplitResult
