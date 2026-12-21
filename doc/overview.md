classDiagram
    direction LR

    namespace Osmos.App {
        class MainWindow {
            -IGameSimulation _simulation
            -GameLoopHost _loop
            -GameCanvasRenderer _renderer
            -InputAdapter _input
            -Viewport _viewport
            +Restart() void
        }

        class GameLoopHost {
            -IGameSimulation _simulation
            -float _accumulator
            +Start() void
            +Stop() void
            +Tick(float elapsedSeconds) void
        }

        class GameCanvasRenderer {
            -Viewport _viewport
            +Render(IGameSimulation simulation) void
        }

        class InputAdapter {
            -IGameSimulation _simulation
            -Viewport _viewport
            +Vector2 CurrentAimDirection
            +OnMouseLeftButtonDown(Point screenPoint) void
            +OnMouseWheel(int delta) void
        }

        class Viewport {
            +Vector2 CameraPositionXY
            +float Zoom
            +ScreenToWorld(Point screenPoint) Vector2
            +WorldToScreen(Vector2 worldPoint) Point
            +ZoomBy(int wheelDelta) void
        }
    }

    namespace Osmos.Core.Models {
        class Orb {
            +int Id
            +OrbKind Kind
            +Vector2 PositionXY
            +Vector2 VelocityXY
            +float Mass
            +float Radius
            +bool IsRemoved
            +bool IsStatic
            +IncreaseMass(float inMass) void
            +DecreaseMass(float outMass) void
            +SetMass(float newMass) void
        }

        class IOrbView {
            <<interface>>
            +int Id
            +OrbKind Kind
            +Vector2 PositionXY
            +Vector2 VelocityXY
            +float Mass
            +float Radius
        }

        class OrbKind {
            <<enumeration>>
            Player
            Enemy
            Sun
        }

        class GameStatus {
            <<enumeration>>
            Running
            Won
            Lost
        }

        class GameConfig {
            +float UniverseRadius
            +float WinRadius
            +float Density
            +float GravitationalConstant
            +float SunMass
            +float MinGravityDistance
            +float PlayerInitialMass
            +float PlayerInitialOrbitRadius
            +int EnemyCount
            +float EnemyMassMin
            +float EnemyMassMax
            +float EnemyOrbitRadiusMin
            +float EnemyOrbitRadiusMax
            +float SplitFraction
            +float SplitMinPlayerMass
            +float SplitEjectionSpeed
            +float SplitCooldownSeconds
            +float FixedDeltaSeconds
            +int RngSeed
        }

        class AbsorptionEvent {
            <<record>>
            +int AbsorberId
            +int AbsorbedId
        }

        class BoundaryEvent {
            <<record>>
            +int OrbId
            +OrbKind Kind
        }

        class SplitResult {
            <<record>>
            +bool Success
            +Orb NewEnemy
            +float NewPlayerMass
            +Vector2 NewPlayerVelocity
            +string FailureReason
        }
    }

    namespace Osmos.Core.Motion {
        class IGravityModel {
            <<interface>>
            +ComputeAcceleration(Orb orb, Orb sun, GameConfig config) Vector2
        }

        class IOrbitInitializer {
            <<interface>>
            +ComputeCircularVelocity(Orb orb, Orb sun, GameConfig config) Vector2
        }

        class NewtonGravityModel
        class CircularOrbitInitializer
    }

    namespace Osmos.Core.Interaction {
        class ICollisionResolver {
            <<interface>>
            +Resolve(IList~Orb~ orbs, GameConfig config) IReadOnlyList~AbsorptionEvent~
        }

        class IBoundaryRule {
            <<interface>>
            +Apply(IList~Orb~ orbs, float universeRadius) IReadOnlyList~BoundaryEvent~
        }

        class ISplitService {
            <<interface>>
            +TrySplit(Orb player, Vector2 worldDirection, GameConfig config) SplitResult
        }

        class MomentumAbsorptionResolver
        class BoundaryAbsorber

        class SplitService {
            -IOrbFactory _factory
        }

        class Geometry {
            <<utility>>
            +DistanceSquared(Vector2 a, Vector2 b) float
            +IsOverlapping(Orb a, Orb b) bool
            +IsOutside(Orb orb, float universeRadius) bool
        }
    }

    namespace Osmos.Core.Game {
        class IGameSimulation {
            <<interface>>
            +GameStatus Status
            +GameConfig Config
            +IOrbView Player
            +IOrbView Sun
            +IReadOnlyList~IOrbView~ Orbs
            +float UniverseRadius
            +float WinRadius
            +Step(float fixedDeltaSeconds) void
            +RequestSplit(Vector2 worldDirection) SplitResult
            +Reset() void
            +GameEnded
            +OrbAbsorbed
            +PlayerSplit
        }

        class GameWorld {
            -List~Orb~ _orbs
            -Orb _player
            -GameStatus _status
            -float _splitCooldownRemaining
            +GameStatus Status
            +GameConfig Config
            +IOrbView Player
            +IOrbView Sun
            +IReadOnlyList~IOrbView~ Orbs
            +Step(float fixedDeltaSeconds) void
            +RequestSplit(Vector2 worldDirection) SplitResult
            +Reset() void
            +GameEnded
            +OrbAbsorbed
            +PlayerSplit
        }

        class IWinLoseEvaluator {
            <<interface>>
            +Evaluate(Orb player, GameConfig config) GameStatus
        }

        class WinLoseEvaluator

        class IOrbFactory {
            <<interface>>
            +CreatePlayer(GameConfig config) Orb
            +CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass) Orb
            +CreateSun(GameConfig config) Orb
        }

        class OrbFactory
    }

    MainWindow --> GameLoopHost
    MainWindow --> GameCanvasRenderer
    MainWindow --> InputAdapter
    MainWindow --> Viewport
    MainWindow --> IGameSimulation

    GameLoopHost --> IGameSimulation

    GameCanvasRenderer --> IGameSimulation
    GameCanvasRenderer --> Viewport
    GameCanvasRenderer ..> IOrbView : reads

    InputAdapter --> IGameSimulation
    InputAdapter --> Viewport
    InputAdapter ..> SplitResult : handles

    GameWorld ..|> IGameSimulation
    Orb ..|> IOrbView

    GameWorld *-- "1" GameConfig
    GameWorld *-- "1..*" Orb : _orbs
    GameWorld *-- "1" Orb : _player
    GameWorld --> GameStatus
    GameWorld --> ICollisionResolver
    GameWorld --> IBoundaryRule
    GameWorld --> IGravityModel
    GameWorld --> ISplitService
    GameWorld --> IWinLoseEvaluator
    GameWorld --> IOrbFactory
    GameWorld ..> SplitResult : returns
    GameWorld ..> AbsorptionEvent
    GameWorld ..> BoundaryEvent

    Orb --> OrbKind
    Orb --> Vector2

    MomentumAbsorptionResolver ..|> ICollisionResolver
    BoundaryAbsorber ..|> IBoundaryRule
    NewtonGravityModel ..|> IGravityModel
    CircularOrbitInitializer ..|> IOrbitInitializer
    SplitService ..|> ISplitService
    WinLoseEvaluator ..|> IWinLoseEvaluator
    OrbFactory ..|> IOrbFactory

    MomentumAbsorptionResolver ..> Geometry
    BoundaryAbsorber ..> Geometry
    SplitService --> IOrbFactory
    OrbFactory --> IOrbitInitializer

    ICollisionResolver ..> AbsorptionEvent
    IBoundaryRule ..> BoundaryEvent
    ISplitService ..> SplitResult
    SplitResult --> Orb : NewEnemy
