sequenceDiagram
    actor User
    participant View as MainWindow (WPF)
    participant VM as GameViewModel
    participant World as GameWorld
    participant Physics as PhysicsEngine

    Note over View,Physics: 1. Frame Update Cycle
    View->>VM: CompositionTarget.Rendering (dt)
    VM->>World: Update(dt)
    World->>Physics: Step(world, dt)
    loop Each non-static Orb
        Physics->>Physics: ComputeAcceleration(orb, sun)
        Physics->>Physics: Integrator.Step(orb, accel, dt)
    end
    Physics->>Physics: CheckBoundaryCollisions(UniverseRadius)
    Physics->>Physics: DetectAndResolveOrbCollisions()
    World->>World: CheckWinLoseConditions()
    alt Player.Radius >= WinThreshold or !Player.IsAlive
        World-->>VM: GameEnded(Victory / Defeat)
    end
    VM-->>View: Refresh Orb Visuals & HUD

    Note over User,Physics: 2. Left-Click Propulsion
    User->>View: Left Mouse Click (screenPos)
    View->>VM: OnLeftClick(screenPos)
    VM->>VM: worldPos = Camera.ScreenToWorld(screenPos)
    VM->>World: FirePlayerMatter(worldPos)
    World->>World: Player.SplitTowards(worldPos)
    World->>World: Add spawned EnemyOrb to Orbs
