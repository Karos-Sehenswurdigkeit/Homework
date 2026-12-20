classDiagram

Orb ..|> ICollision
Orb ..|> IBoundary

    class Orb {
        +Guid Id
        +Vector2 PositionXY
        +float Mass
        +float Radius
        +bool IsStatic
        +void IncreaseMass(float inMass)
        +void DecreaseMass(float outMass)
    }

    class GameUniverse {
        +float UniverseRadius
    }

    class View {
        +Vector2 CameraPositionXY
        +float Zoom
    }

    class ICollision {
        <<Interface>>
        +void Absorb(Orb largeOrb, Orb smallOrb)
    }

    class IBoundary {
        <<Interface>>
        +void BoundaryCheck(Orb orbEntity, float UniverseRadius)
    }

