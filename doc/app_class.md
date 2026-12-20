classDiagram
    direction LR

    namespace Osmos.App {
        class InputAdapter {
            +Vector2 CurrentAimDirection
            +void OnMouseLeftButtonDown(Point screenPoint)
        }

        class Viewport {
            +Vector2 CameraPositionXY
            +float Zoom
            +Vector2 ScreenToWorld(Point screenPoint)
            +Point WorldToScreen(Vector2 worldPoint)
        }
    }

    namespace Osmos.Core {
        class IGameSimulation {
            <<interface>>
            +SplitResult RequestSplit(Vector2 worldDirection)
        }

        class GameWorld {
            +SplitResult RequestSplit(Vector2 worldDirection)
            +void Step(float dt)
            -float _splitCooldownRemaining
        }

        class ISplitService {
            <<interface>>
            +SplitResult TrySplit(Orb player, Vector2 worldDirection, GameConfig config)
        }

        class SplitService {
            -IOrbFactory _factory
        }

        class IOrbFactory {
            <<interface>>
            +Orb CreateEnemy(GameConfig config, Vector2 position, Vector2 velocity, float mass)
        }

        class SplitResult {
            <<record>>
            +bool Success
            +Orb? NewEnemy
            +float NewPlayerMass
            +Vector2 NewPlayerVelocity
            +string? FailureReason
        }

        class Orb
    }

    InputAdapter --> Viewport : ScreenToWorld
    InputAdapter --> IGameSimulation : RequestSplit(worldDirection)
    GameWorld ..|> IGameSimulation
    GameWorld --> ISplitService
    GameWorld --> IOrbFactory
    SplitService ..|> ISplitService
    SplitService --> IOrbFactory
    ISplitService ..> SplitResult
    SplitResult --> Orb : NewEnemy
