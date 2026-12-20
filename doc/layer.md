classDiagram
    direction TB

    namespace Osmos.App {
        class MainWindow
        class GameCanvasRenderer
        class InputAdapter
        class GameLoopHost
        class Viewport
    }

    namespace Osmos.Core {
        class IGameSimulation
        class GameWorld
        class Orb
        class Vec2
        class GameConfig
        class ICollisionResolver
        class IBoundaryRule
        class IGravityModel
    }

    MainWindow --> GameLoopHost
    MainWindow --> GameCanvasRenderer
    MainWindow --> InputAdapter
    GameLoopHost --> IGameSimulation
    GameCanvasRenderer --> IGameSimulation
    InputAdapter --> IGameSimulation
    GameCanvasRenderer --> Viewport
    IGameSimulation <|.. GameWorld
    GameWorld --> Orb
    GameWorld --> ICollisionResolver
    GameWorld --> IBoundaryRule
    GameWorld --> IGravityModel
    GameWorld --> GameConfig
    Orb --> Vec2
