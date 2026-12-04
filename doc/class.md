classDiagram
    class Vector2D {
        <<struct>>
        +double X
        +double Y
        +Length() double
        +Normalized() Vector2D
        +Distance(a, b) double
    }

    class Orb {
        <<abstract>>
        +Guid Id
        +Vector2D Position
        +Vector2D Velocity
        +double Mass
        +double Radius
        +bool IsAlive
        +bool IsStatic
        +ApplyImpulse(Vector2D impulse)
        +AbsorbMass(double deltaMass, Vector2D absorbedMomentum)
    }

    class PlayerOrb {
        +double MinRadius
        +SplitTowards(Vector2D targetWorldPos, double ejectRatio, double ejectSpeed) EnemyOrb
    }

    class EnemyOrb {
        +GetDangerRelation(double playerRadius) OrbRelation
    }

    class SunOrb {
        +bool IsStatic = true
        +double GravityStrength
    }

    Orb <|-- PlayerOrb
    Orb <|-- EnemyOrb
    Orb <|-- SunOrb

    class IGravityModel {
        <<interface>>
        +ComputeAcceleration(Orb target, SunOrb sun) Vector2D
    }

    class IIntegrator {
        <<interface>>
        +Step(Orb orb, Vector2D acceleration, double dt)
    }

    class IAbsorptionPolicy {
        <<interface>>
        +ResolveCollision(Orb larger, Orb smaller, double dt)
    }

    class NewtonianGravity
    class SymplecticEulerIntegrator
    class ContinuousAbsorption
    class InstantAbsorption

    IGravityModel <|.. NewtonianGravity
    IIntegrator <|.. SymplecticEulerIntegrator
    IAbsorptionPolicy <|.. ContinuousAbsorption
    IAbsorptionPolicy <|.. InstantAbsorption

    class IOrbFactory {
        <<interface>>
        +CreateSun(Vector2D pos, double mass) SunOrb
        +CreateOrbitingEnemy(SunOrb sun, double orbitRadius, double angleRad, double mass, bool clockwise) EnemyOrb
        +CreateOrbitingPlayer(SunOrb sun, double orbitRadius, double angleRad, double mass) PlayerOrb
    }

    class StageOrbFactory
    IOrbFactory <|.. StageOrbFactory

    class PhysicsEngine {
        -IGravityModel gravity
        -IIntegrator integrator
        -IAbsorptionPolicy absorption
        +Step(GameWorld world, double dt)
    }

    PhysicsEngine o-- IGravityModel
    PhysicsEngine o-- IIntegrator
    PhysicsEngine o-- IAbsorptionPolicy

    class GameWorld {
        +double UniverseRadius
        +double WinRadiusThreshold
        +SunOrb Sun
        +PlayerOrb Player
        +List~Orb~ Orbs
        +event Action~GameResult~ GameEnded
        +Update(double dt)
        +FirePlayerMatter(Vector2D cursorWorldPos)
    }

    GameWorld *-- "1" SunOrb
    GameWorld *-- "1" PlayerOrb
    GameWorld *-- "0..*" Orb
    GameWorld --> PhysicsEngine
    GameWorld --> IOrbFactory

    class IGameState {
        <<interface>>
        +Update(double dt)
        +HandlePrimaryClick(Vector2D worldPos)
        +HandleTogglePause()
    }

    class GameViewModel {
        +Camera2D Camera
        +IGameState CurrentState
        +OnFrameTick(double dt)
        +OnMouseWheel(int delta)
        +OnLeftClick(Point screenPos)
    }

    GameViewModel --> IGameState
    GameViewModel --> GameWorld
